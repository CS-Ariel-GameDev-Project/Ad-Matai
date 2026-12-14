using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Reads the player's marching commands. Each press plays one step, then closes the feet.
// Attach to the marching player. Timing is judged by MarchingTimingJudge.
[RequireComponent(typeof(MarchingSoldierAnimation))]
public class MarchingPlayerInput : MonoBehaviour
{
    private MarchingSoldierAnimation soldier;
    private InputAction leftStepAction;
    private InputAction rightStepAction;
    private InputAction stopAction;

    public event Action<MarchingCommand> CommandPressed;

    private void Awake()
    {
        soldier = GetComponent<MarchingSoldierAnimation>();
        leftStepAction = new InputAction("LeftStep", InputActionType.Button, "<Keyboard>/leftArrow");
        rightStepAction = new InputAction("RightStep", InputActionType.Button, "<Keyboard>/rightArrow");
        stopAction = new InputAction("StopMarching", InputActionType.Button, "<Keyboard>/downArrow");
    }

    private void OnEnable()
    {
        leftStepAction.Enable();
        rightStepAction.Enable();
        stopAction.Enable();
    }

    private void OnDisable()
    {
        leftStepAction.Disable();
        rightStepAction.Disable();
        stopAction.Disable();
        // Disabling input should not submit a scored command.
        soldier.PlayCommand(MarchingCommand.Stop);
    }

    private void OnDestroy()
    {
        leftStepAction.Dispose();
        rightStepAction.Dispose();
        stopAction.Dispose();
    }

    private void Update()
    {
        // Read presses rather than held keys, so holding a key does not repeat steps.
        // Stop takes priority if several commands arrive in the same frame.
        if (stopAction.WasPressedThisFrame())
            StopMarching();
        else if (leftStepAction.WasPressedThisFrame())
            StepLeft();
        else if (rightStepAction.WasPressedThisFrame())
            StepRight();
    }

    // Directions refer to the screen, since the soldier faces the player.
    // These commands can also be connected to touch buttons later.
    public void StepLeft()
    {
        Submit(MarchingCommand.Left);
    }

    public void StepRight()
    {
        Submit(MarchingCommand.Right);
    }

    public void StopMarching()
    {
        Submit(MarchingCommand.Stop);
    }

    private void Submit(MarchingCommand command)
    {
        if (!isActiveAndEnabled) return;
        soldier.PlayCommand(command);
        CommandPressed?.Invoke(command);
    }
}
