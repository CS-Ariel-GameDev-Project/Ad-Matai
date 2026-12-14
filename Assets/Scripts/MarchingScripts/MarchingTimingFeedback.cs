using TMPro;
using UnityEngine;

// Translates timing results into the existing floating-text effect used by the other minigames.
public class MarchingTimingFeedback : MonoBehaviour
{
    [SerializeField] private MarchingSequence sequence;
    [SerializeField] private MarchingDifficultySettings difficulty;
    [SerializeField] private MarchingTimingJudge judge;
    [SerializeField] private FloatingTextFeedback feedback;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private TMP_Text accuracyText;
    [SerializeField] private Color excellentColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color veryGoodColor = new Color(0.4f, 1f, 0.4f);
    [SerializeField] private Color goodColor = new Color(0.55f, 0.85f, 1f);
    [SerializeField] private Color missColor = new Color(1f, 0.2f, 0.15f);

    private void OnEnable()
    {
        judge.Judged += ShowRating;
        sequence.Restarted += HideAccuracy;
        sequence.Completed += ShowAccuracy;
    }

    private void OnDisable()
    {
        judge.Judged -= ShowRating;
        sequence.Restarted -= HideAccuracy;
        sequence.Completed -= ShowAccuracy;
    }

    private void ShowRating(int index, MarchingRating rating)
    {
        feedbackText.isRightToLeftText = rating != MarchingRating.Miss;
        string message = rating == MarchingRating.Excellent ? "מצוין!"
            : rating == MarchingRating.VeryGood ? "טוב מאוד!" : rating == MarchingRating.Good ? "טוב!" : "X";
        Color color = rating == MarchingRating.Excellent ? excellentColor
            : rating == MarchingRating.VeryGood ? veryGoodColor : rating == MarchingRating.Good ? goodColor : missColor;
        feedback.Show(message, color);
    }

    private void HideAccuracy() => accuracyText.gameObject.SetActive(false);

    private void ShowAccuracy()
    {
        if (difficulty != null && difficulty.IsTutorial) return;
        // Keep the numeric percentage left-to-right; its Hebrew title is a separate line.
        accuracyText.isRightToLeftText = false;
        accuracyText.text = Mathf.RoundToInt(judge.AccuracyPercent) + "%";
        accuracyText.gameObject.SetActive(true);
    }
}
