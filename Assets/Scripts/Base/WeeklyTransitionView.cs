using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class WeeklyTransitionStation
{
    public MinigameId game;
    public string displayName;
    public string reminder;
    public Sprite artwork;
}

// Displays the next assignment and the current week's progress.
// Scene loading and countdown timing stay with WeeklyGameSequence.
public class WeeklyTransitionView : MonoBehaviour
{
    [SerializeField] private GameObject transitionPanel;
    [SerializeField] private TMP_Text assignmentNumber;
    [SerializeField] private TMP_Text stationName;
    [SerializeField] private TMP_Text stationReminder;
    [SerializeField] private UnityEngine.UI.Image stationArtwork;
    [SerializeField] private TMP_Text failureCount;
    [SerializeField] private TMP_Text failureMessage;
    [SerializeField] private TMP_Text countdownLabel;
    [SerializeField] private TMP_Text countdownNumber;
    [SerializeField] private UnityEngine.UI.Image countdownFill;
    [SerializeField] private UnityEngine.UI.Image[] progressMarkers;
    [SerializeField] private WeeklyTransitionStation[] stations;
    [SerializeField] private Color completedColor = new Color32(133, 172, 105, 255);
    [SerializeField] private Color currentColor = new Color32(250, 207, 91, 255);
    [SerializeField] private Color upcomingColor = new Color32(65, 72, 49, 255);

    public bool IsVisible => transitionPanel.activeSelf;

    private void Awake() => Hide();

    public void Show(WeeklyRun run)
    {
        assignmentNumber.text = (run.CompletedGames + 1) + " / " + run.GameCount;
        foreach (var station in stations)
        {
            if (station.game != run.CurrentAssignment.Game) continue;
            stationName.text = station.displayName;
            stationReminder.text = station.reminder;
            stationArtwork.sprite = station.artwork;
            break;
        }

        failureCount.text = run.Failures + " / 2";
        failureCount.color = run.Failures == 0 ? completedColor : new Color32(255, 139, 113, 255);
        failureMessage.text = run.Failures == 0
            ? "אפשר לפספס משחק אחד ועדיין לצאת הביתה"
            : "עוד פסילה אחת — ונשארים בבסיס";
        for (int i = 0; i < progressMarkers.Length; i++)
            progressMarkers[i].color = i < run.CompletedGames ? completedColor
                : i == run.CompletedGames ? currentColor : upcomingColor;

        transitionPanel.SetActive(true);
    }

    // Uses whole seconds for the number and a continuous fill for the countdown bar.
    public void SetCountdown(float remaining, float duration)
    {
        countdownLabel.text = "מתחילים בעוד";
        countdownNumber.text = Mathf.CeilToInt(Mathf.Max(0f, remaining)).ToString();
        countdownFill.fillAmount = duration > 0f ? Mathf.Clamp01(remaining / duration) : 0f;
    }

    public void ShowLoading()
    {
        countdownLabel.text = "מתכוננים למשחק";
        countdownNumber.text = "...";
        countdownFill.fillAmount = 0f;
    }

    public void Hide() => transitionPanel.SetActive(false);
}
