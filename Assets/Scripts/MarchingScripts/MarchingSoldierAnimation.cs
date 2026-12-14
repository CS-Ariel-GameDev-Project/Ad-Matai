using UnityEngine;

// Plays one step or an immediate stop. Each step clip closes the feet on its own.
[RequireComponent(typeof(Animator))]
public class MarchingSoldierAnimation : MonoBehaviour
{
    private Animator animator;

    private void Awake() => animator = GetComponent<Animator>();

    public void PlayCommand(MarchingCommand command)
    {
        animator.ResetTrigger("LeftStep");
        animator.ResetTrigger("RightStep");
        animator.ResetTrigger("Stop");
        string trigger = command == MarchingCommand.Left ? "LeftStep"
            : command == MarchingCommand.Right ? "RightStep" : "Stop";
        animator.SetTrigger(trigger);
    }
}
