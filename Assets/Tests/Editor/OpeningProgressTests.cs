using System;
using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.Video;
using Object = UnityEngine.Object;

public class OpeningProgressTests : IsolatedGameTests
{
    [Test]
    public void Welcome_IsShownOnceForAFreshTurai()
    {
        GameProgress.ResetAllTutorials();
        Assert.That(PlayerProgressStore.NeedsIntroduction, Is.True);
        PlayerProgressStore.MarkIntroductionSeen();
        Assert.That(PlayerProgressStore.HasSeenIntroduction, Is.True);
        Assert.That(PlayerProgressStore.NeedsIntroduction, Is.False);
    }

    [TestCase(SoldierRank.RavTurai)]
    [TestCase(SoldierRank.Samal)]
    [TestCase(SoldierRank.SamalRishon)]
    public void ExistingHigherRank_DoesNotReceiveTheRecruitWelcome(SoldierRank rank)
    {
        GameProgress.ResetAllTutorials();
        PlayerProgressStore.SaveProgress(rank, 0);
        Assert.That(PlayerProgressStore.NeedsIntroduction, Is.False);
    }

    [Test]
    public void OlderSaveWithTrainingProgress_DoesNotRepeatTheWelcome()
    {
        GameProgress.ResetAllTutorials();
        GameProgress.CompleteTutorial(MinigameId.Kitchen);
        Assert.That(PlayerProgressStore.HasSeenIntroduction, Is.False);
        Assert.That(PlayerProgressStore.NeedsIntroduction, Is.False);
    }

    [Test]
    public void Reset_ClearsOnlyProgressAndMakesTheFirstWelcomeAvailableAgain()
    {
        const string unrelated = "AdMatai.Tests.UnrelatedPreference";
        bool existed = PlayerPrefs.HasKey(unrelated);
        int previous = PlayerPrefs.GetInt(unrelated);
        try
        {
            PlayerPrefs.SetInt(unrelated, 42);
            PlayerProgressStore.SaveProgress(SoldierRank.SamalRishon, 400);
            PlayerProgressStore.CompleteWeek();
            PlayerProgressStore.MarkIntroductionSeen();
            PlayerProgressStore.CollectDischarge();
            foreach (MinigameId game in Enum.GetValues(typeof(MinigameId))) GameProgress.CompleteTutorial(game);
            PlayerProgressStore.ResetProgress();
            GameProgress.ResetAllTutorials();
            Assert.That(PlayerProgressStore.Rank, Is.EqualTo(SoldierRank.Turai));
            Assert.That(PlayerProgressStore.Experience, Is.Zero);
            Assert.That(PlayerProgressStore.CompletedWeeks, Is.Zero);
            Assert.That(PlayerProgressStore.IsReleased, Is.False);
            Assert.That(PlayerProgressStore.NeedsIntroduction, Is.True);
            Assert.That(GameProgress.HasCompletedAnyTutorial, Is.False);
            Assert.That(PlayerPrefs.GetInt(unrelated), Is.EqualTo(42));
        }
        finally
        {
            if (existed) PlayerPrefs.SetInt(unrelated, previous); else PlayerPrefs.DeleteKey(unrelated);
        }
    }
}

public class ArrivalProgressFlowTests : RuntimeGameTests
{
    [UnityTest]
    public IEnumerator FreshArrival_ClosesTheGateAndDoesNotRepeatTheWelcomeAfterReload()
    {
        GameProgress.ResetAllTutorials();
        ArrivalController.ResetForNewGame();
        MinigameSession.ResetForNewGame();
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return null;
        SpeedUpArrival();
        var gate = Object.FindFirstObjectByType<BaseGateAppearance>();
        Assert.That(gate.IsClosed, Is.False);
        yield return Until(() => GameTestTools.Get<bool>(Object.FindFirstObjectByType<CommanderDialogue>(), "isOpen"), "First welcome did not start.");
        var dialogue = Object.FindFirstObjectByType<CommanderDialogue>();
        Assert.That(GameTestTools.Get<TMP_Text>(dialogue, "dialogueText").text, Does.Contain("ברוך"));
        Assert.That(PlayerProgressStore.HasSeenIntroduction, Is.True);
        Assert.That(gate.IsClosed, Is.True);
        var renderer = GameTestTools.Get<SpriteRenderer>(gate, "gateRenderer");
        Assert.That(renderer.sprite, Is.EqualTo(GameTestTools.Get<Sprite>(gate, "closedSprite")));
        Assert.That(renderer.sprite.bounds.size, Is.EqualTo(GameTestTools.Get<Sprite>(gate, "openSprite").bounds.size));
        var player = Object.FindFirstObjectByType<PlayerMovement>();
        Assert.That(player.GetComponent<Rigidbody2D>().position.y, Is.GreaterThan(-8.1f));
        CloseDialogue(dialogue);

        // Reset only the in-memory arrival flag, as happens when starting the application again.
        ArrivalController.ResetForNewGame();
        MinigameSession.ResetForNewGame();
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return null;
        SpeedUpArrival();
        yield return Until(() => GameTestTools.Get<bool>(Object.FindFirstObjectByType<CommanderDialogue>(), "isOpen"), "Returning recruit did not get a training reminder.");
        dialogue = Object.FindFirstObjectByType<CommanderDialogue>();
        Assert.That(GameTestTools.Get<TMP_Text>(dialogue, "dialogueText").text, Does.Contain("הדרכות"));
        Assert.That(GameTestTools.Get<TMP_Text>(dialogue, "dialogueText").text, Does.Not.Contain("ברוך הבא"));
        Assert.That(Object.FindFirstObjectByType<BaseGateAppearance>().IsClosed, Is.True);
    }

    [UnityTest]
    public IEnumerator ReturnFromStation_KeepsTheGateClosedWithoutStartingTheWelcome()
    {
        MinigameSession.Select(MinigameId.Kitchen, MinigameMode.Easy, new Vector2(0, -6.78f));
        MinigameSession.RequestReturn(MinigameId.Kitchen);
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return null;
        Assert.That(Object.FindFirstObjectByType<BaseGateAppearance>().IsClosed, Is.True);
        Assert.That(GameTestTools.Get<bool>(Object.FindFirstObjectByType<CommanderDialogue>(), "isOpen"), Is.False);
        Assert.That(Object.FindFirstObjectByType<PlayerMovement>().enabled, Is.True);
    }

    private static void SpeedUpArrival()
    {
        var arrival = Object.FindFirstObjectByType<ArrivalController>();
        GameTestTools.Set(arrival, "busSpeed", 200f);
        GameTestTools.Set(arrival, "walkSpeed", 50f);
        GameTestTools.Set(arrival, "walkingDelay", 0f);
    }

    private static void CloseDialogue(CommanderDialogue dialogue)
    {
        while (GameTestTools.Get<bool>(dialogue, "isOpen")) dialogue.NextLine();
    }

    private static IEnumerator Until(Func<bool> condition, string message)
    {
        double deadline = Time.realtimeSinceStartupAsDouble + 20;
        while (!condition() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
        Assert.That(condition(), Is.True, message);
    }
}

public class NewGameButtonFlowTests : RuntimeGameTests
{
    [UnityTest]
    public IEnumerator NewGameButton_ResetsProgressAndStartsTheExistingIntro()
    {
        PlayerProgressStore.SaveProgress(SoldierRank.Samal, 125);
        PlayerProgressStore.CompleteWeek();
        PlayerProgressStore.MarkIntroductionSeen();
        foreach (MinigameId game in Enum.GetValues(typeof(MinigameId))) GameProgress.CompleteTutorial(game);
        MinigameSession.Select(MinigameId.GuardDuty, MinigameMode.Hard, Vector2.one);
        MinigameSession.RequestReturn(MinigameId.GuardDuty);
        yield return SceneManager.LoadSceneAsync("Opening");
        yield return null;
        var opening = Object.FindFirstObjectByType<OpeningController>();
        var button = GameTestTools.Get<Button>(opening, "newGameButton");
        Assert.That(button, Is.Not.Null);
        Assert.That(button.GetComponent<RectTransform>().anchorMin, Is.EqualTo(Vector2.zero));
        button.onClick.Invoke();
        Assert.That(opening.HasStarted, Is.True);
        Assert.That(button.interactable, Is.False);
        Assert.That(GameTestTools.Get<Button>(opening, "playButton").interactable, Is.False);
        Assert.That(PlayerProgressStore.Rank, Is.EqualTo(SoldierRank.Turai));
        Assert.That(PlayerProgressStore.Experience, Is.Zero);
        Assert.That(PlayerProgressStore.CompletedWeeks, Is.Zero);
        Assert.That(PlayerProgressStore.HasSavedProgress, Is.True);
        Assert.That(PlayerProgressStore.NeedsIntroduction, Is.True);
        Assert.That(GameProgress.HasCompletedAnyTutorial, Is.False);
        Assert.That(MinigameSession.HasSelection, Is.False);
        Assert.That(MinigameSession.ReturningToBase, Is.False);
        // Keep the test from continuing into the video and another scene.
        opening.enabled = false;
        GameTestTools.Get<VideoPlayer>(opening, "videoPlayer").Stop();
    }

    [UnityTest]
    public IEnumerator NormalPlayButton_PreservesProgressAndBlocksASecondNewGameClick()
    {
        PlayerProgressStore.SaveProgress(SoldierRank.RavTurai, 75);
        PlayerProgressStore.MarkIntroductionSeen();
        GameProgress.CompleteTutorial(MinigameId.Kitchen);
        yield return SceneManager.LoadSceneAsync("Opening");
        yield return null;
        var opening = Object.FindFirstObjectByType<OpeningController>();
        GameTestTools.Get<Button>(opening, "playButton").onClick.Invoke();
        Object.FindFirstObjectByType<NewGameController>().StartNewGame();
        Assert.That(PlayerProgressStore.Rank, Is.EqualTo(SoldierRank.RavTurai));
        Assert.That(PlayerProgressStore.Experience, Is.EqualTo(75));
        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.Kitchen), Is.True);
        Assert.That(PlayerProgressStore.HasSeenIntroduction, Is.True);
        opening.enabled = false;
        GameTestTools.Get<VideoPlayer>(opening, "videoPlayer").Stop();
    }
}
