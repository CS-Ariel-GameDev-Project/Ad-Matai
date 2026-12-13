using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Checks station entry and scene boundaries while preserving the player's saved progress.
public class GuardDutyBaseFlowTests : RuntimeGameTests
{
    private Keyboard keyboard;

    protected override void AfterEnterGame()
    {
        var previousFocus = InputSystem.settings.editorInputBehaviorInPlayMode;
        var previousBackground = InputSystem.settings.backgroundBehavior;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        unsubscribe.Add(() => InputSystem.settings.editorInputBehaviorInPlayMode = previousFocus);
        unsubscribe.Add(() => InputSystem.settings.backgroundBehavior = previousBackground);
        keyboard = InputSystem.AddDevice<Keyboard>();
        InputSystem.SetDeviceUsage(keyboard, "GuardStationTest");
        unsubscribe.Add(() => InputSystem.RemoveDevice(keyboard));
    }

    [UnityTest]
    public IEnumerator GuardStation_RequiresTrainingThenStartsEachSelectedModeAndReturnsToItsDoor()
    {
        GameProgress.ResetTutorial(MinigameId.GuardDuty);
        GameProgress.ResetTutorial(MinigameId.ShootingRange);
        GameProgress.CompleteTutorial(MinigameId.Kitchen);
        MinigameSession.Select(MinigameId.GuardDuty, MinigameMode.Tutorial, new Vector2(-2.6f, -9.2f));
        MinigameSession.RequestReturn(MinigameId.GuardDuty);
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return null;
        var station = GuardStation();
        var menu = UnityEngine.Object.FindFirstObjectByType<MinigameMenuController>();
        yield return PlacePlayer(new Vector2(-8, -8));
        PressE(station.GetComponent<StationInteraction>());
        Assert.That(GameTestTools.Get<bool>(menu, "isOpen"), Is.False);
        yield return PlacePlayer(station.transform.position);
        var returnPosition = UnityEngine.Object.FindFirstObjectByType<PlayerMovement>().GetComponent<Rigidbody2D>().position;
        PressE(station.GetComponent<StationInteraction>());
        Assert.That(GameTestTools.Get<GameObject>(menu, "tutorialPanel").activeSelf, Is.True);
        Assert.That(GameTestTools.Get<TMP_Text>(menu, "tutorialTitle").text, Does.Contain("ש״ג"));
        menu.StartHard();
        Assert.That(GameTestTools.Get<bool>(menu, "isLoading"), Is.False);
        menu.StartTutorial();
        yield return Until(() => SceneManager.GetActiveScene().name == "GuardDutyMG", "Guard tutorial did not load.");
        yield return null;
        var flow = UnityEngine.Object.FindFirstObjectByType<GuardDutyModeFlow>();
        var chair = UnityEngine.Object.FindFirstObjectByType<ChairBalanceController>();
        var timer = UnityEngine.Object.FindFirstObjectByType<ShiftTimer>(FindObjectsInactive.Include);
        var banner = GameTestTools.Get<TMP_Text>(flow, "tutorialBannerText");
        Assert.That(GameObject.Find("Canvas/MinigameDifficultyPanel"), Is.Null);
        Assert.That(GameTestTools.Get<bool>(flow, "isRunningGuidedTutorial"), Is.True);

        // Supply the lesson's achieved tilt signals; chair physics is covered by gameplay itself.
        chair.StopBalancing();
        GameTestTools.Call(flow, "HandleNormalizedTiltChanged", 0.5f);
        yield return Until(() => banner.text.Contains("ימינה"), "Right-tilt lesson did not start.");
        GameTestTools.Call(flow, "HandleNormalizedTiltChanged", -0.5f);
        yield return Until(() => GameTestTools.Get<bool>(timer, "isRunning"), "Practice shift did not start.");
        chair.StopBalancing();
        GameTestTools.Set(flow, "tutorialPracticeElapsed", 10f);
        yield return Until(() => GameProgress.HasCompletedTutorial(MinigameId.GuardDuty), "Tutorial completion was not saved.");
        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.ShootingRange), Is.False);
        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.Kitchen), Is.True);
        yield return Until(() => SceneManager.GetActiveScene().name == "MainScene", "Tutorial did not return to the base.");
        yield return null;
        AssertReturnPosition(returnPosition);

        var board = UnityEngine.Object.FindFirstObjectByType<CommanderTrainingChecklist>();
        board.OpenChecklist();
        var guardEntry = GameTestTools.Get<TrainingChecklistEntry[]>(board, "entries").Single(entry => entry.isConnected && entry.game == MinigameId.GuardDuty);
        Assert.That(guardEntry.completionMark.activeSelf, Is.True);
        board.CloseChecklist();

        foreach (var mode in new[] { MinigameMode.Easy, MinigameMode.Medium, MinigameMode.Hard })
        {
            station = GuardStation();
            yield return PlacePlayer(returnPosition);
            menu = UnityEngine.Object.FindFirstObjectByType<MinigameMenuController>();
            PressE(station.GetComponent<StationInteraction>());
            Assert.That(GameTestTools.Get<GameObject>(menu, "difficultyPanel").activeSelf, Is.True);
            if (mode == MinigameMode.Easy) menu.StartEasy();
            else if (mode == MinigameMode.Medium) menu.StartMedium();
            else menu.StartHard();
            yield return Until(() => SceneManager.GetActiveScene().name == "GuardDutyMG", "Selected guard mode did not load.");
            yield return null;
            flow = UnityEngine.Object.FindFirstObjectByType<GuardDutyModeFlow>();
            chair = UnityEngine.Object.FindFirstObjectByType<ChairBalanceController>();
            timer = UnityEngine.Object.FindFirstObjectByType<ShiftTimer>(FindObjectsInactive.Include);
            var preset = GameTestTools.Get<GuardDutyModeFlow.DifficultyPreset>(flow, mode.ToString().ToLowerInvariant() + "Preset");
            Assert.That(GameTestTools.Get<bool>(flow, "isRunningGuidedTutorial"), Is.False);
            Assert.That(GameTestTools.Get<float>(chair, "maxTiltAngle"), Is.EqualTo(preset.maxTiltAngle));
            Assert.That(GameTestTools.Get<float>(chair, "gravityTorque"), Is.EqualTo(preset.gravityTorque));
            Assert.That(GameTestTools.Get<float>(chair, "playerTorque"), Is.EqualTo(preset.playerTorque));
            Assert.That(GameTestTools.Get<float>(chair, "drowsinessJitter"), Is.EqualTo(preset.drowsinessJitter));
            Assert.That(GameTestTools.Get<float>(timer, "shiftDurationSeconds"), Is.EqualTo(preset.shiftDurationSeconds));
            chair.StopBalancing();
            var end = UnityEngine.Object.FindFirstObjectByType<EndResultPanel>();
            GameTestTools.Call(end, "HandleLose");
            var retry = GameTestTools.Get<UnityEngine.UI.Button>(end, "retryButton");
            retry.onClick.Invoke();
            Assert.That(GameTestTools.Get<bool>(timer, "isRunning"), Is.True);
            Assert.That(GameTestTools.Get<float>(timer, "remainingTime"), Is.EqualTo(preset.shiftDurationSeconds));
            chair.StopBalancing();
            GameTestTools.Set(timer, "remainingTime", 0f);
            yield return Until(() => GameTestTools.Get<GameObject>(end, "panelRoot").activeSelf, "Result did not open.");
            GameObject.Find("Canvas/EndPanelHolder/EndPanel/ReturnToBaseButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return Until(() => SceneManager.GetActiveScene().name == "MainScene", "Result did not return to the base.");
            yield return null;
            AssertReturnPosition(returnPosition);
        }
    }

    [UnityTest]
    public IEnumerator UntrainedDirectEntry_CannotBypassTheTutorialWithAHardSelection()
    {
        GameProgress.ResetTutorial(MinigameId.GuardDuty);
        MinigameSession.Select(MinigameId.GuardDuty, MinigameMode.Hard, Vector2.zero);
        yield return SceneManager.LoadSceneAsync("GuardDutyMG");
        yield return null;
        var flow = UnityEngine.Object.FindFirstObjectByType<GuardDutyModeFlow>();
        Assert.That(GameTestTools.Get<bool>(flow, "isRunningGuidedTutorial"), Is.True);
        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.GuardDuty), Is.False);
    }

    private static MinigameStation GuardStation() => UnityEngine.Object.FindObjectsByType<MinigameStation>(FindObjectsSortMode.None).Single(station => station.Game == MinigameId.GuardDuty);

    private static void AssertReturnPosition(Vector2 expected)
    {
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerMovement>();
        Assert.That(player.enabled, Is.True);
        Assert.That(Vector2.Distance(player.GetComponent<Rigidbody2D>().position, expected), Is.LessThan(0.05f));
        var arrival = UnityEngine.Object.FindFirstObjectByType<ArrivalController>();
        Assert.That(GameTestTools.Get<Transform>(arrival, "bus").gameObject.activeSelf, Is.False);
    }

    private static IEnumerator PlacePlayer(Vector2 position)
    {
        var body = UnityEngine.Object.FindFirstObjectByType<PlayerMovement>().GetComponent<Rigidbody2D>();
        body.position = position;
        body.linearVelocity = Vector2.zero;
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        yield return null;
    }

    private void PressE(StationInteraction station)
    {
        var action = GameTestTools.Get<InputAction>(station, "interactAction");
        action.ApplyBindingOverride(0, "<Keyboard>{GuardStationTest}/e");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
        InputSystem.Update();
        GameTestTools.Call(station, "Update");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        InputSystem.Update();
    }

    private static IEnumerator Until(Func<bool> condition, string message)
    {
        float deadline = Time.realtimeSinceStartup + 12f;
        while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.That(condition(), Is.True, message);
    }
}
