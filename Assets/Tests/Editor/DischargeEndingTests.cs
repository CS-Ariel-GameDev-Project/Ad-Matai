using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.Video;
using Object = UnityEngine.Object;

public class DischargeEndingTests : RuntimeGameTests
{
    [UnityTest]
    public IEnumerator CompletedService_PlaysFullEndingClearsProgressAndShowsIdleTitle()
    {
        yield return LoadBase();
        yield return null;
        EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
        var personnel = Personnel();
        var ending = GameTestTools.Get<DischargeSequence>(personnel, "dischargeSequence");
        var video = GameTestTools.Get<BaseCutscenePlayer>(ending, "endingVideo");
        var source = video.GetComponent<VideoPlayer>();
        var dialogue = Object.FindFirstObjectByType<CommanderDialogue>();
        personnel.Interact();
        dialogue.NextLine();
        Assert.That(video.IsPlaying, Is.False);
        dialogue.NextLine();
        Assert.That(video.IsPlaying, Is.True);
        Assert.That(PlayerProgressStore.Experience, Is.EqualTo(400));
        Assert.That(GameProgress.HasCompletedAllTutorials, Is.True);
        Assert.That(Object.FindFirstObjectByType<PlayerMovement>().enabled, Is.False);
        Assert.Throws<InvalidOperationException>(() => PlayerProgressDemoWindow.ApplyProgress(SoldierRank.Turai, 0, false));

        double duration = 0;
        double lastTime = 0;
        float deadline = Time.realtimeSinceStartup + 40f;
        while (SceneManager.GetActiveScene().name != "Opening" && Time.realtimeSinceStartup < deadline)
        {
            if (source != null)
            {
                duration = Math.Max(duration, source.length);
                lastTime = Math.Max(lastTime, source.time);
                Assert.That(GameTestTools.Get<GameObject>(video, "videoPanel").activeInHierarchy,
                    Is.True, "The ending must cover the base until the title scene replaces it.");
                Assert.That(Object.FindFirstObjectByType<PlayerMovement>().enabled, Is.False,
                    "Control must remain locked while the final frame is held.");
            }
            yield return null;
        }
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Opening"));
        Assert.That(duration, Is.GreaterThan(0));
        Assert.That(lastTime, Is.GreaterThanOrEqualTo(duration - .75), "The ending must play through its final section before the reset.");
        Assert.That(PlayerProgressStore.Rank, Is.EqualTo(SoldierRank.Turai));
        Assert.That(PlayerProgressStore.Experience, Is.Zero);
        Assert.That(PlayerProgressStore.CompletedWeeks, Is.Zero);
        Assert.That(PlayerProgressStore.IsReleased, Is.False);
        Assert.That(PlayerProgressStore.HasSeenIntroduction, Is.False);
        Assert.That(GameProgress.HasCompletedAnyTutorial, Is.False);
        Assert.That(MinigameSession.HasSelection, Is.False);
        Assert.That(MinigameSession.HasBaseReturnPosition, Is.False);
        Assert.That(WeeklyGameSequence.Instance.CurrentRun, Is.Null);
        var opening = Object.FindFirstObjectByType<OpeningController>();
        Assert.That(opening.HasStarted, Is.False);
        Assert.That(GameTestTools.Get<GameObject>(opening, "videoDisplay").activeSelf, Is.False);
        Assert.That(GameTestTools.Get<Button>(opening, "playButton").interactable, Is.True);
    }

    [UnityTest]
    public IEnumerator Personnel_RequiresMaximumRankAndEnoughExperience()
    {
        yield return LoadBase();
        yield return null;
        var personnel = Personnel();
        var ending = GameTestTools.Get<DischargeSequence>(personnel, "dischargeSequence");
        var video = GameTestTools.Get<BaseCutscenePlayer>(ending, "endingVideo");
        var dialogue = Object.FindFirstObjectByType<CommanderDialogue>();
        foreach (var values in new[] {
            new { rank = SoldierRank.SamalRishon, xp = 399 },
            new { rank = SoldierRank.Samal, xp = 500 }
        })
        {
            PlayerProgressDemoWindow.ApplyProgress(values.rank, values.xp, false);
            personnel.Interact();
            dialogue.NextLine();
            Assert.That(video.IsPlaying, Is.False);
            Assert.That(PlayerProgressStore.Experience, Is.EqualTo(values.xp));
            ending.Begin();
            Assert.That(video.IsPlaying, Is.False, "The ending component also validates eligibility.");
        }
    }

    [UnityTest]
    public IEnumerator VideoFailure_KeepsProgressAndAllowsAnotherDischargeAttempt()
    {
        yield return LoadBase();
        yield return null;
        var ending = GameTestTools.Get<DischargeSequence>(Personnel(), "dischargeSequence");
        var video = GameTestTools.Get<BaseCutscenePlayer>(ending, "endingVideo");
        ending.Begin();
        LogAssert.Expect(LogType.Warning, "Base cutscene could not play: Test ending failure.");
        GameTestTools.Call(video, "OnVideoError", video.GetComponent<VideoPlayer>(), "Test ending failure.");
        Assert.That(video.IsPlaying, Is.False);
        Assert.That(GameTestTools.Get<bool>(ending, "isFinishing"), Is.False);
        Assert.That(Object.FindFirstObjectByType<PlayerMovement>().enabled, Is.True);
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainScene"));
        Assert.That(PlayerProgressStore.Rank, Is.EqualTo(SoldierRank.SamalRishon));
        Assert.That(PlayerProgressStore.Experience, Is.EqualTo(400));
        Assert.That(PlayerProgressStore.HasPendingPromotion, Is.True);
        Assert.That(GameProgress.HasCompletedAllTutorials, Is.True);
    }

    private static PromotionOffice Personnel()
        => Object.FindObjectsByType<PromotionOffice>(FindObjectsSortMode.None)
            .Single(o => GameTestTools.Get<bool>(o, "isPersonnelOffice"));

    private static AsyncOperation LoadBase()
    {
        PlayerProgressStore.SaveProgress(SoldierRank.SamalRishon, 400);
        PlayerProgressStore.CompleteWeek();
        PlayerProgressStore.MarkIntroductionSeen();
        foreach (MinigameId game in Enum.GetValues(typeof(MinigameId))) GameProgress.CompleteTutorial(game);
        MinigameSession.Select(MinigameId.Kitchen, MinigameMode.Easy, new Vector2(0, -6.78f));
        MinigameSession.RequestReturn(MinigameId.Kitchen);
        return SceneManager.LoadSceneAsync("MainScene");
    }
}
