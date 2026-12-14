using UnityEngine;

// Starts a fresh playthrough through the same video and arrival flow as the Play button.
public class NewGameController : MonoBehaviour
{
    [SerializeField] private OpeningController opening;

    public void StartNewGame()
    {
        // A second click during video preparation must not reset progress again.
        if (opening.HasStarted) return;
        PlayerProgressStore.ResetProgress();
        // Explicit defaults also override any Inspector values used during development.
        PlayerProgressStore.SaveProgress(SoldierRank.Turai, 0);
        GameProgress.ResetAllTutorials();
        WeeklyGameSequence.ResetForNewGame();
        MinigameSession.ResetForNewGame();
        ArrivalController.ResetForNewGame();
        opening.BeginIntro();
    }
}
