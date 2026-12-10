using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// These Edit Mode UnityTests deliberately enter Play Mode for coroutines,
// delayed destruction, physics and audio. They still stay out of player builds.
[Category("AdMatai")]
public abstract class RuntimeGameTests
{
    private List<Object> owned;
    protected List<Action> unsubscribe;

    [UnitySetUp]
    public IEnumerator EnterGame()
    {
        GameTestTools.SaveEditorState();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        owned = new List<Object>();
        unsubscribe = new List<Action>();
        Application.runInBackground = true;
        Time.timeScale = 1;
        AfterEnterGame();
    }

    protected virtual void AfterEnterGame() { }

    [UnityTearDown]
    public IEnumerator LeaveGame()
    {
        if (unsubscribe != null) foreach (var remove in unsubscribe) remove();
        if (owned != null)
            foreach (var item in owned) if (item != null) Object.DestroyImmediate(item);
        foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            Object.DestroyImmediate(root);
        Time.timeScale = 1;
        if (EditorApplication.isPlaying) yield return new ExitPlayMode();
        GameTestTools.RestoreEditorState();
    }

    protected T Own<T>(T item) where T : Object { owned.Add(item); return item; }
}

public class RuntimeGameplayTests : RuntimeGameTests
{

    private WaveSpawner CreateSpawner()
    {
        var go = GameTestTools.Object("Test spawner", false);
        var spawner = go.AddComponent<WaveSpawner>();
        spawner.enabled = false;
        GameTestTools.Set(spawner, "redTargetPrefab", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/RedTarget.prefab"));
        GameTestTools.Set(spawner, "greenTargetPrefab", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/GreenTarget.prefab"));
        spawner.ConfigureRound(2, 3, .2f, .1f, 100, false);
        go.SetActive(true);
        return spawner;
    }

    private ShootingRangeTimer CreateTimer()
    {
        var go = GameTestTools.Object("Test timer", false);
        var timer = go.AddComponent<ShootingRangeTimer>();
        GameTestTools.Set(timer, "timerText", GameTestTools.Text("Timer display"));
        timer.enabled = false;
        go.SetActive(true);
        timer.ConfigureRound(2);
        return timer;
    }

    private static Target[] Targets() => Object.FindObjectsByType<Target>(FindObjectsSortMode.None);

    private static IEnumerator Until(Func<bool> condition, string explanation)
    {
        // A bounded frame wait gives a clear failure instead of an infinite test.
        for (int i = 0; i < 240; i++)
        {
            if (condition()) yield break;
            yield return null;
        }
        Assert.Fail(explanation);
    }

    [UnityTest]
    public IEnumerator TargetHits_CountOnceDisableColliderAndRemoveBrokenTarget()
    {
        var spawner = CreateSpawner();
        var score = GameTestTools.Text("Score").gameObject.AddComponent<ShootingRangeScore>();
        yield return null;
        int reds = 0, greens = 0;
        Action onRed = () => reds++;
        Action onGreen = () => greens++;
        TargetEvents.OnScoreTargetHit += onRed;
        TargetEvents.OnPenaltyTargetHit += onGreen;
        unsubscribe.Add(() => TargetEvents.OnScoreTargetHit -= onRed);
        unsubscribe.Add(() => TargetEvents.OnPenaltyTargetHit -= onGreen);

        var red = spawner.SpawnTutorialRedTarget(Vector2.zero);
        GameTestTools.Set(red, "shatterDisplayTime", 0f);
        red.OnPointerDown(null); // Pointer data is unused by the shared mouse/touch path.
        red.OnPointerDown(null);
        Assert.That(reds, Is.EqualTo(1));
        Assert.That(greens, Is.Zero);
        Assert.That(score.GetCurrentScore(), Is.EqualTo(10));
        Assert.That(red.GetComponent<Collider2D>().enabled, Is.False);
        Assert.That(red.GetComponent<SpriteRenderer>().sprite, Is.EqualTo(GameTestTools.Get<Sprite>(red, "brokenSprite")));
        yield return Until(() => red == null, "The broken red target was not removed.");

        var green = spawner.SpawnTutorialGreenTarget(Vector2.one);
        GameTestTools.Set(green, "brokenSprite", null);
        green.OnPointerDown(null);
        green.OnPointerDown(null);
        Assert.That(reds, Is.EqualTo(1));
        Assert.That(greens, Is.EqualTo(1));
        Assert.That(score.GetCurrentScore(), Is.EqualTo(5));
        yield return Until(() => green == null, "A target without a broken sprite must also be removed.");
    }

    [UnityTest]
    public IEnumerator WaveCleanup_RemovesUntouchedGreensWithoutPenaltyAndStopsAllHitsAtExpiry()
    {
        var spawner = CreateSpawner();
        var red = spawner.SpawnTutorialRedTarget(Vector2.left);
        var green = spawner.SpawnTutorialGreenTarget(Vector2.right);
        int penalties = 0;
        Action onPenalty = () => penalties++;
        TargetEvents.OnPenaltyTargetHit += onPenalty;
        unsubscribe.Add(() => TargetEvents.OnPenaltyTargetHit -= onPenalty);
        spawner.ClearRemainingGreenTargets();
        yield return null;
        Assert.That(green == null, Is.True);
        Assert.That(red != null, Is.True);
        Assert.That(penalties, Is.Zero);

        green = spawner.SpawnTutorialGreenTarget(Vector2.right);
        var timer = CreateTimer();
        // Subscribe the real spawner's expiry callback without starting waves.
        GameTestTools.Call(spawner, "OnEnable");
        unsubscribe.Add(() => { if (spawner != null) GameTestTools.Call(spawner, "OnDisable"); });
        timer.ConfigureRound(100);
        timer.StartTimer();
        timer.DeductTime();
        Assert.That(red.GetComponent<Collider2D>().enabled, Is.False);
        Assert.That(green.GetComponent<Collider2D>().enabled, Is.False);
        Assert.That(GameTestTools.Get<bool>(spawner, "isSpawning"), Is.False);
        yield return Until(() => Targets().Length == 0, "Expired round left targets on screen.");
        Assert.That(penalties, Is.Zero);
    }

    private ShootingRangeTutorial CreateTutorial(out ShootingRangeTimer timer, out WaveSpawner spawner)
    {
        spawner = CreateSpawner();
        timer = CreateTimer();
        var shooter = GameTestTools.Object("Shooter").AddComponent<ShooterController>();
        shooter.enabled = false;
        var score = GameTestTools.Text("Score").gameObject.AddComponent<ShootingRangeScore>();
        var go = GameTestTools.Object("Tutorial", false);
        var tutorial = go.AddComponent<ShootingRangeTutorial>();
        GameTestTools.Set(tutorial, "spawner", spawner);
        GameTestTools.Set(tutorial, "timer", timer);
        GameTestTools.Set(tutorial, "shooter", shooter);
        GameTestTools.Set(tutorial, "scoreText", score.gameObject);
        GameTestTools.Set(tutorial, "timerText", GameTestTools.Get<TMPro.TextMeshProUGUI>(timer, "timerText").gameObject);
        GameTestTools.Set(tutorial, "instructionPanel", GameTestTools.Object("Instructions"));
        GameTestTools.Set(tutorial, "instructionText", GameTestTools.Text("Instruction text"));
        GameTestTools.Set(tutorial, "feedbackDuration", 0f);
        go.SetActive(true);
        return tutorial;
    }

    private static void Hit(Target target)
    {
        GameTestTools.Set(target, "shatterDisplayTime", 0f);
        target.OnPointerDown(null);
    }

    [UnityTest]
    public IEnumerator Tutorial_RunsAllLessonsRetriesBadWaveAndCompletesExactlyOnce()
    {
        GameProgress.ResetTutorial(MinigameId.ShootingRange);
        var tutorial = CreateTutorial(out var timer, out var spawner);
        int completions = 0;
        GameTestTools.Get<UnityEvent>(tutorial, "onTutorialCompleted").AddListener(() => completions++);
        tutorial.BeginTutorial();
        tutorial.BeginTutorial();
        Assert.That(Targets().Length, Is.EqualTo(1), "Repeated entry must not start duplicate lessons.");
        Assert.That(timer.enabled || spawner.enabled, Is.False);
        Assert.That(tutorial.TutorialCompleted, Is.False);
        Hit(Targets().Single(t => !t.IsPenaltyTarget));
        Assert.That(tutorial.RedTargetStepCompleted, Is.True);
        yield return Until(() => Targets().Any(t => t.IsPenaltyTarget), "Green lesson never appeared.");
        Assert.That(timer.GetTimeRemaining(), Is.EqualTo(30));
        Hit(Targets().Single(t => t.IsPenaltyTarget));
        Assert.That(tutorial.GreenTargetStepCompleted, Is.True);
        Assert.That(timer.GetTimeRemaining(), Is.EqualTo(28), "Green demonstration should deduct once, not twice.");
        yield return Until(() => Targets().Count(t => !t.IsPenaltyTarget) == 2, "Mixed wave never appeared.");

        // A wrong green hit requires a fresh wave before completion.
        Hit(Targets().Single(t => t.IsPenaltyTarget));
        foreach (var red in Targets().Where(t => !t.IsPenaltyTarget)) Hit(red);
        yield return Until(() => Targets().Count(t => !t.IsPenaltyTarget) == 2 &&
            Targets().Where(t => !t.IsPenaltyTarget).All(t => t.GetComponent<Collider2D>().enabled),
            "The tutorial did not retry the failed wave.");
        Assert.That(tutorial.WaveStepCompleted, Is.False);
        Assert.That(completions, Is.Zero);

        var reds = Targets().Where(t => !t.IsPenaltyTarget).ToArray();
        Hit(reds[0]);
        yield return Until(() => reds[0] == null, "First red did not disappear.");
        Assert.That(tutorial.WaveStepCompleted, Is.False, "One red must not finish a two-red wave.");
        Assert.That(Targets().Any(t => t.IsPenaltyTarget), Is.True);
        float beforeCleanup = timer.GetTimeRemaining();
        Hit(reds[1]);
        yield return Until(() => tutorial.TutorialCompleted, "The completed lesson never finished.");
        Assert.That(tutorial.WaveStepCompleted, Is.True);
        Assert.That(completions, Is.EqualTo(1));
        Assert.That(timer.GetTimeRemaining(), Is.EqualTo(beforeCleanup));
        Assert.That(Targets().Length, Is.Zero);
        Assert.That(GameTestTools.Get<ShooterController>(tutorial, "shooter").enabled, Is.False);
        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.ShootingRange), Is.False,
            "Only the return controller should persist completion after the final lesson.");

        var returner = GameTestTools.Object("Return controller").AddComponent<MinigameReturnController>();
        GameTestTools.Set(returner, "tutorialMessageDuration", 1000f); // Do not load the real map in this isolated test.
        returner.FinishTutorial();
        returner.FinishTutorial();
        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.ShootingRange), Is.True);
        Assert.That(GameTestTools.Get<bool>(returner, "isReturning"), Is.True);
        returner.StopAllCoroutines();
    }

    [UnityTest]
    public IEnumerator StartScreen_DefersGameplayByOneFrameAndIgnoresRepeatedStart()
    {
        MinigameSession.Mode = MinigameMode.Easy;
        var timer = CreateTimer();
        var spawner = CreateSpawner();
        GameTestTools.Set(spawner, "totalWaves", 0);
        var shooter = GameTestTools.Object("Shooter").AddComponent<ShooterController>();
        shooter.enabled = false;
        var scoreDisplay = GameTestTools.Object("Score", false);
        var timeDisplay = GameTestTools.Get<TMPro.TextMeshProUGUI>(timer, "timerText").gameObject;
        timeDisplay.SetActive(false);
        var go = GameTestTools.Object("Round start", false);
        var start = go.AddComponent<ShootingRangeStart>();
        var panel = GameTestTools.Object("Start panel");
        GameTestTools.Set(start, "startPanel", panel);
        GameTestTools.Set(start, "timer", timer);
        GameTestTools.Set(start, "spawner", spawner);
        GameTestTools.Set(start, "shooter", shooter);
        GameTestTools.Set(start, "scoreText", scoreDisplay);
        GameTestTools.Set(start, "timerText", timeDisplay);
        GameTestTools.Set(start, "startAutomatically", false);
        go.SetActive(true);
        yield return null;
        Assert.That(panel.activeSelf, Is.True);
        start.BeginRound();
        start.BeginRound();
        Assert.That(timer.enabled, Is.False, "Entry click must finish before targets become interactive.");
        yield return Until(() => timer.enabled, "Round never started.");
        Assert.That(panel.activeSelf, Is.False);
        Assert.That(spawner.enabled && shooter.enabled && scoreDisplay.activeSelf && timeDisplay.activeSelf, Is.True);
    }

    [UnityTest]
    public IEnumerator Shooter_RapidShotsRestartFlashThenReturnToIdle()
    {
        var texture = Own(new Texture2D(2, 2));
        var idle = Own(Sprite.Create(texture, new Rect(0, 0, 1, 2), Vector2.zero));
        var firing = Own(Sprite.Create(texture, new Rect(1, 0, 1, 2), Vector2.zero));
        var go = GameTestTools.Object("Shooter", false);
        var shooter = go.AddComponent<ShooterController>();
        GameTestTools.Set(shooter, "idleSprite", idle);
        GameTestTools.Set(shooter, "firingSprite", firing);
        GameTestTools.Set(shooter, "flashDuration", .05f);
        go.SetActive(true);
        Assert.That(go.GetComponent<SpriteRenderer>().sprite, Is.EqualTo(idle));
        shooter.TriggerMuzzleFlash();
        shooter.TriggerMuzzleFlash();
        Assert.That(go.GetComponent<SpriteRenderer>().sprite, Is.EqualTo(firing));
        yield return Until(() => go.GetComponent<SpriteRenderer>().sprite == idle, "Muzzle flash never returned to idle.");
    }

    [UnityTest]
    public IEnumerator Music_SingletonPausesOnlyInMinigameAndResumes()
    {
        var go = Own(GameTestTools.Object("Background music", false));
        var source = go.AddComponent<AudioSource>();
        source.clip = Own(AudioClip.Create("Silent test audio", 44100, 1, 44100, false));
        source.loop = true;
        source.mute = true;
        source.playOnAwake = false;
        var music = go.AddComponent<BackgroundMusicManager>();
        go.SetActive(true);
        yield return null;
        GameTestTools.Call(music, "UpdateMusic", "Opening");
        Assert.That(source.isPlaying, Is.True);
        GameTestTools.Call(music, "UpdateMusic", "ShootingRangeMG");
        Assert.That(source.isPlaying, Is.False);
        Assert.That(GameTestTools.Get<bool>(music, "isPaused"), Is.True);
        GameTestTools.Call(music, "UpdateMusic", "MainScene");
        Assert.That(source.isPlaying, Is.True);
        Assert.That(GameTestTools.Get<bool>(music, "isPaused"), Is.False);

        var duplicate = GameTestTools.Object("Duplicate music");
        duplicate.AddComponent<BackgroundMusicManager>();
        yield return null;
        Assert.That(duplicate == null, Is.True);
        Assert.That(Object.FindObjectsByType<BackgroundMusicManager>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator ReturnToRealBase_RestoresPositionAndUnlocksDifficultyMenu()
    {
        var remembered = new Vector2(6, -3);
        MinigameSession.RememberBasePosition(remembered);
        GameProgress.CompleteTutorial(MinigameId.ShootingRange);
        var returner = GameTestTools.Object("Return").AddComponent<MinigameReturnController>();
        returner.ReturnToBase();
        returner.ReturnToBase(); // Guard against a double click during async loading.
        yield return Until(() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "MainScene",
            "Return controller did not load the base.");
        yield return null;
        var player = Object.FindFirstObjectByType<PlayerMovement>();
        Assert.That(player, Is.Not.Null);
        Assert.That(Vector2.Distance(player.GetComponent<Rigidbody2D>().position, remembered), Is.LessThan(.01f));
        Assert.That(player.enabled, Is.True);
        Assert.That(MinigameSession.ReturningToBase, Is.False);
        var menu = Object.FindFirstObjectByType<MinigameMenuController>();
        menu.OpenMenu(Object.FindObjectsByType<MinigameStation>(FindObjectsSortMode.None).First(station => station.Game == MinigameId.ShootingRange));
        Assert.That(GameTestTools.Get<GameObject>(menu, "difficultyPanel").activeSelf, Is.True);
        Assert.That(GameTestTools.Get<GameObject>(menu, "tutorialPanel").activeSelf, Is.False);
        menu.CloseMenu();
        Assert.That(player.enabled, Is.True);
    }

    [UnityTest]
    public IEnumerator DisabledTutorial_StopsLessonsAndUnsubscribesFromHits()
    {
        var tutorial = CreateTutorial(out var timer, out var spawner);
        tutorial.BeginTutorial();
        tutorial.enabled = false;
        TargetEvents.TriggerScoreHit();
        TargetEvents.TriggerPenaltyHit();
        yield return null;
        Assert.That(tutorial.RedTargetStepCompleted, Is.False);
        Assert.That(tutorial.GreenTargetStepCompleted, Is.False);
        Assert.That(tutorial.TutorialCompleted, Is.False);
        Assert.That(Targets().Length, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator Fade_UsesUnscaledTimeWhileGameplayIsPaused()
    {
        var overlay = GameTestTools.Object("Overlay").AddComponent<CanvasGroup>();
        var go = GameTestTools.Object("Fade", false);
        var fade = go.AddComponent<ScreenFade>();
        GameTestTools.Set(fade, "overlay", overlay);
        GameTestTools.Set(fade, "duration", .03f);
        go.SetActive(true);
        Time.timeScale = 0;
        fade.StartCoroutine(fade.FadeToBlack());
        yield return Until(() => overlay.alpha == 1f, "Fade stopped when gameplay time was paused.");
        fade.StartCoroutine(fade.FadeFromBlack());
        yield return Until(() => overlay.alpha == 0f, "Fade-in did not finish at exact zero opacity.");
        Time.timeScale = 1;
    }
}
