using System;
using UnityEngine;

public enum KitchenDifficulty
{
    Easy,
    Medium,
    Hard,
    Tutorial
}

// Independent Inspector values for one kitchen difficulty.
[Serializable]
public class KitchenDifficultyValues
{
    [Range(1, 3)] public int minItems = 1;
    [Range(1, 3)] public int maxItems = 2;
    [Min(1)] public float roundDuration = 30f;
    [Min(1)] public int requiredCustomers = 5;
}

// Applies the chosen profile before scene entry starts the first customer.
// All six foods remain available; only the order size, time and goal change.
public class KitchenDifficultySettings : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private KitchenOrderGenerator orderGenerator;
    [SerializeField] private KitchenRoundTimer roundTimer;
    [SerializeField] private KitchenRound round;

    [Header("Selected Difficulty")]
    [SerializeField] private KitchenDifficulty difficulty = KitchenDifficulty.Easy;

    public bool IsTutorial => difficulty == KitchenDifficulty.Tutorial;

    [Header("Difficulty Settings")]
    [SerializeField] private KitchenDifficultyValues easy = new KitchenDifficultyValues();
    [SerializeField]
    private KitchenDifficultyValues medium = new KitchenDifficultyValues
    {
        minItems = 1,
        maxItems = 3,
        requiredCustomers = 6
    };
    [SerializeField]
    private KitchenDifficultyValues hard = new KitchenDifficultyValues
    {
        minItems = 2,
        maxItems = 3,
        requiredCustomers = 8
    };
    [SerializeField, Tooltip("Relative weights for orders with one, two and three items in Medium.")]
    private Vector3 mediumItemCountWeights = new Vector3(10, 60, 30);

    private void Awake()
    {
        // Station selection overrides the Inspector mode only when arriving from the base.
        if (MinigameSession.HasSelection && MinigameSession.SelectedGame == MinigameId.Kitchen)
        {
            switch (MinigameSession.Mode)
            {
                case MinigameMode.Tutorial: difficulty = KitchenDifficulty.Tutorial; break;
                case MinigameMode.Medium: difficulty = KitchenDifficulty.Medium; break;
                case MinigameMode.Hard: difficulty = KitchenDifficulty.Hard; break;
                default: difficulty = KitchenDifficulty.Easy; break;
            }
        }

        // The guided lesson supplies fixed orders and never starts the round clock.
        if (IsTutorial)
        {
            round.ConfigureRound(1, false);
            return;
        }

        KitchenDifficultyValues settings;
        switch (difficulty)
        {
            case KitchenDifficulty.Medium:
                settings = medium;
                break;
            case KitchenDifficulty.Hard:
                settings = hard;
                break;
            default:
                settings = easy;
                break;
        }

        Vector3 weights = difficulty == KitchenDifficulty.Medium ? mediumItemCountWeights : Vector3.zero;
        orderGenerator.ConfigureOrders(settings.minItems, settings.maxItems, weights);
        roundTimer.ConfigureRound(settings.roundDuration);
        round.ConfigureRound(settings.requiredCustomers, true);
    }
}
