using System;
using UnityEngine;

// Matches presses to unresolved commands and scores their timing, independently of visuals.
public class MarchingTimingJudge : MonoBehaviour
{
    [SerializeField] private MarchingSequence sequence;
    [SerializeField] private MarchingPlayerInput playerInput;
    [SerializeField, Min(1)] private int requiredScore = 2000;

    [Header("Timing Windows (Seconds)")]
    [SerializeField, Min(0.01f)] private float excellentWindow = 0.08f;
    [SerializeField, Min(0.01f)] private float veryGoodWindow = 0.15f;
    [SerializeField, Min(0.01f)] private float goodWindow = 0.23f;

    private bool[] resolved = new bool[0];
    private int points;
    private int extraPresses;

    public int Score => points;
    public int RequiredScore => requiredScore;
    public bool HasPassed => points >= requiredScore;
    public event Action<int> ScoreChanged;

    public float AccuracyPercent => sequence.Cues.Length == 0 ? 0
        : 100f * points / ((sequence.Cues.Length + extraPresses) * 100);
    public event Action<int, MarchingRating> Judged;

    private void OnEnable()
    {
        sequence.Restarted += ResetExercise;
        sequence.Completed += FinishPendingCommands;
        playerInput.CommandPressed += OnCommandPressed;
        ResetExercise();
    }

    private void OnDisable()
    {
        sequence.Restarted -= ResetExercise;
        sequence.Completed -= FinishPendingCommands;
        playerInput.CommandPressed -= OnCommandPressed;
    }

    private void ResetExercise()
    {
        resolved = new bool[sequence.Cues.Length];
        points = extraPresses = 0;
        ScoreChanged?.Invoke(points);
    }

    public void ConfigureGoal(int goal) => requiredScore = Mathf.Max(1, goal);

    public void ConfigureTiming(float excellent, float veryGood, float good)
    {
        excellentWindow = Mathf.Max(0.01f, excellent);
        veryGoodWindow = Mathf.Max(excellentWindow, veryGood);
        goodWindow = Mathf.Max(veryGoodWindow, good);
    }

    private void FinishPendingCommands()
    {
        // A slow final frame must still count every remaining command before showing accuracy.
        for (int i = 0; i < resolved.Length; i++)
            if (!resolved[i]) Resolve(i, MarchingRating.Miss);
    }

    public bool IsResolved(int index) => index < resolved.Length && resolved[index];

    // Early and late presses use the same thresholds.
    public MarchingRating RateTiming(double offset)
    {
        double distance = Math.Abs(offset);
        if (distance <= excellentWindow) return MarchingRating.Excellent;
        if (distance <= veryGoodWindow) return MarchingRating.VeryGood;
        if (distance <= goodWindow) return MarchingRating.Good;
        return MarchingRating.Miss;
    }

    private void Update()
    {
        if (!sequence.IsRunning) return;
        for (int i = 0; i < resolved.Length; i++)
            if (!resolved[i] && sequence.ElapsedTime > sequence.GetCueTime(i) + goodWindow)
                Resolve(i, MarchingRating.Miss);
    }

    private void OnCommandPressed(MarchingCommand command)
    {
        if (!sequence.IsRunning) return;
        int nearest = -1;
        double closest = goodWindow;
        double now = sequence.ElapsedTime;
        for (int i = 0; i < resolved.Length; i++)
        {
            if (resolved[i]) continue;
            double distance = Math.Abs(now - sequence.GetCueTime(i));
            if (distance <= closest)
            {
                closest = distance;
                nearest = i;
            }
        }

        if (nearest < 0)
        {
            // Extra presses cannot earn points or consume a command that is still far away.
            extraPresses++;
            Judged?.Invoke(-1, MarchingRating.Miss);
            return;
        }

        var rating = sequence.Cues[nearest].command == command
            ? RateTiming(now - sequence.GetCueTime(nearest)) : MarchingRating.Miss;
        Resolve(nearest, rating);
    }

    private void Resolve(int index, MarchingRating rating)
    {
        resolved[index] = true;
        points += rating == MarchingRating.Excellent ? 100 : rating == MarchingRating.VeryGood ? 70
            : rating == MarchingRating.Good ? 30 : 0;
        ScoreChanged?.Invoke(points);
        Judged?.Invoke(index, rating);
    }

    private void OnValidate()
    {
        veryGoodWindow = Mathf.Max(excellentWindow, veryGoodWindow);
        goodWindow = Mathf.Max(veryGoodWindow, goodWindow);
    }
}
