using UnityEngine;

// Saves tutorial completion independently for each minigame.
public static class GameProgress
{
    private static string TutorialKey(MinigameId game)
    {
        return game == MinigameId.Kitchen ? "KitchenTutorialCompleted" : "RangeTutorialCompleted";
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
    }

    // Allows testing the first-time experience again during development.
    public static void ResetTutorial(MinigameId game)
    {
        PlayerPrefs.DeleteKey(TutorialKey(game));
        PlayerPrefs.Save();
    }
}
