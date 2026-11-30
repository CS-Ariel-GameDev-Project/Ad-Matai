using UnityEngine;

// Stores progress shared by the base and minigame scenes.
public static class GameProgress
{
    private const string RangeTutorialKey = "RangeTutorialCompleted";

    // New players must complete the tutorial first.
    // A missing saved value defaults to 0 (not completed).
    public static bool HasCompletedRangeTutorial =>
        PlayerPrefs.GetInt(RangeTutorialKey, 0) == 1;

    // Call only after the player successfully completes the tutorial.
    public static void CompleteRangeTutorial()
    {
        PlayerPrefs.SetInt(RangeTutorialKey, 1);
        PlayerPrefs.Save();
    }

    // Allows testing the first-time experience again during development.
    public static void ResetRangeTutorial()
    {
        PlayerPrefs.DeleteKey(RangeTutorialKey);
        PlayerPrefs.Save();
    }
}