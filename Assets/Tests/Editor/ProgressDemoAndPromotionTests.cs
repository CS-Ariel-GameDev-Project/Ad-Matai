using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Video;
using Object = UnityEngine.Object;

public class PlayerProgressDemoTests : IsolatedGameTests
{
    [Test]
    public void Demo_CanPrepareDischargeAgainWithoutChangingTutorialCompletion()
    {
        GameProgress.ResetAllTutorials();
        GameProgress.CompleteTutorial(MinigameId.Kitchen);
        PlayerProgressDemoWindow.ApplyProgress(SoldierRank.SamalRishon, 400, false);
        Assert.That(PlayerProgressStore.Rank, Is.EqualTo(SoldierRank.SamalRishon));
        Assert.That(PlayerProgressStore.Experience, Is.EqualTo(400));
        Assert.That(PlayerProgressStore.HasPendingPromotion, Is.True);
        Assert.That(PlayerProgressStore.CollectDischarge(), Is.True);
        PlayerProgressDemoWindow.ApplyProgress(SoldierRank.SamalRishon, 400, false);
        Assert.That(PlayerProgressStore.IsReleased, Is.False);
        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.Kitchen), Is.True);
        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.Marching), Is.False);
    }

    [Test]
    public void Demo_ClampsNegativeXpAndClearsDischargeForLowerRanks()
    {
        PlayerProgressDemoWindow.ApplyProgress(SoldierRank.RavTurai, -15, true);
        Assert.That(PlayerProgressStore.Rank, Is.EqualTo(SoldierRank.RavTurai));
        Assert.That(PlayerProgressStore.Experience, Is.Zero);
        Assert.That(PlayerProgressStore.IsReleased, Is.False);
    }
}

public class PromotionVideoFlowTests : RuntimeGameTests
{
    [UnityTest]
    public IEnumerator Promotion_PlaysActualVideoThenUpdatesSavedRankHudAndControl()
    {
        yield return LoadBaseReadyForPromotion();
        yield return null;
        // Native video playback needs a rendering Game view during editor-driven tests.
        var gameView = EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));
        gameView.Show();
        gameView.Focus();
        var model = Object.FindFirstObjectByType<PlayerExperience>();
        var player = Object.FindFirstObjectByType<PlayerMovement>();
        var office = Object.FindObjectsByType<PromotionOffice>(FindObjectsSortMode.None)
            .Single(o => !GameTestTools.Get<bool>(o, "isPersonnelOffice"));
        var video = GameTestTools.Get<BaseCutscenePlayer>(office, "promotionVideo");
        var source = video.GetComponent<VideoPlayer>();
        var dialogue = Object.FindFirstObjectByType<CommanderDialogue>();
        office.Interact();
        dialogue.NextLine();
        Assert.That(video.IsPlaying, Is.False);
        dialogue.NextLine();
        Assert.That(video.IsPlaying, Is.True);
        Assert.That(player.enabled, Is.False);
        Assert.That(PlayerProgressStore.Rank, Is.EqualTo(SoldierRank.RavTurai));
        Assert.Throws<InvalidOperationException>(() => PlayerProgressDemoWindow.ApplyProgress(SoldierRank.Turai, 0, false));

        float frameDeadline = Time.realtimeSinceStartup + 15f;
        while (!(source.isPlaying && source.frame > 0) && Time.realtimeSinceStartup < frameDeadline)
            yield return null;
        Assert.That(source.isPlaying && source.frame > 0, Is.True,
            "No video frames: prepared=" + source.isPrepared + ", frame=" + source.frame +
            ", time=" + source.time + ", controller=" + video.IsPlaying + ", source=" + source.source);
        Assert.That(source.source, Is.EqualTo(VideoSource.Url));
        Assert.That(source.url, Does.EndWith("/promotion.mp4"));
        Assert.That(PlayerProgressStore.Rank, Is.EqualTo(SoldierRank.RavTurai), "The rank changes after the video, not at its start.");
        float finishDeadline = Time.realtimeSinceStartup + 15f;
        while (video.IsPlaying && Time.realtimeSinceStartup < finishDeadline) yield return null;
        Assert.That(video.IsPlaying, Is.False, "Video did not finish: frame=" + source.frame + ", time=" + source.time);
        Assert.That(PlayerProgressStore.Rank, Is.EqualTo(SoldierRank.Samal));
        Assert.That(PlayerProgressStore.Experience, Is.EqualTo(100));
        Assert.That(model.Rank, Is.EqualTo(SoldierRank.Samal));
        Assert.That(model.Experience, Is.EqualTo(100));
        Assert.That(player.enabled, Is.True);
        Assert.That(GameTestTools.Get<GameObject>(video, "videoPanel").activeSelf, Is.False);
        GameTestTools.Call(video, "OnFinished", source);
        Assert.That(PlayerProgressStore.Experience, Is.EqualTo(100), "Late callbacks must not award the rank twice.");

        // The editor tool also refreshes the active HUD for a later discharge demonstration.
        PlayerProgressDemoWindow.ApplyProgress(SoldierRank.SamalRishon, 400, false);
        Assert.That(model.Rank, Is.EqualTo(SoldierRank.SamalRishon));
        Assert.That(model.Experience, Is.EqualTo(400));
        Assert.That(PlayerProgressStore.HasPendingPromotion, Is.True);
    }

    [UnityTest]
    public IEnumerator PlaybackError_DoesNotTrapThePlayerOrLoseAnEarnedRank()
    {
        yield return LoadBaseReadyForPromotion();
        yield return null;
        var video = GameObject.Find("PromotionCeremony").GetComponent<BaseCutscenePlayer>();
        Assert.That(video, Is.Not.Null);
        int completions = 0;
        // Test the player's error handling independently from the office conversation.
        video.Play(() => { completions++; PlayerProgressStore.CollectPromotion(); });
        LogAssert.Expect(LogType.Warning, "Base cutscene could not play: Test playback failure.");
        GameTestTools.Call(video, "OnVideoError", video.GetComponent<VideoPlayer>(), "Test playback failure.");
        Assert.That(video.IsPlaying, Is.False);
        Assert.That(Object.FindFirstObjectByType<PlayerMovement>().enabled, Is.True);
        Assert.That(PlayerProgressStore.Rank, Is.EqualTo(SoldierRank.Samal));
        Assert.That(completions, Is.EqualTo(1));
        GameTestTools.Call(video, "OnFinished", video.GetComponent<VideoPlayer>());
        Assert.That(completions, Is.EqualTo(1));
    }

    private static AsyncOperation LoadBaseReadyForPromotion()
    {
        PlayerProgressStore.SaveProgress(SoldierRank.RavTurai, 300);
        MinigameSession.Select(MinigameId.Kitchen, MinigameMode.Easy, new Vector2(0, -6.78f));
        MinigameSession.RequestReturn(MinigameId.Kitchen);
        return SceneManager.LoadSceneAsync("MainScene");
    }

}
