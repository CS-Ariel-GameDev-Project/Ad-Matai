using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

// Exercises the real station, tutorial, saved progress and return buttons across scene loads.
public class MarchingBaseFlowTests : RuntimeGameTests
{
    private static IEnumerator Until(System.Func<bool> condition, string message)
    {
        // The Editor can tick hundreds of test frames before a three-second message ends.
        float deadline = Time.realtimeSinceStartup + 12;
        while (Time.realtimeSinceStartup < deadline)
        {
            if (condition()) yield break;
            yield return null;
        }
        Assert.Fail(message);
    }

    private static MinigameStation Station() => Object.FindObjectsByType<MinigameStation>(FindObjectsSortMode.None)
        .Single(station => station.Game == MinigameId.Marching);

    private static bool BaseReady()
    {
        var player = Object.FindFirstObjectByType<PlayerMovement>();
        return SceneManager.GetActiveScene().name == "MainScene" && !MinigameSession.ReturningToBase
            && player != null && player.enabled;
    }

    private static void FinishSchedule(MarchingSequence sequence)
    {
        GameTestTools.Set(sequence, "startedAt", Time.timeAsDouble - sequence.EndTime - 0.001);
        GameTestTools.Call(sequence, "Update");
    }

    private static void Press(MarchingPlayerInput input, MarchingCommand command)
    {
        if (command == MarchingCommand.Left) input.StepLeft();
        else if (command == MarchingCommand.Right) input.StepRight();
        else input.StopMarching();
    }

    [UnityTest]
    public IEnumerator ParadeStation_RequiresFourLessonsThenUnlocksAllModesAndReturnsToTheSamePoint()
    {
        GameProgress.ResetTutorial(MinigameId.Marching);
        bool rangeDone = GameProgress.HasCompletedTutorial(MinigameId.ShootingRange);
        bool kitchenDone = GameProgress.HasCompletedTutorial(MinigameId.Kitchen);
        bool guardDone = GameProgress.HasCompletedTutorial(MinigameId.GuardDuty);
        Vector2 returnPosition = new Vector2(0, -4.1f);
        MinigameSession.Select(MinigameId.Marching, MinigameMode.Tutorial, returnPosition);
        MinigameSession.RequestReturn(MinigameId.Marching);
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return Until(BaseReady, "Base arrival did not restore player control.");
        // Follow the saved interaction point instead of assuming a fixed map location.
        Object.FindFirstObjectByType<PlayerMovement>().GetComponent<Rigidbody2D>().position =
            (Vector2)Station().transform.position + Vector2.down * 0.2f;
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        returnPosition = Object.FindFirstObjectByType<PlayerMovement>().GetComponent<Rigidbody2D>().position;
        var menu = Object.FindFirstObjectByType<MinigameMenuController>();
        Station().GetComponent<StationInteraction>().Interact();
        Assert.That(GameTestTools.Get<GameObject>(menu, "tutorialPanel").activeSelf, Is.True);
        menu.StartHard();
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainScene"));
        menu.StartTutorial();
        Assert.That(Vector2.Distance(MinigameSession.BaseReturnPosition, returnPosition), Is.LessThan(0.05f));
        yield return Until(() => SceneManager.GetActiveScene().name == "MarchingMG", "Marching scene did not load.");
        yield return null;
        var tutorial = Object.FindFirstObjectByType<MarchingTutorial>();
        var sequence = Object.FindFirstObjectByType<MarchingSequence>();
        var input = Object.FindFirstObjectByType<MarchingPlayerInput>();
        var button = GameTestTools.Get<Button>(tutorial, "continueButton");
        Assert.That(tutorial.Step, Is.EqualTo(MarchingTutorialStep.Left));
        Assert.That(GameTestTools.Get<GameObject[]>(tutorial, "roundHud").All(item => !item.activeSelf), Is.True);

        // A wrong first command must retry, without granting saved completion.
        button.onClick.Invoke();
        GameTestTools.Set(sequence, "startedAt", Time.timeAsDouble - sequence.GetCueTime(0));
        input.StepRight();
        FinishSchedule(sequence);
        Assert.That(tutorial.Step, Is.EqualTo(MarchingTutorialStep.Left));
        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.Marching), Is.False);

        for (int lesson = 0; lesson < 4; lesson++)
        {
            button.onClick.Invoke();
            if (lesson == 3)
                CollectionAssert.AreEqual(new[] { MarchingCommand.Left, MarchingCommand.Right, MarchingCommand.Stop, MarchingCommand.Left, MarchingCommand.Right }, sequence.Cues.Select(cue => cue.command).ToArray());
            for (int i = 0; i < sequence.Cues.Length; i++)
            {
                GameTestTools.Set(sequence, "startedAt", Time.timeAsDouble - sequence.GetCueTime(i));
                GameTestTools.Call(sequence, "Update");
                Press(input, sequence.Cues[i].command);
            }
            FinishSchedule(sequence);
        }
        Assert.That(tutorial.TutorialCompleted, Is.True);
        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.Marching), Is.True);
        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.ShootingRange), Is.EqualTo(rangeDone));
        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.Kitchen), Is.EqualTo(kitchenDone));
        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.GuardDuty), Is.EqualTo(guardDone));
        yield return Until(BaseReady, "Tutorial did not return to the base.");
        yield return null;
        var player = Object.FindFirstObjectByType<PlayerMovement>();
        Assert.That(Vector2.Distance(player.GetComponent<Rigidbody2D>().position, returnPosition), Is.LessThan(0.05f));
        var board = Object.FindFirstObjectByType<CommanderTrainingChecklist>();
        board.OpenChecklist();
        Assert.That(GameTestTools.Get<TrainingChecklistEntry[]>(board, "entries").Single(row => row.game == MinigameId.Marching).completionMark.activeSelf, Is.True);
        board.CloseChecklist();

        // A fully completed board now offers weekly assignments before returning to practice.
        var weeklyDialogue = Object.FindFirstObjectByType<CommanderWeeklyDialogue>();
        if (weeklyDialogue != null && GameTestTools.Get<bool>(weeklyDialogue, "isOpen"))
        {
            weeklyDialogue.NextLine();
            weeklyDialogue.NextLine();
            weeklyDialogue.ReturnToTraining();
        }

        foreach (var mode in new[] { MinigameMode.Easy, MinigameMode.Medium, MinigameMode.Hard })
        {
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            menu = Object.FindFirstObjectByType<MinigameMenuController>();
            Station().GetComponent<StationInteraction>().Interact();
            Assert.That(GameTestTools.Get<GameObject>(menu, "difficultyPanel").activeSelf, Is.True);
            if (mode == MinigameMode.Easy) menu.StartEasy();
            else if (mode == MinigameMode.Medium) menu.StartMedium();
            else menu.StartHard();
            yield return Until(() => SceneManager.GetActiveScene().name == "MarchingMG", "Normal mode did not load.");
            yield return null;
            Assert.That(Object.FindFirstObjectByType<MarchingDifficultySettings>().IsTutorial, Is.False);
            Assert.That(Object.FindFirstObjectByType<MarchingTimingJudge>().RequiredScore, Is.EqualTo(mode == MinigameMode.Easy ? 2000 : mode == MinigameMode.Medium ? 3000 : 4000));
            sequence = Object.FindFirstObjectByType<MarchingSequence>();
            FinishSchedule(sequence);
            var result = Object.FindFirstObjectByType<MarchingRoundView>();
            var panel = GameTestTools.Get<GameObject>(result, "endPanel");
            Assert.That(panel.activeSelf, Is.True);
            if (mode == MinigameMode.Easy)
            {
                panel.transform.Find("ResultCard/PlayAgainButton").GetComponent<Button>().onClick.Invoke();
                yield return Until(() => sequence == null, "Replay did not reload the mode.");
                yield return null;
                sequence = Object.FindFirstObjectByType<MarchingSequence>();
                Assert.That(sequence.IsRunning, Is.True);
                FinishSchedule(sequence);
                result = Object.FindFirstObjectByType<MarchingRoundView>();
                panel = GameTestTools.Get<GameObject>(result, "endPanel");
            }
            panel.transform.Find("ResultCard/ReturnToBaseButton").GetComponent<Button>().onClick.Invoke();
            yield return Until(BaseReady, "Return button did not load the base.");
            yield return null;
            player = Object.FindFirstObjectByType<PlayerMovement>();
            Assert.That(Vector2.Distance(player.GetComponent<Rigidbody2D>().position, returnPosition), Is.LessThan(0.05f));
        }
    }

    [UnityTest]
    public IEnumerator DirectHardEntry_StillRequiresTheTutorial()
    {
        GameProgress.ResetTutorial(MinigameId.Marching);
        MinigameSession.Select(MinigameId.Marching, MinigameMode.Hard, Vector2.zero);
        yield return SceneManager.LoadSceneAsync("MarchingMG");
        yield return null;
        Assert.That(Object.FindFirstObjectByType<MarchingDifficultySettings>().IsTutorial, Is.True);
        Assert.That(Object.FindFirstObjectByType<MarchingTutorial>().Step, Is.EqualTo(MarchingTutorialStep.Left));
        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.Marching), Is.False);
    }
}
