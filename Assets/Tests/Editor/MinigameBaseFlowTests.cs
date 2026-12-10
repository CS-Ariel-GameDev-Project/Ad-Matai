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

// Exercises real proximity input and scene transitions, preserving saved player progress.
public class MinigameBaseFlowTests : RuntimeGameTests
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
        InputSystem.SetDeviceUsage(keyboard, "BaseConnectionTest");
        unsubscribe.Add(() => InputSystem.RemoveDevice(keyboard));
    }

    [UnityTest]
    public IEnumerator KitchenDoor_ForcesTutorialThenUnlocksHardAndReturnsToTheSamePosition()
    {
        GameProgress.CompleteTutorial(MinigameId.ShootingRange);
        GameProgress.ResetTutorial(MinigameId.Kitchen);
        MinigameSession.Select(MinigameId.Kitchen, MinigameMode.Tutorial, new Vector2(-17, 0.1f));
        MinigameSession.RequestReturn(MinigameId.Kitchen);
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return null;
        var station = KitchenStation();
        var interaction = station.GetComponent<StationInteraction>();
        var menu = UnityEngine.Object.FindFirstObjectByType<MinigameMenuController>();

        yield return PlacePlayer(new Vector2(-10, -4));
        PressE(interaction);
        Assert.That(GameTestTools.Get<bool>(menu, "isOpen"), Is.False, "E must not open a distant station.");
        yield return PlacePlayer(station.transform.position);
        Vector2 returnPosition = UnityEngine.Object.FindFirstObjectByType<PlayerMovement>().GetComponent<Rigidbody2D>().position;
        PressE(interaction);
        Assert.That(GameTestTools.Get<GameObject>(menu, "tutorialPanel").activeSelf, Is.True);
        Assert.That(GameTestTools.Get<GameObject>(menu, "difficultyPanel").activeSelf, Is.False);
        Assert.That(GameTestTools.Get<TMP_Text>(menu, "tutorialTitle").text, Does.Contain("מטבח"));
        menu.StartHard();
        Assert.That(GameTestTools.Get<bool>(menu, "isLoading"), Is.False, "The kitchen tutorial cannot be bypassed.");
        menu.StartTutorial();

        yield return Until(() => SceneManager.GetActiveScene().name == "KitchenMG", "Kitchen tutorial scene did not load.");
        yield return null;
        Assert.That(MinigameSession.SelectedGame, Is.EqualTo(MinigameId.Kitchen));
        var tutorial = UnityEngine.Object.FindFirstObjectByType<KitchenTutorial>();
        var order = UnityEngine.Object.FindFirstObjectByType<KitchenOrder>();
        var round = UnityEngine.Object.FindFirstObjectByType<KitchenRound>();
        Assert.That(round.IsTimed, Is.False);
        var next = GameTestTools.Get<UnityEngine.UI.Button>(tutorial, "continueButton");
        var steps = new[] { KitchenTutorialStep.SingleFood, KitchenTutorialStep.WrongFood, KitchenTutorialStep.MultipleFoods };
        foreach (var step in steps)
        {
            yield return Until(() => tutorial.Step == step && order.IsAcceptingOrders, "Tutorial lesson did not become ready.");
            if (step == KitchenTutorialStep.WrongFood)
                GameObject.Find("SaladStation").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            else
                foreach (var food in order.RequiredFoods.ToArray())
                    GameObject.Find(food + "Station").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return Until(() => next.gameObject.activeSelf, "Lesson did not finish.");
            next.onClick.Invoke();
        }

        yield return Until(() => tutorial.TutorialCompleted, "Tutorial did not complete.");
        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.Kitchen), Is.True);
        yield return Until(() => SceneManager.GetActiveScene().name == "MainScene", "Tutorial did not return to the base.");
        yield return null;
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerMovement>();
        Assert.That(player.enabled, Is.True);
        Assert.That(Vector2.Distance(player.GetComponent<Rigidbody2D>().position, returnPosition), Is.LessThan(0.05f));
        Assert.That(GameObject.Find("Bus"), Is.Null, "Returning should not replay the bus arrival.");

        station = KitchenStation();
        yield return PlacePlayer(returnPosition);
        menu = UnityEngine.Object.FindFirstObjectByType<MinigameMenuController>();
        PressE(station.GetComponent<StationInteraction>());
        Assert.That(GameTestTools.Get<GameObject>(menu, "difficultyPanel").activeSelf, Is.True);
        Assert.That(GameTestTools.Get<GameObject>(menu, "tutorialPanel").activeSelf, Is.False);
        menu.StartHard();
        yield return Until(() => SceneManager.GetActiveScene().name == "KitchenMG", "Selected kitchen round did not load.");
        yield return null;
        order = UnityEngine.Object.FindFirstObjectByType<KitchenOrder>();
        round = UnityEngine.Object.FindFirstObjectByType<KitchenRound>();
        yield return Until(() => order.IsAcceptingOrders, "Hard round did not start.");
        Assert.That(round.IsTimed, Is.True);
        Assert.That(round.RequiredCustomers, Is.EqualTo(8));
        Assert.That(order.RequiredFoods.Count, Is.InRange(2, 3));
        Assert.That(MinigameSession.Mode, Is.EqualTo(MinigameMode.Hard));
        var timer = UnityEngine.Object.FindFirstObjectByType<KitchenRoundTimer>();
        GameTestTools.Set(timer, "timeRemaining", 0f);
        yield return Until(() => round.IsOver, "Round did not expire.");
        GameObject.Find("ReturnToBaseButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        yield return Until(() => SceneManager.GetActiveScene().name == "MainScene", "Result button did not return to the base.");
        yield return null;
        player = UnityEngine.Object.FindFirstObjectByType<PlayerMovement>();
        Assert.That(Vector2.Distance(player.GetComponent<Rigidbody2D>().position, returnPosition), Is.LessThan(0.05f));
        Assert.That(player.enabled, Is.True);
        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.ShootingRange), Is.True);
    }

    private static MinigameStation KitchenStation()
    {
        return UnityEngine.Object.FindObjectsByType<MinigameStation>(FindObjectsSortMode.None)
            .First(station => station.Game == MinigameId.Kitchen);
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
        action.ApplyBindingOverride(0, "<Keyboard>{BaseConnectionTest}/e");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
        InputSystem.Update();
        GameTestTools.Call(station, "Update");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        InputSystem.Update();
    }

    private static IEnumerator Until(Func<bool> condition, string message)
    {
        float deadline = Time.realtimeSinceStartup + 12;
        while (!condition() && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(condition(), Is.True, message);
    }
}
