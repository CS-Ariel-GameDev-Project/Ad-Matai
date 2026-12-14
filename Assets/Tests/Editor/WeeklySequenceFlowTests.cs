using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class WeeklySequenceFlowTests : RuntimeGameTests
{
    [UnityTest]
    public IEnumerator PerfectWeek_VisitsAllGamesPaysOnceReturnsFromHomeAndRequiresPromotion()
    {
        yield return LoadBase();
        yield return null;
        var sequence = WeeklyGameSequence.Instance;
        GameTestTools.Set(sequence, "resultPause", 0f);
        GameTestTools.Set(sequence, "transitionDuration", 0f);
        var board = Object.FindFirstObjectByType<CommanderTrainingChecklist>();
        board.OpenChecklist();
        board.CloseChecklist();
        var invitation = Object.FindFirstObjectByType<CommanderWeeklyDialogue>();
        invitation.NextLine();
        invitation.NextLine();
        invitation.AcceptAssignments();
        invitation.NextLine();
        yield return Until(() => sequence.CurrentRun != null && !sequence.IsLoading, "First assignment did not load.");
        var games = new System.Collections.Generic.HashSet<MinigameId>();
        for (int i = 0; i < 4; i++)
        {
            yield return null;
            var game = sequence.CurrentRun.CurrentAssignment.Game;
            games.Add(game);
            Assert.That(MinigameSession.Mode, Is.EqualTo(MinigameMode.Easy));
            FinishActualGame(game, true);
            int expected = i == 3 ? 100 : (i + 1) * 10;
            Assert.That(PlayerProgressStore.Experience, Is.EqualTo(expected));
            Assert.That(WeeklyGameSequence.TryCompleteRound(game, true), Is.True);
            Assert.That(PlayerProgressStore.Experience, Is.EqualTo(expected), "Duplicate callbacks must not award XP twice.");
            if (i < 3)
                yield return Until(() => !sequence.IsLoading && MinigameSession.SelectedGame != game, "Next assignment did not load.");
        }
        Assert.That(games.Count, Is.EqualTo(4));
        Assert.That(sequence.CurrentRun.HasEarnedLeave, Is.True);
        Assert.That(PlayerProgressStore.CompletedWeeks, Is.EqualTo(1));
        yield return Until(() => SummaryVisible(sequence), "Week summary did not open.");
        sequence.ReturnToBase();
        yield return Until(() => SceneManager.GetActiveScene().name == "MainScene", "Base did not reload.");
        SpeedUpArrival();
        yield return Until(() => Object.FindFirstObjectByType<CommanderDialogue>() != null &&
            GameTestTools.Get<bool>(Object.FindFirstObjectByType<CommanderDialogue>(), "isOpen"), "Weekend greeting did not start.");
        var commander = Object.FindFirstObjectByType<CommanderDialogue>();
        var text = GameTestTools.Get<TMP_Text>(commander, "dialogueText");
        Assert.That(text.text, Is.EqualTo("מקווה שנהנית בסופ״ש."));
        commander.NextLine();
        Assert.That(text.text, Is.EqualTo("עוד שבוע מוצלח לפנינו."));
        commander.NextLine();
        Assert.That(Object.FindObjectsByType<WeeklyGameSequence>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
        Assert.That(Object.FindFirstObjectByType<PlayerExperience>().Experience, Is.EqualTo(100));

        board = Object.FindFirstObjectByType<CommanderTrainingChecklist>();
        board.OpenChecklist();
        invitation = Object.FindFirstObjectByType<CommanderWeeklyDialogue>();
        Assert.That(GameTestTools.Get<TMP_Text[]>(invitation, "dialogueLines")[0].text, Does.Contain("ותיק"));
        Assert.That(GameTestTools.Get<GameObject>(invitation, "acceptButton").activeSelf, Is.False);
        sequence.StartWeek();
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainScene"));
        invitation.NextLine();

        var office = Object.FindObjectsByType<PromotionOffice>(FindObjectsSortMode.None)
            .Single(item => !GameTestTools.Get<bool>(item, "isPersonnelOffice"));
        office.Interact();
        commander.NextLine();
        Assert.That(PlayerProgressStore.Rank, Is.EqualTo(SoldierRank.Turai));
        commander.NextLine();
        yield return Until(() => PlayerProgressStore.Rank == SoldierRank.RavTurai,
            "Promotion ceremony did not finish.");
        Assert.That(PlayerProgressStore.Rank, Is.EqualTo(SoldierRank.RavTurai));
        Assert.That(Object.FindFirstObjectByType<PlayerExperience>().Rank, Is.EqualTo(SoldierRank.RavTurai));
        Assert.That(PlayerProgressStore.Experience, Is.Zero);
        Assert.That(PlayerProgressStore.HasPendingPromotion, Is.False);
        sequence.StartWeek();
        yield return Until(() => !sequence.IsLoading && SceneManager.GetActiveScene().name != "MainScene", "Promoted player could not start another week.");
        Assert.That(sequence.CurrentRun.CompletedGames, Is.Zero);
    }

    [UnityTest]
    public IEnumerator OneFailedGame_StillAwardsFiftyExperienceForThreeSuccesses()
    {
        yield return LoadBase();
        yield return null;
        var sequence = WeeklyGameSequence.Instance;
        GameTestTools.Set(sequence, "resultPause", 0f);
        GameTestTools.Set(sequence, "transitionDuration", 0f);
        sequence.StartWeek();
        yield return Until(() => !sequence.IsLoading, "First game did not load.");
        for (int i = 0; i < 4; i++)
        {
            yield return null;
            var game = sequence.CurrentRun.CurrentAssignment.Game;
            FinishActualGame(game, i != 0);
            if (i < 3)
                yield return Until(() => !sequence.IsLoading && MinigameSession.SelectedGame != game, "Next game did not load.");
        }
        yield return Until(() => SummaryVisible(sequence), "Summary did not open.");
        Assert.That(sequence.CurrentRun.HasEarnedLeave, Is.True);
        Assert.That(PlayerProgressStore.Experience, Is.EqualTo(50));
        Assert.That(PlayerProgressStore.HasPendingPromotion, Is.False);
    }

    [UnityTest]
    public IEnumerator TwoFailures_EndTheAttemptKeepEarnedXpAndAllowANewWeek()
    {
        yield return LoadBase();
        yield return null;
        var sequence = WeeklyGameSequence.Instance;
        GameTestTools.Set(sequence, "resultPause", 0f);
        GameTestTools.Set(sequence, "transitionDuration", 0f);
        sequence.StartWeek();
        yield return Until(() => !sequence.IsLoading, "First game did not load.");
        for (int i = 0; i < 3; i++)
        {
            yield return null;
            var game = sequence.CurrentRun.CurrentAssignment.Game;
            FinishActualGame(game, i == 0);
            if (i < 2)
                yield return Until(() => !sequence.IsLoading && MinigameSession.SelectedGame != game, "Next game did not load.");
        }
        yield return Until(() => SummaryVisible(sequence), "Failed week summary did not open.");
        Assert.That(sequence.CurrentRun.CompletedGames, Is.EqualTo(3));
        Assert.That(sequence.CurrentRun.Failures, Is.EqualTo(2));
        Assert.That(sequence.CurrentRun.HasEarnedLeave, Is.False);
        Assert.That(PlayerProgressStore.Experience, Is.EqualTo(10));
        sequence.ReturnToBase();
        yield return Until(() => SceneManager.GetActiveScene().name == "MainScene" && !sequence.IsLoading, "Failed week did not return.");
        var commander = Object.FindFirstObjectByType<CommanderDialogue>();
        Assert.That(GameTestTools.Get<TMP_Text>(commander, "dialogueText").text, Does.Contain("לא הצלחת"));
        commander.NextLine();
        commander.NextLine();
        var board = Object.FindFirstObjectByType<CommanderTrainingChecklist>();
        board.OpenChecklist();
        var invitation = Object.FindFirstObjectByType<CommanderWeeklyDialogue>();
        var lines = GameTestTools.Get<TMP_Text[]>(invitation, "dialogueLines");
        Assert.That(lines[0].text, Is.EqualTo("רוצה לצאת הביתה?"));
        Assert.That(lines[1].text, Is.EqualTo("בוא תעשה את המשימות השבועיות."));
        invitation.NextLine();
        invitation.ReturnToTraining();
        sequence.StartWeek();
        yield return Until(() => !sequence.IsLoading && SceneManager.GetActiveScene().name != "MainScene", "Retry week did not start.");
        Assert.That(sequence.CurrentRun.CompletedGames, Is.Zero);
        Assert.That(PlayerProgressStore.Experience, Is.EqualTo(10));
    }

    private static AsyncOperation LoadBase()
    {
        foreach (MinigameId game in Enum.GetValues(typeof(MinigameId))) GameProgress.CompleteTutorial(game);
        MinigameSession.Select(MinigameId.Kitchen, MinigameMode.Easy, new Vector2(0, -6.78f));
        MinigameSession.RequestReturn(MinigameId.Kitchen);
        return SceneManager.LoadSceneAsync("MainScene");
    }

    private static bool SummaryVisible(WeeklyGameSequence sequence)
    {
        var view = GameTestTools.Get<WeeklyRunSummaryView>(sequence, "summaryView");
        var panel = GameTestTools.Get<GameObject>(view, "summaryPanel");
        if (!panel.activeSelf) return false;
        var artwork = GameTestTools.Get<UnityEngine.UI.Image>(view, "resultArtwork");
        var expected = GameTestTools.Get<Sprite>(view,
            sequence.CurrentRun.HasEarnedLeave ? "homeLeaveArtwork" : "stayOnBaseArtwork");
        Assert.That(artwork.sprite, Is.EqualTo(expected));
        Assert.That(artwork.gameObject.activeInHierarchy, Is.True);
        var button = panel.GetComponentInChildren<UnityEngine.UI.Button>(true);
        Assert.That(button.gameObject.activeInHierarchy && button.interactable, Is.True);
        Assert.That(button.onClick.GetPersistentTarget(0), Is.EqualTo(sequence));
        Assert.That(GameTestTools.Get<TMP_Text>(view, "experienceText").text,
            Is.EqualTo("+" + sequence.CurrentRun.ExperienceEarned + " XP"));
        return true;
    }

    private static void SpeedUpArrival()
    {
        var arrival = Object.FindFirstObjectByType<ArrivalController>();
        GameTestTools.Set(arrival, "busSpeed", 200f);
        GameTestTools.Set(arrival, "walkSpeed", 100f);
        GameTestTools.Set(arrival, "walkingDelay", 0f);
    }

    private static void FinishActualGame(MinigameId game, bool passed)
    {
        if (game == MinigameId.ShootingRange)
        {
            var score = Object.FindFirstObjectByType<ShootingRangeScore>();
            var spawner = Object.FindFirstObjectByType<WaveSpawner>();
            GameTestTools.Set(score, "currentScore", passed ? spawner.TargetScoreToPass : 0);
            var timer = Object.FindFirstObjectByType<ShootingRangeTimer>();
            timer.StopTimer();
            GameTestTools.Call(timer, "TriggerTimerExpired");
        }
        else if (game == MinigameId.Kitchen)
        {
            var round = Object.FindFirstObjectByType<KitchenRound>();
            GameTestTools.Set(round, "<CustomersServed>k__BackingField", passed ? round.RequiredCustomers : 0);
            round.EndRound();
        }
        else if (game == MinigameId.GuardDuty)
        {
            Object.FindFirstObjectByType<ChairBalanceController>().StopBalancing();
            Object.FindFirstObjectByType<ShiftTimer>().StopTimer();
            GameTestTools.Call(Object.FindFirstObjectByType<EndResultPanel>(), passed ? "HandleWin" : "HandleLose");
        }
        else
        {
            var sequence = Object.FindFirstObjectByType<MarchingSequence>();
            var judge = Object.FindFirstObjectByType<MarchingTimingJudge>();
            GameTestTools.Set(judge, "points", passed ? judge.RequiredScore : 0);
            GameTestTools.Set(sequence, "startedAt", Time.timeAsDouble - sequence.EndTime - .1);
            GameTestTools.Call(sequence, "Update");
        }
    }

    private static IEnumerator Until(Func<bool> condition, string message)
    {
        double deadline = Time.realtimeSinceStartupAsDouble + 25;
        while (!condition() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
        Assert.That(condition(), Is.True, message);
    }
}

