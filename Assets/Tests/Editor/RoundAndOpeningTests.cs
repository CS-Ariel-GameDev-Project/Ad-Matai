using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.Video;

public class RoundAndOpeningTests : IsolatedGameTests
{
    [TestCase(MinigameMode.Easy, "easy")]
    [TestCase(MinigameMode.Medium, "medium")]
    [TestCase(MinigameMode.Hard, "hard")]
    public void SelectedDifficulty_AppliesItsSettingsAndKeepsThirtySeconds(MinigameMode mode, string field)
    {
        var timer = GameTestTools.Object("Timer").AddComponent<ShootingRangeTimer>();
        GameTestTools.Set(timer, "timerText", GameTestTools.Text("Time"));
        var spawner = GameTestTools.Object("Spawner").AddComponent<WaveSpawner>();
        var difficulty = GameTestTools.Object("Settings").AddComponent<RangeDifficultySettings>();
        GameTestTools.Set(difficulty, "timer", timer);
        GameTestTools.Set(difficulty, "spawner", spawner);
        var values = new RangeDifficultyValues
        {
            minTargets = 4, maxTargets = 6, greenChance = .45f, waveDelay = .2f,
            requiredScore = 470, greenPenalty = 4f, allowRemoteConfig = false
        };
        GameTestTools.Set(difficulty, field, values);
        MinigameSession.Mode = mode;
        GameTestTools.Call(difficulty, "Awake");
        Assert.That(timer.GetTimeRemaining(), Is.EqualTo(30f));
        timer.DeductTime();
        Assert.That(timer.GetTimeRemaining(), Is.EqualTo(26f));
        Assert.That(spawner.TargetScoreToPass, Is.EqualTo(470));
        Assert.That(GameTestTools.Get<int>(spawner, "minTargetsPerWave"), Is.EqualTo(4));
        Assert.That(GameTestTools.Get<int>(spawner, "maxTargetsPerWave"), Is.EqualTo(6));
        Assert.That(GameTestTools.Get<float>(spawner, "greenPenaltyChance"), Is.EqualTo(.45f));
        Assert.That(GameTestTools.Get<float>(spawner, "delayBetweenWaves"), Is.EqualTo(.2f));
        Assert.That(GameTestTools.Get<bool>(spawner, "useRemoteConfig"), Is.False);
    }

    [Test]
    public void Tutorial_DifficultySettingsDoNotRequireNormalRoundReferences()
    {
        MinigameSession.Mode = MinigameMode.Tutorial;
        var difficulty = GameTestTools.Object("Settings").AddComponent<RangeDifficultySettings>();
        Assert.DoesNotThrow(() => GameTestTools.Call(difficulty, "Awake"));
    }

    [TestCase(99, 100, "לא הגעת ליעד")]
    [TestCase(100, 100, "השלב הושלם!")]
    [TestCase(101, 100, "השלב הושלם!")]
    public void ResultScreen_UsesActualScoreAndIncludesExactGoalAsWin(int points, int goal, string title)
    {
        var end = GameTestTools.Object("Results").AddComponent<ShootingRangeEnd>();
        var panel = GameTestTools.Object("End panel", false);
        var heading = GameTestTools.Text("Heading");
        var score = GameTestTools.Text("Final score");
        var shooter = GameTestTools.Object("Shooter").AddComponent<ShooterController>();
        GameTestTools.Set(end, "endPanel", panel);
        GameTestTools.Set(end, "resultTitle", heading);
        GameTestTools.Set(end, "finalScoreText", score);
        GameTestTools.Set(end, "shooter", shooter);
        GameTestTools.Call(end, "ShowResult", points, goal);
        Assert.That(panel.activeSelf, Is.True);
        Assert.That(shooter.enabled, Is.False);
        Assert.That(heading.text, Is.EqualTo(title));
        Assert.That(score.text, Is.EqualTo($"{points} / {goal}"));
    }

    private OpeningController CreateOpening(out VideoPlayer video, out GameObject display, out Button button)
    {
        video = GameTestTools.Object("Video").AddComponent<VideoPlayer>();
        display = GameTestTools.Object("Video display");
        button = new GameObject("Play", typeof(RectTransform)).AddComponent<Button>();
        var opening = GameTestTools.Object("Opening").AddComponent<OpeningController>();
        GameTestTools.Set(opening, "videoPlayer", video);
        GameTestTools.Set(opening, "videoDisplay", display);
        GameTestTools.Set(opening, "playButton", button);
        GameTestTools.Call(opening, "Awake");
        return opening;
    }

    [Test]
    public void Opening_PreparesVideoForOneFullAspectPreservedPlayback()
    {
        CreateOpening(out var video, out var display, out var button);
        Assert.That(display.activeSelf, Is.False);
        Assert.That(video.playOnAwake || video.isLooping, Is.False);
        Assert.That(video.waitForFirstFrame, Is.True);
        Assert.That(video.audioOutputMode, Is.EqualTo(VideoAudioOutputMode.Direct));
        Assert.That(video.aspectRatio, Is.EqualTo(VideoAspectRatio.FitInside));
    }

    [Test]
    public void VideoError_RestoresPlayButtonSoPlayerCanRetry()
    {
        var opening = CreateOpening(out var video, out var display, out var button);
        GameTestTools.Set(opening, "hasStarted", true);
        button.interactable = false;
        display.SetActive(true);
        LogAssert.Expect(LogType.Error, "Intro video failed: Test decoding failure");
        GameTestTools.Call(opening, "OnVideoError", video, "Test decoding failure");
        Assert.That(button.interactable, Is.True);
        Assert.That(display.activeSelf, Is.False);
        Assert.That(GameTestTools.Get<bool>(opening, "hasStarted"), Is.False);
    }

    [Test]
    public void VideoError_DuringSceneTransitionDoesNotInterruptIt()
    {
        var opening = CreateOpening(out var video, out var display, out var button);
        GameTestTools.Set(opening, "isTransitioning", true);
        button.interactable = false;
        display.SetActive(true);
        GameTestTools.Call(opening, "OnVideoError", video, "Late error");
        Assert.That(button.interactable, Is.False);
        Assert.That(display.activeSelf, Is.True);
    }

    [Test]
    public void RemoteConfig_BeginsWithUsableOfflineDefaults()
    {
        // No cloud request is issued by Edit Mode tests.
        var config = GameTestTools.Object("Remote config").AddComponent<RangeRemoteConfig>();
        Assert.That(config.IsReady, Is.False);
        Assert.That(config.MinWaveSize, Is.EqualTo(3));
        Assert.That(config.MaxWaveSize, Is.EqualTo(5));
        Assert.That(config.GreenTargetChance, Is.EqualTo(.33f));
    }

    [TestCase(Unity.Services.RemoteConfig.ConfigOrigin.Remote)]
    [TestCase(Unity.Services.RemoteConfig.ConfigOrigin.Cached)]
    [TestCase(Unity.Services.RemoteConfig.ConfigOrigin.Default)]
    public void RemoteConfig_RecordsFetchCallbackWithoutChangingDefaults(Unity.Services.RemoteConfig.ConfigOrigin origin)
    {
        var config = GameTestTools.Object("Remote config").AddComponent<RangeRemoteConfig>();
        var response = new Unity.Services.RemoteConfig.ConfigResponse { requestOrigin = origin };
        GameTestTools.Call(config, "OnFetchCompleted", response);
        Assert.That(GameTestTools.Get<bool>(config, "fetchCompleted"), Is.True);
        Assert.That(config.IsReady, Is.False, "The full fetch, not just its callback, marks configuration ready.");
        Assert.That(config.MinWaveSize, Is.EqualTo(3));
    }
}
