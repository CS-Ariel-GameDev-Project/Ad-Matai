using System.Collections.Generic;
using UnityEngine;

// Creates a new command schedule for each round. The sequence owns the clock and playback.
public class MarchingSequenceGenerator : MonoBehaviour
{
    [Header("Command Rules")]
    [SerializeField, Range(0, 0.4f)] private float stopChance = 0.18f;
    [SerializeField, Min(1)] private int minimumStepsBetweenStops = 2;
    [SerializeField, Min(0)] private int extraBeatsAfterStop = 1;

    [Header("Spacing")]
    // The step clips last half a second. This also separates the default timing windows.
    [SerializeField, Min(0.5f)] private float minimumCommandSpacing = 0.55f;

    public MarchingCue[] Generate(float beatsPerMinute, float roundSeconds)
    {
        float secondsPerBeat = 60f / Mathf.Max(30, beatsPerMinute);
        float interval = Mathf.Max(secondsPerBeat, Mathf.Max(0.5f, minimumCommandSpacing));
        var result = new List<MarchingCue>();
        var previous = MarchingCommand.Stop;
        int stepsSinceStop = 0;
        float nextTime = 0;

        // Leave room for the final arrow's late-input window before the timer reaches zero.
        while (nextTime <= roundSeconds - 0.35f)
        {
            MarchingCommand command;
            if (result.Count == 0)
                command = MarchingCommand.Left;
            else if (previous != MarchingCommand.Stop && stepsSinceStop >= Mathf.Max(1, minimumStepsBetweenStops)
                && Random.value < stopChance)
                command = MarchingCommand.Stop;
            else if (previous == MarchingCommand.Stop)
                command = Random.value < 0.5f ? MarchingCommand.Left : MarchingCommand.Right;
            else
                command = previous == MarchingCommand.Left ? MarchingCommand.Right : MarchingCommand.Left;

            result.Add(new MarchingCue { command = command, beat = nextTime / secondsPerBeat });
            stepsSinceStop = command == MarchingCommand.Stop ? 0 : stepsSinceStop + 1;
            previous = command;
            // A stop includes an extra empty beat, making the halt visible and readable.
            nextTime += interval + (command == MarchingCommand.Stop ? Mathf.Max(0, extraBeatsAfterStop) * secondsPerBeat : 0);
        }
        return result.ToArray();
    }
}
