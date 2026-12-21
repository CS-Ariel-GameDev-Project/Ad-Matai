using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Ends a completed service record after the discharge video has finished.
// Playback belongs to BaseCutscenePlayer; this component resets progress and opens the title.
public class DischargeSequence : MonoBehaviour
{
    [SerializeField] private BaseCutscenePlayer endingVideo;
    [SerializeField] private PlayerMovement player;
    [SerializeField] private string titleSceneName = "Opening";

    private bool isFinishing;

    public void Begin()
    {
        if (isFinishing || PlayerProgressStore.Rank != SoldierRank.SamalRishon ||
            !PlayerProgressStore.HasPendingPromotion) return;
        isFinishing = true;
        endingVideo.Play(FinishService, PlaybackFailed, keepLastFrame: true);
    }

    private void PlaybackFailed()
    {
        // The player can interact with personnel again without losing the saved record.
        isFinishing = false;
    }

    private async void FinishService()
    {
        player.enabled = false;
        try { await CloudProgress.ResetAsync(); }
        catch (Exception error)
        {
            if (this == null) return;
            Debug.LogWarning($"Discharge ended before cloud progress could reset: {error.Message}");
            StartCoroutine(LoadTitle());
            return;
        }
        if (this == null) return;
        PlayerProgressStore.ResetProgress();
        // Explicit defaults also override any development values in the base Inspector.
        PlayerProgressStore.SaveProgress(SoldierRank.Turai, 0);
        GameProgress.ResetAllTutorials();
        WeeklyGameSequence.ResetForNewGame();
        MinigameSession.ResetForNewGame();
        ArrivalController.ResetForNewGame();
        StartCoroutine(LoadTitle());
    }

    private IEnumerator LoadTitle()
    {
        // Loading the title does not press Play or start the arrival video.
        yield return SceneManager.LoadSceneAsync(titleSceneName);
    }
}
