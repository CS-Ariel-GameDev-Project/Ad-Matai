using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

// Integration checks against the actual saved scenes, not copies of their values.
public class SceneConfigurationTests : IsolatedGameTests
{
    [Test]
    public void Marching_HasUsableUiInputForTutorialAndResults()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/MarchingMG.unity");
        var systems = Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Assert.That(systems.Length, Is.EqualTo(1));
        var input = systems[0].GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        Assert.That(input, Is.Not.Null);
        Assert.That(input.actionsAsset, Is.Not.Null);
        Assert.That(input.point, Is.Not.Null);
        Assert.That(input.leftClick, Is.Not.Null);
        var canvas = GameObject.Find("MarchingCanvas");
        Assert.That(canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>(), Is.Not.Null);
    }

    private static T Find<T>() where T : Object
    {
        var component = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
        Assert.That(component, Is.Not.Null, typeof(T).Name + " is missing from the scene.");
        return component;
    }

    private static void References(object component, params string[] fields)
    {
        foreach (string field in fields)
            Assert.That(GameTestTools.Get<Object>(component, field) != null, Is.True,
                component.GetType().Name + "." + field + " is not connected.");
    }

    [Test]
    public void Build_ContainsOpeningBaseAndMinigamesInPlayableOrder()
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        Assert.That(scenes, Is.EqualTo(new[] {
            "Assets/Scenes/Opening.unity", "Assets/Scenes/MainScene.unity",
            "Assets/Scenes/ShootingRangeMG.unity", "Assets/Scenes/KitchenMG.unity",
            "Assets/Scenes/GuardDutyMG.unity", "Assets/Scenes/MarchingMG.unity" }));
        foreach (string path in scenes) Assert.That(File.Exists(path), Is.True, path);
    }

    [Test]
    public void Kitchen_SplitComponentsHaveTheirSceneReferencesConnected()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/KitchenMG.unity");
        var order = Find<KitchenOrder>();
        References(Find<KitchenCustomerFlow>(), "order", "generator", "round", "movement", "orderView");
        References(Find<KitchenRound>(), "order", "timer");
        References(Find<KitchenEntry>(), "difficulty", "customers", "tutorial");
        References(Find<KitchenDifficultySettings>(), "orderGenerator", "roundTimer", "round");
        References(Find<KitchenTutorial>(), "order", "customers", "round", "instructionPanel", "continueButton");
        References(Find<KitchenOrderView>(), "order", "customerImage", "thoughtBubble");
        References(Find<KitchenRoundView>(), "round", "roundTimer", "timerText", "servedCountText", "endPanel", "resultTitle");
        References(Find<KitchenOrderFeedback>(), "order", "round", "feedbackText");
        Assert.That(GameObject.Find("KitchenSystems").GetComponents<MonoBehaviour>(), Is.Empty);
        var foodButtons = Object.FindObjectsByType<KitchenFoodButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Assert.That(foodButtons.Length, Is.EqualTo(6));
        Assert.That(foodButtons.All(button => GameTestTools.Get<KitchenOrder>(button, "order") == order), Is.True);
        var returner = Find<MinigameReturnController>();
        Assert.That(GameTestTools.Get<MinigameId>(returner, "game"), Is.EqualTo(MinigameId.Kitchen));
        var completed = GameTestTools.Get<UnityEvent>(Find<KitchenTutorial>(), "onTutorialCompleted");
        Assert.That(completed.GetPersistentTarget(0), Is.EqualTo(returner));
    }

    [Test]
    public void Base_AllStationsUseTheSameMenuAndSeparateDoorTriggers()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/MainScene.unity");
        var menu = Find<MinigameMenuController>();
        var stations = Object.FindObjectsByType<MinigameStation>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Assert.That(stations.Length, Is.EqualTo(4));
        Assert.That(stations.Select(station => station.Game).Distinct().Count(), Is.EqualTo(4));
        Assert.That(stations.All(station => GameTestTools.Get<MinigameMenuController>(station, "menu") == menu), Is.True);
        foreach (var station in stations)
        {
            Assert.That(station.GetComponent<Collider2D>().isTrigger, Is.True);
            References(station.GetComponent<StationInteraction>(), "interactionPrompt");
        }
        Assert.That(Object.FindObjectsByType<MinigameMenuController>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, Is.EqualTo(1));
    }

    [Test]
    public void Opening_HasVideoButtonFadeAndBackgroundMusicConnected()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Opening.unity");
        var opening = Find<OpeningController>();
        References(opening, "videoPlayer", "videoDisplay", "playButton", "screenFade");
        Assert.That(File.Exists("Assets/StreamingAssets/intro.mp4"), Is.True, "Web video source is missing.");
        var button = GameTestTools.Get<UnityEngine.UI.Button>(opening, "playButton");
        Assert.That(button.onClick.GetPersistentEventCount(), Is.GreaterThan(0));
        Assert.That(button.onClick.GetPersistentMethodName(0), Is.EqualTo("BeginIntro"));
        Assert.That(Find<BackgroundMusicManager>().GetComponent<AudioSource>().clip, Is.Not.Null);
        References(Find<ScreenFade>(), "overlay");
    }

    [Test]
    public void Opening_VideoClipReferenceCanBeLoadedInEditor()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Opening.unity");
        var video = GameTestTools.Get<UnityEngine.Video.VideoPlayer>(Find<OpeningController>(), "videoPlayer");
        Assert.That(video.clip, Is.Not.Null,
            "IntroVideo has no loadable VideoClip. Use the imported clip under Assets/Videos for Editor playback; StreamingAssets/intro.mp4 is the separate Web URL source.");
    }

    [Test]
    public void Base_HasArrivalInteractionMenusAndPlayerPhysicsConnected()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/MainScene.unity");
        References(Find<ArrivalController>(), "player", "bus", "arrivalStart", "busExitPoint",
            "gateBlocker", "commanderDialogue", "defaultReturnPoint");
        Assert.That(GameTestTools.Get<Transform[]>(Find<ArrivalController>(), "playerWaypoints").All(p => p != null), Is.True);
        References(Find<CommanderDialogue>(), "dialoguePanel", "dialogueText", "player");
        References(Find<MinigameMenuController>(), "player", "tutorialPanel", "difficultyPanel");
        var interaction = Find<StationInteraction>();
        References(interaction, "interactionPrompt");
        var callback = GameTestTools.Get<UnityEvent>(interaction, "onInteract");
        Assert.That(callback.GetPersistentEventCount(), Is.GreaterThan(0));
        Assert.That(callback.GetPersistentMethodName(0), Is.EqualTo("OpenMenu"));
        var player = Find<PlayerMovement>();
        Assert.That(player.GetComponent<Rigidbody2D>().gravityScale, Is.Zero);
        Assert.That(player.GetComponent<Collider2D>(), Is.Not.Null);
        Assert.That(player.GetComponent<Animator>().runtimeAnimatorController, Is.Not.Null);
        References(Find<CameraFollow>(), "target");
        Assert.That(Find<MinimapLayout>().GetComponent<Camera>().orthographic, Is.True);
    }

    [Test]
    public void Range_HasTutorialResultAndReturnCallbacksConnected()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/ShootingRangeMG.unity");
        var tutorial = Find<ShootingRangeTutorial>();
        References(tutorial, "spawner", "timer", "shooter", "scoreText", "timerText", "instructionPanel", "instructionText");
        var completed = GameTestTools.Get<UnityEvent>(tutorial, "onTutorialCompleted");
        Assert.That(completed.GetPersistentEventCount(), Is.GreaterThan(0));
        Assert.That(completed.GetPersistentTarget(0), Is.InstanceOf<MinigameReturnController>());
        Assert.That(completed.GetPersistentMethodName(0), Is.EqualTo("FinishTutorial"));
        References(Find<ShootingRangeStart>(), "startPanel", "timer", "spawner", "shooter", "scoreText", "timerText", "tutorial");
        Assert.That(GameTestTools.Get<bool>(Find<ShootingRangeStart>(), "startAutomatically"), Is.True);
        References(Find<ShootingRangeEnd>(), "timer", "shooter", "endPanel", "resultTitle", "finalScoreText");
        References(Find<WaveSpawner>(), "redTargetPrefab", "greenTargetPrefab");
        References(Find<RangeDifficultySettings>(), "timer", "spawner");
        Assert.That(GameTestTools.Get<float>(Find<ShootingRangeTimer>(), "roundDuration"), Is.EqualTo(30f));
    }

    [Test]
    public void SavedDifficulties_HaveIncreasingGoalsAndPenaltiesWithValidWaveSizes()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/ShootingRangeMG.unity");
        var settings = Find<RangeDifficultySettings>();
        var values = new[] { "easy", "medium", "hard" }
            .Select(field => GameTestTools.Get<RangeDifficultyValues>(settings, field)).ToArray();
        foreach (var value in values)
        {
            Assert.That(value.minTargets, Is.GreaterThanOrEqualTo(1));
            Assert.That(value.maxTargets, Is.GreaterThanOrEqualTo(value.minTargets));
            Assert.That(value.greenChance, Is.InRange(0f, 1f));
            Assert.That(value.waveDelay, Is.GreaterThanOrEqualTo(0));
            Assert.That(value.allowRemoteConfig, Is.False, "Saved difficulty balancing must not be overridden by the server.");
        }
        Assert.That(values[0].requiredScore, Is.LessThan(values[1].requiredScore));
        Assert.That(values[1].requiredScore, Is.LessThan(values[2].requiredScore));
        Assert.That(values[0].greenPenalty, Is.LessThanOrEqualTo(values[1].greenPenalty));
        Assert.That(values[1].greenPenalty, Is.LessThanOrEqualTo(values[2].greenPenalty));
    }
}
