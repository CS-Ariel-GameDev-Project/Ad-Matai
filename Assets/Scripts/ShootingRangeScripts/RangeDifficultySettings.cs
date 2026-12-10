using System;
using UnityEngine;

// Editable values for one normal shooting range difficulty.
[Serializable]
public class RangeDifficultyValues
{
    [Min(1)] public int minTargets = 2;
    [Min(1)] public int maxTargets = 3;
    [Range(0f, 1f)] public float greenChance = 0.2f;
    [Min(0f)] public float waveDelay = 1.2f;
    [Min(1)] public int requiredScore = 100;
    [Min(0f)] public float greenPenalty = 2f;

    // Optional server overrides affect wave size and green probability.
    public bool allowRemoteConfig;
}

// Applies the selected difficulty to the existing timer and wave spawner.
public class RangeDifficultySettings : MonoBehaviour
{
    [SerializeField] private ShootingRangeTimer timer;
    [SerializeField] private WaveSpawner spawner;

    [Header("Difficulty Settings")]
    [SerializeField] private RangeDifficultyValues easy = new RangeDifficultyValues();
    [SerializeField]
    private RangeDifficultyValues medium = new RangeDifficultyValues
    {
        minTargets = 3,
        maxTargets = 4,
        greenChance = 0.3f,
        waveDelay = 0.8f,
        requiredScore = 160,
        greenPenalty = 3f
    };
    [SerializeField]
    private RangeDifficultyValues hard = new RangeDifficultyValues
    {
        minTargets = 4,
        maxTargets = 5,
        greenChance = 0.4f,
        waveDelay = 0.5f,
        requiredScore = 220,
        greenPenalty = 4f
    };

    private void Awake()
    {
        // The guided demonstration configures its own lessons.
        if (MinigameSession.Mode == MinigameMode.Tutorial)
            return;

        RangeDifficultyValues settings;

        switch (MinigameSession.Mode)
        {
            case MinigameMode.Medium:
                settings = medium;
                break;
            case MinigameMode.Hard:
                settings = hard;
                break;
            default:
                settings = easy;
                break;
        }

        // Awake runs before the existing start screen enables gameplay.
        timer.ConfigureRound(settings.greenPenalty);
        spawner.ConfigureRound(
            settings.minTargets, settings.maxTargets, settings.greenChance,
            settings.waveDelay, settings.requiredScore, settings.allowRemoteConfig);
    }
}
