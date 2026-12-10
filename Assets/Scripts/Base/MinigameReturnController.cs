using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Completes a station's tutorial and returns to the remembered position in the base.
public class MinigameReturnController : MonoBehaviour
{
    [SerializeField] private MinigameId game;
    [SerializeField] private string baseSceneName = "MainScene";
    [SerializeField, Min(0f)] private float tutorialMessageDuration = 2.5f;

    private bool isReturning;

    // Connected to the tutorial's existing completion event.
    public void FinishTutorial()
    {
        if (isReturning)
            return;

        isReturning = true;
        GameProgress.CompleteTutorial(game);
        StartCoroutine(ReturnAfterMessage());
    }

    private IEnumerator ReturnAfterMessage()
    {
        // Give the player time to read the final message before leaving.
        yield return new WaitForSeconds(tutorialMessageDuration);
        LoadBase();
    }

    // Used by the return button on the normal round's result screen.
    public void ReturnToBase()
    {
        if (isReturning)
            return;

        isReturning = true;
        LoadBase();
    }

    private void LoadBase()
    {
        MinigameSession.RequestReturn(game);
        SceneManager.LoadSceneAsync(baseSceneName);
    }
}
