using TMPro;
using UnityEngine;

// Shows the week's outcome artwork and the XP earned during that attempt.
public class WeeklyRunSummaryView : MonoBehaviour
{
    [SerializeField] private GameObject summaryPanel;
    [SerializeField] private TMP_Text resultTitle;
    [SerializeField] private TMP_Text resultMessage;
    [SerializeField] private TMP_Text experienceText;
    [SerializeField] private UnityEngine.UI.Image resultArtwork;
    [SerializeField] private Sprite homeLeaveArtwork;
    [SerializeField] private Sprite stayOnBaseArtwork;

    private void Awake() => Hide();

    public void Show(WeeklyRun run)
    {
        resultTitle.text = run.HasEarnedLeave ? "יצאת הביתה!" : "השבוע נשארים בבסיס";
        resultMessage.text = run.HasEarnedLeave
            ? "סיימת את המשימות. הגיע הזמן לקצת חופש."
            : "הפעם לא הצלחת. אפשר להתאמן ולנסות שוב.";
        experienceText.text = "+" + run.ExperienceEarned + " XP";
        resultArtwork.sprite = run.HasEarnedLeave ? homeLeaveArtwork : stayOnBaseArtwork;
        summaryPanel.SetActive(true);
    }

    public void Hide() => summaryPanel.SetActive(false);
}
