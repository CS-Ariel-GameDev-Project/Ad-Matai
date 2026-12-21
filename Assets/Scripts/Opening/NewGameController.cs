using System;
using UnityEngine;

// Starts a fresh playthrough through the same video and arrival flow as the Play button.
public class NewGameController : MonoBehaviour
{
    [SerializeField] private OpeningController opening;
    [SerializeField] private OpeningLoginController login;
    private bool resetting;

    public async void StartNewGame()
    {
        if (resetting || opening.HasStarted) return;
        resetting = true;
        opening.SetMenuInteractable(false);
        if (login != null) login.ShowMenuStatus("מאפס את השמירה...");

        try { await CloudProgress.ResetAsync(); }
        catch (Exception error)
        {
            if (this == null) return;
            Debug.LogWarning($"Could not reset cloud progress: {error.Message}");
            if (login != null) login.ShowMenuStatus("האיפוס נכשל. אפשר לנסות שוב");
            opening.SetMenuInteractable(true);
            resetting = false;
            return;
        }

        if (this == null) return;
        if (login != null) login.ShowMenuStatus("");
        PlayerProgressStore.ResetProgress();
        // Explicit defaults also override any Inspector values used during development.
        PlayerProgressStore.SaveProgress(SoldierRank.Turai, 0);
        GameProgress.ResetAllTutorials();
        WeeklyGameSequence.ResetForNewGame();
        MinigameSession.ResetForNewGame();
        ArrivalController.ResetForNewGame();
        resetting = false;
        opening.BeginIntro();
    }
}
