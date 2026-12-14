using UnityEngine;
using System;

public enum SoldierRank { Turai, RavTurai, Samal, SamalRishon }

// Holds the player's current rank and XP towards the next milestone.
// Earning rewards, saving progress and collecting a promotion are separate responsibilities.
public class PlayerExperience : MonoBehaviour
{
    [SerializeField] private SoldierRank rank = SoldierRank.Turai;
    [SerializeField, Min(0)] private int experience = 0;

    public SoldierRank Rank => rank;
    public int Experience => experience;
    public event Action Changed;

    // Each requirement is for this rank only, rather than a cumulative total.
    public int RequiredExperience => RankProgression.RequiredExperience(rank);

    // The bar stops at full while the numeric value keeps any excess XP.
    public float Progress => Mathf.Clamp01((float)experience / RequiredExperience);

    // Adds XP without changing the rank automatically.
    public void AddExperience(int amount)
    {
        if (amount <= 0) return;
        experience += amount;
        Changed?.Invoke();
    }

    // Updates both values together, for example when loading an existing save later.
    public void SetProgress(SoldierRank currentRank, int currentExperience)
    {
        rank = currentRank;
        experience = Mathf.Max(0, currentExperience);
        Changed?.Invoke();
    }
}
