using TMPro;
using UnityEngine;

// Shows earned points against the selected difficulty's goal.
public class MarchingScoreView : MonoBehaviour
{
    [SerializeField] private MarchingTimingJudge judge;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private Color goalReachedColor = new Color(0.15f, 0.5f, 0.18f);
    private Color normalColor;

    private void Awake() => normalColor = scoreText.color;

    private void OnEnable()
    {
        judge.ScoreChanged += Refresh;
        Refresh(judge.Score);
    }

    private void OnDisable() => judge.ScoreChanged -= Refresh;

    private void Refresh(int score)
    {
        scoreText.isRightToLeftText = false;
        scoreText.text = score + " / " + judge.RequiredScore;
        scoreText.color = judge.HasPassed ? goalReachedColor : normalColor;
    }
}
