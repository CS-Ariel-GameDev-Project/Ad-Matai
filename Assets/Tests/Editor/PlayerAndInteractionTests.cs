using NUnit.Framework;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public class PlayerAndInteractionTests : RuntimeGameTests
{
    private PlayerMovement player;
    private Keyboard keyboard;

    protected override void AfterEnterGame()
    {
        Assert.That(Application.isPlaying, Is.True, "Input actions must be tested in Play Mode.");
        // The Test Runner may own focus instead of the Game view. Restore this
        // temporary setting in teardown; the saved input asset is not edited.
        var previousFocus = InputSystem.settings.editorInputBehaviorInPlayMode;
        var previousBackground = InputSystem.settings.backgroundBehavior;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode =
            InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        unsubscribe.Add(() => InputSystem.settings.editorInputBehaviorInPlayMode = previousFocus);
        unsubscribe.Add(() => InputSystem.settings.backgroundBehavior = previousBackground);
        player = GameTestTools.Player();
        keyboard = InputSystem.AddDevice<Keyboard>();
        // Restrict this action to the test keyboard, leaving the real one alone.
        InputSystem.SetDeviceUsage(keyboard, "AdMataiTest");
        var action = GameTestTools.Get<InputAction>(player, "moveAction");
        action.ApplyBindingOverride(1, "<Keyboard>{AdMataiTest}/upArrow");
        action.ApplyBindingOverride(2, "<Keyboard>{AdMataiTest}/downArrow");
        action.ApplyBindingOverride(3, "<Keyboard>{AdMataiTest}/leftArrow");
        action.ApplyBindingOverride(4, "<Keyboard>{AdMataiTest}/rightArrow");
        unsubscribe.Add(() => InputSystem.RemoveDevice(keyboard));
    }

    private void Press(params Key[] keys)
    {
        var action = GameTestTools.Get<InputAction>(player, "moveAction");
        Assert.That(action.enabled, Is.True, "Player movement action is not enabled.");
        Assert.That(action.controls.Count, Is.EqualTo(4), "Test keyboard bindings did not resolve.");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        InputSystem.Update();
        foreach (var key in keys) Assert.That(keyboard[key].isPressed, Is.True, "Queued test key was not processed: " + key);
        GameTestTools.Call(player, "Update");
    }

    [TestCase(Key.DownArrow, 0, 0, -3)]
    [TestCase(Key.UpArrow, 1, 0, 3)]
    [TestCase(Key.LeftArrow, 2, -3, 0)]
    [TestCase(Key.RightArrow, 3, 3, 0)]
    public void ArrowKey_MovesAndAnimatesInMatchingDirection(Key key, int facing, float x, float y)
    {
        Press(key);
        Assert.That(player.GetComponent<Rigidbody2D>().linearVelocity, Is.EqualTo(new Vector2(x, y)));
        Assert.That(player.GetComponent<Animator>().GetInteger("Direction"), Is.EqualTo(facing));
        Assert.That(player.GetComponent<Animator>().GetBool("IsMoving"), Is.True);
    }

    [Test]
    public void DiagonalInput_UsesHorizontalPriorityWithoutExtraSpeed()
    {
        Press(Key.RightArrow, Key.UpArrow);
        Assert.That(player.GetComponent<Rigidbody2D>().linearVelocity, Is.EqualTo(Vector2.right * 3));
    }

    [Test]
    public void OppositeKeys_CancelMovement()
    {
        Press(Key.LeftArrow, Key.RightArrow);
        Assert.That(player.GetComponent<Rigidbody2D>().linearVelocity, Is.EqualTo(Vector2.zero));
    }

    [Test]
    public void KeyReleased_StopsMovementAndKeepsLastFacing()
    {
        Press(Key.LeftArrow);
        Press();
        Assert.That(player.GetComponent<Rigidbody2D>().linearVelocity, Is.EqualTo(Vector2.zero));
        Assert.That(player.GetComponent<Animator>().GetInteger("Direction"), Is.EqualTo(2));
        Assert.That(player.GetComponent<Animator>().GetBool("IsMoving"), Is.False);
    }

    [Test]
    public void DisabledPlayer_StopsImmediatelyAndDisablesInputAction()
    {
        Press(Key.UpArrow);
        GameTestTools.Call(player, "OnDisable");
        Assert.That(player.GetComponent<Rigidbody2D>().linearVelocity, Is.EqualTo(Vector2.zero));
        Assert.That(GameTestTools.Get<InputAction>(player, "moveAction").enabled, Is.False);
        Assert.That(player.GetComponent<Animator>().GetBool("IsMoving"), Is.False);
    }

    private StationInteraction CreateStation(out GameObject prompt, out UnityEvent onInteract)
    {
        prompt = GameTestTools.Object("Press E");
        var stationObject = GameTestTools.Object("Station", false);
        var station = stationObject.AddComponent<StationInteraction>();
        GameTestTools.Set(station, "interactionPrompt", prompt);
        onInteract = GameTestTools.Get<UnityEvent>(station, "onInteract");
        stationObject.SetActive(true);
        return station;
    }

    [Test]
    public void Station_RequiresNearbyControllablePlayerAndHidesPromptOnExit()
    {
        var station = CreateStation(out var prompt, out var onInteract);
        int calls = 0;
        onInteract.AddListener(() => calls++);
        station.Interact();
        Assert.That(calls, Is.Zero);
        var collider = player.gameObject.AddComponent<BoxCollider2D>();
        GameTestTools.Call(station, "OnTriggerEnter2D", collider);
        GameTestTools.Call(station, "Update");
        Assert.That(prompt.activeSelf, Is.True);
        station.Interact();
        Assert.That(calls, Is.EqualTo(1));
        player.enabled = false;
        station.Interact();
        GameTestTools.Call(station, "Update");
        Assert.That(calls, Is.EqualTo(1));
        Assert.That(prompt.activeSelf, Is.False);
        player.enabled = true;
        GameTestTools.Call(station, "OnTriggerExit2D", collider);
        station.Interact();
        Assert.That(calls, Is.EqualTo(1));
    }

    [Test]
    public void Station_IgnoresNonPlayerCollider()
    {
        var station = CreateStation(out var prompt, out var onInteract);
        var collider = GameTestTools.Object("Scenery").AddComponent<BoxCollider2D>();
        GameTestTools.Call(station, "OnTriggerEnter2D", collider);
        GameTestTools.Call(station, "Update");
        Assert.That(prompt.activeSelf, Is.False);
    }

    [Test]
    public void Station_FindsPlayerThroughChildCollider()
    {
        var station = CreateStation(out var prompt, out var onInteract);
        var child = GameTestTools.Object("Feet");
        child.transform.SetParent(player.transform);
        GameTestTools.Call(station, "OnTriggerEnter2D", child.AddComponent<BoxCollider2D>());
        GameTestTools.Call(station, "Update");
        Assert.That(prompt.activeSelf, Is.True);
        GameTestTools.Call(station, "OnDisable");
        Assert.That(prompt.activeSelf, Is.False);
    }
}
