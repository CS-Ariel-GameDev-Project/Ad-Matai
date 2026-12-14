using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Presents normal-round results. Returning to the base uses the shared return controller.
public class MarchingRoundView : MonoBehaviour
{
    [SerializeField] private MarchingSequence sequence;
    [SerializeField] private MarchingTimingJudge judge;
    [SerializeField] private MarchingDifficultySettings difficulty;
    [SerializeField] private MarchingPlayerInput playerInput;
    [SerializeField] private GameObject endPanel;
    [SerializeField] private TMP_Text resultTitle;
    [SerializeField] private TMP_Text finalScoreText;

    private void Awake() => endPanel.SetActive(false);
    private void OnEnable() => sequence.Completed += ShowResult;
    private void OnDisable() => sequence.Completed -= ShowResult;

    private void ShowResult()
    {
        if (difficulty.IsTutorial) return;
        playerInput.enabled = false;
        if (WeeklyGameSequence.TryCompleteRound(MinigameId.Marching, judge.HasPassed)) return;
        resultTitle.text = judge.HasPassed ? "השלב הושלם!" : "לא הגעת ליעד";
        finalScoreText.isRightToLeftText = false;
        finalScoreText.text = judge.Score + " / " + judge.RequiredScore;
        endPanel.SetActive(true);
    }

    public void PlayAgain() => SceneManager.LoadSceneAsync(gameObject.scene.name);
}
