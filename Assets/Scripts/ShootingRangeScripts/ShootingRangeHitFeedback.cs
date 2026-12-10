using System.Globalization;
using UnityEngine;

// Converts actual score and time changes into short messages beside the HUD counters.
public class ShootingRangeHitFeedback : MonoBehaviour
{
    [SerializeField] private ShootingRangeScore score;
    [SerializeField] private ShootingRangeTimer timer;
    [SerializeField] private FloatingTextFeedback scoreFeedback;
    [SerializeField] private FloatingTextFeedback timeFeedback;
    [SerializeField] private Color successColor = new Color(0.3f, 0.85f, 0.25f);
    [SerializeField] private Color penaltyColor = new Color(1f, 0.25f, 0.2f);

    private void OnEnable()
    {
        score.PointsChanged += ShowPoints;
        timer.TimeDeducted += ShowTimePenalty;
    }

    private void OnDisable()
    {
        score.PointsChanged -= ShowPoints;
        timer.TimeDeducted -= ShowTimePenalty;
    }

    private void ShowPoints(int points)
    {
        scoreFeedback.Show(points > 0 ? "+" + points : points.ToString(), points > 0 ? successColor : penaltyColor);
    }

    private void ShowTimePenalty(float seconds)
    {
        timeFeedback.Show("-" + seconds.ToString("0.#", CultureInfo.InvariantCulture), penaltyColor);
    }
}
