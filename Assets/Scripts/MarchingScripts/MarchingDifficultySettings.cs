using System;
using UnityEngine;

public enum MarchingDifficulty { Easy, Medium, Hard, Tutorial }

[Serializable]
public class MarchingDifficultyValues
{
    [Min(30)] public float beatsPerMinute = 80;
    [Min(1)] public int requiredScore = 2000;
    [Min(0.01f)] public float excellentWindow = 0.1f;
    [Min(0.01f)] public float veryGoodWindow = 0.18f;
    [Min(0.01f)] public float goodWindow = 0.25f;
}

// Applies one editable profile before the sequence generates the first round.
// Stop probability and stop spacing remain shared settings on the generator.
[DefaultExecutionOrder(-200)]
public class MarchingDifficultySettings : MonoBehaviour
{
    [SerializeField] private MarchingSequence sequence;
    [SerializeField] private MarchingTimingJudge judge;
    [SerializeField] private MarchingDifficulty difficulty = MarchingDifficulty.Easy;
    public bool IsTutorial => difficulty == MarchingDifficulty.Tutorial;

    [Header("Difficulty Settings")]
    [SerializeField] private MarchingDifficultyValues easy = new MarchingDifficultyValues();
    [SerializeField]
    private MarchingDifficultyValues medium = new MarchingDifficultyValues
    {
        beatsPerMinute = 100,
        requiredScore = 3000,
        excellentWindow = 0.09f,
        veryGoodWindow = 0.16f,
        goodWindow = 0.23f
    };
    [SerializeField]
    private MarchingDifficultyValues hard = new MarchingDifficultyValues
    {
        beatsPerMinute = 120,
        requiredScore = 4000,
        excellentWindow = 0.08f,
        veryGoodWindow = 0.14f,
        goodWindow = 0.2f
    };

    private void Awake()
    {
        if (MinigameSession.HasSelection && MinigameSession.SelectedGame == MinigameId.Marching)
        {
            switch (MinigameSession.Mode)
            {
                case MinigameMode.Tutorial: difficulty = MarchingDifficulty.Tutorial; break;
                case MinigameMode.Medium: difficulty = MarchingDifficulty.Medium; break;
                case MinigameMode.Hard: difficulty = MarchingDifficulty.Hard; break;
                default: difficulty = MarchingDifficulty.Easy; break;
            }
        }
        // Direct scene entry must not bypass first-time training either.
        if (!GameProgress.HasCompletedTutorial(MinigameId.Marching))
            difficulty = MarchingDifficulty.Tutorial;
        if (IsTutorial)
        {
            judge.ConfigureTiming(0.12f, 0.22f, 0.3f);
            return;
        }
        MarchingDifficultyValues settings;
        switch (difficulty)
        {
            case MarchingDifficulty.Medium: settings = medium; break;
            case MarchingDifficulty.Hard: settings = hard; break;
            default: settings = easy; break;
        }
        sequence.ConfigureRound(settings.beatsPerMinute, 30);
        judge.ConfigureGoal(settings.requiredScore);
        judge.ConfigureTiming(settings.excellentWindow, settings.veryGoodWindow, settings.goodWindow);
    }
}
