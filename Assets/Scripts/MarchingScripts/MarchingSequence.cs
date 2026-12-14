using System;
using UnityEngine;

[Serializable]
public class MarchingCue
{
    public MarchingCommand command;
    [Min(0)] public float beat;
}

// Owns the exercise's clock and command schedule. All rhythm components use this clock.
[DefaultExecutionOrder(-100)]
public class MarchingSequence : MonoBehaviour
{
    [SerializeField, Min(30)] private float beatsPerMinute = 80f;
    [SerializeField, Min(1)] private float leadInSeconds = 3f;
    [SerializeField, Min(1)] private float roundSeconds = 30f;
    [SerializeField] private MarchingSequenceGenerator generator;
    [SerializeField] private MarchingCue[] cues = new MarchingCue[0];
    [SerializeField] private bool repeatExercise = true;
    [SerializeField] private bool playOnStart = true;
    [SerializeField, Min(0)] private float repeatDelay = 3f;

    private double startedAt;
    private double restartAt;
    private int nextCue;

    public MarchingCue[] Cues => cues;
    public double ElapsedTime => Time.timeAsDouble - startedAt;
    public float TimeRemaining => Mathf.Clamp(roundSeconds - (float)(ElapsedTime - leadInSeconds), 0, roundSeconds);
    public double EndTime => leadInSeconds + roundSeconds;
    public bool IsRunning { get; private set; }
    public event Action Restarted;
    public event Action<int, MarchingCommand> CommandDue;
    public event Action Completed;

    private void Start()
    {
        if (playOnStart) RestartExercise();
    }

    // Guided lessons use the same arrows, clock and judge as normal rounds.
    public void PlayLesson(MarchingCommand[] commands, float tempo)
    {
        beatsPerMinute = Mathf.Max(30, tempo);
        cues = new MarchingCue[commands.Length];
        float beat = 0;
        for (int i = 0; i < commands.Length; i++)
        {
            cues[i] = new MarchingCue { command = commands[i], beat = beat };
            beat += commands[i] == MarchingCommand.Stop ? 2 : 1;
        }
        roundSeconds = commands.Length == 0 ? 1 : cues[cues.Length - 1].beat * 60f / beatsPerMinute + 0.7f;
        BeginSchedule();
    }

    // Difficulty configures the clock before Start generates the command schedule.
    public void ConfigureRound(float tempo, float duration)
    {
        beatsPerMinute = Mathf.Max(30, tempo);
        roundSeconds = Mathf.Max(1, duration);
    }

    public void RestartExercise()
    {
        // Generate before notifying the views and judge, so all receive the same new round.
        if (generator != null)
            cues = generator.Generate(beatsPerMinute, roundSeconds);
        BeginSchedule();
    }

    private void BeginSchedule()
    {
        startedAt = Time.timeAsDouble;
        nextCue = 0;
        IsRunning = cues.Length > 0;
        Restarted?.Invoke();
    }

    public double GetCueTime(int index) => leadInSeconds + cues[index].beat * 60d / beatsPerMinute;

    private void Update()
    {
        if (!IsRunning)
        {
            if (repeatExercise && cues.Length > 0 && Time.timeAsDouble >= restartAt)
                RestartExercise();
            return;
        }

        // Catch up after a slow frame without changing the timing of later commands.
        while (nextCue < cues.Length && ElapsedTime >= GetCueTime(nextCue))
        {
            int index = nextCue++;
            CommandDue?.Invoke(index, cues[index].command);
        }

        // The lead-in is separate: every playable round lasts the full configured duration.
        if (ElapsedTime >= EndTime)
        {
            IsRunning = false;
            restartAt = Time.timeAsDouble + repeatDelay;
            Completed?.Invoke();
        }
    }
}
