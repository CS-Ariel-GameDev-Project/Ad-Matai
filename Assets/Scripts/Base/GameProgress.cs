using UnityEngine;

// Saves tutorial completion independently for each minigame.
public static class GameProgress
{
    public static bool HasCompletedAnyTutorial
    {
        get
        {
            foreach (MinigameId game in System.Enum.GetValues(typeof(MinigameId)))
                if (HasCompletedTutorial(game)) return true;
            return false;
        }
    }

    public static bool HasCompletedAllTutorials
    {
        get
        {
            foreach (MinigameId game in System.Enum.GetValues(typeof(MinigameId)))
                if (!HasCompletedTutorial(game)) return false;
            return true;
        }
    }

    internal static string TutorialKey(MinigameId game)
    {
        switch (game)
        {
            case MinigameId.Kitchen: return "KitchenTutorialCompleted";
            // Keep the original guard tutorial key so existing progress is preserved.
            case MinigameId.GuardDuty: return "GuardDuty_HasCompletedTutorial";
            case MinigameId.Marching: return "MarchingTutorialCompleted";
            default: return "RangeTutorialCompleted";
        }
    }

    // New players must complete the tutorial first.
    // A missing saved value defaults to 0 (not completed).
    public static bool HasCompletedTutorial(MinigameId game)
    {
        return PlayerPrefs.GetInt(TutorialKey(game), 0) == 1;
    }

    // Call only after the player successfully completes the tutorial.
    public static void CompleteTutorial(MinigameId game)
    {
        PlayerPrefs.SetInt(TutorialKey(game), 1);
        PlayerPrefs.Save();
        CloudProgress.SaveCheckpoint();
    }

    // Allows testing the first-time experience again during development.
    public static void ResetTutorial(MinigameId game)
    {
        PlayerPrefs.DeleteKey(TutorialKey(game));
        PlayerPrefs.Save();
    }

    public static void ResetAllTutorials()
    {
        foreach (MinigameId game in System.Enum.GetValues(typeof(MinigameId)))
            PlayerPrefs.DeleteKey(TutorialKey(game));
        PlayerPrefs.Save();
    }
}
