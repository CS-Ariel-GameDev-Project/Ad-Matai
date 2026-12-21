using UnityEngine;

// Persistent player progress, shared by the base and all weekly assignments.
// A promotion is collected explicitly at the office; earning XP never grants it automatically.
public static class PlayerProgressStore
{
    public const string RankKey = "PlayerRank";
    public const string ExperienceKey = "PlayerExperience";
    public const string CompletedWeeksKey = "CompletedWeeks";
    public const string ReleasedKey = "PlayerReleased";
    public const string IntroductionSeenKey = "BaseIntroductionSeen";

    public static SoldierRank Rank => (SoldierRank)Mathf.Clamp(PlayerPrefs.GetInt(RankKey), 0, 3);
    public static int Experience => Mathf.Max(0, PlayerPrefs.GetInt(ExperienceKey));
    public static int CompletedWeeks => Mathf.Max(0, PlayerPrefs.GetInt(CompletedWeeksKey));
    public static bool IsReleased => PlayerPrefs.GetInt(ReleasedKey) == 1;
    public static bool HasSavedProgress => PlayerPrefs.HasKey(RankKey) || PlayerPrefs.HasKey(ExperienceKey);
    public static bool HasPendingPromotion => !IsReleased && Experience >= RankProgression.RequiredExperience(Rank);
    public static bool HasSeenIntroduction => PlayerPrefs.GetInt(IntroductionSeenKey) == 1;
    // Existing saves with training or weekly progress have already passed the first arrival.
    public static bool NeedsIntroduction => !HasSeenIntroduction && Rank == SoldierRank.Turai &&
        !GameProgress.HasCompletedAnyTutorial && Experience == 0 && CompletedWeeks == 0;

    public static void MarkIntroductionSeen()
    {
        PlayerPrefs.SetInt(IntroductionSeenKey, 1);
        PlayerPrefs.Save();
        CloudProgress.SaveCheckpoint();
    }

    // Delete only this game's progress keys, keeping unrelated preferences untouched.
    public static void ResetProgress()
    {
        foreach (string key in new[] { RankKey, ExperienceKey, CompletedWeeksKey, ReleasedKey, IntroductionSeenKey })
            PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
    }

    public static void SaveProgress(SoldierRank rank, int experience)
    {
        PlayerPrefs.SetInt(RankKey, (int)rank);
        PlayerPrefs.SetInt(ExperienceKey, Mathf.Max(0, experience));
        PlayerPrefs.Save();
    }

    public static void AddExperience(int amount)
    {
        if (amount > 0) SaveProgress(Rank, Experience + amount);
    }

    public static void CompleteWeek()
    {
        PlayerPrefs.SetInt(CompletedWeeksKey, CompletedWeeks + 1);
        PlayerPrefs.Save();
        CloudProgress.SaveCheckpoint();
    }

    // Returns false when there is no award to collect. Overflow carries into the new rank.
    public static bool CollectPromotion()
    {
        if (!HasPendingPromotion || Rank == SoldierRank.SamalRishon) return false;
        SaveProgress((SoldierRank)((int)Rank + 1), Experience - RankProgression.RequiredExperience(Rank));
        CloudProgress.SaveCheckpoint();
        return true;
    }

    public static bool CollectDischarge()
    {
        if (!HasPendingPromotion || Rank != SoldierRank.SamalRishon) return false;
        PlayerPrefs.SetInt(ReleasedKey, 1);
        PlayerPrefs.Save();
        return true;
    }
}
