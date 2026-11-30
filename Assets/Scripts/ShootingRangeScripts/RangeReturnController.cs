using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Returns from the shooting range to the base.
public class RangeReturnController : MonoBehaviour
{
    [SerializeField] private string baseSceneName = "MainScene";
    [SerializeField, Min(0f)] private float tutorialMessageDuration = 2.5f;

    private bool isReturning;

    // Connected to the tutorial's existing completion event.
    public void FinishTutorial()
    {
        if (isReturning)
            return;

        isReturning = true;
        GameProgress.CompleteRangeTutorial();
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
        RangeSession.ReturningToBase = true;
        SceneManager.LoadSceneAsync(baseSceneName);
    }
}
