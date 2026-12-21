using TMPro;
using UnityEngine;
using UnityEngine.Events;

// Offers the weekly assignments after all four tutorials have been completed.
// The actual round sequence connects to onAssignmentsAccepted separately.
public class CommanderWeeklyDialogue : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private PlayerMovement player;
    [SerializeField] private CommanderTrainingChecklist trainingChecklist;
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text[] dialogueLines;
    [SerializeField] private GameObject nextButton;
    [SerializeField] private TMP_Text nextButtonText;
    [SerializeField] private GameObject acceptButton;
    [SerializeField] private GameObject trainButton;

    [Header("Commander Messages")]
    [SerializeField] private string firstLine = "יפה, חייל. עברת את כל ההדרכות.";
    [SerializeField] private string secondLine = "משימות השבוע ייתנו לך ניסיון שיעזור לך לעלות בדרגה.";
    [SerializeField] private string homeQuestion = "רוצה לצאת הביתה?";
    [SerializeField] private string weeklyTasksLine = "קודם מסיימים את המשימות של השבוע.";
    [SerializeField] private string repeatWeeklyTasksLine = "בוא תעשה את המשימות השבועיות.";
    [SerializeField] private string requirementLine = "תסיים לפחות שלוש מהן ואתה יוצא.";
    [SerializeField] private string startQuestion = "מתחילים?";
    [SerializeField] private string acceptedLine = "זאת הגישה. בוא נראה אותך.";

    [Header("Assignment Entry")]
    [SerializeField] private UnityEvent onAssignmentsAccepted = new UnityEvent();

    private int page;
    private bool isOpen;
    private bool accepted;
    private bool showingNotice;

    private void Awake()
    {
        dialoguePanel.SetActive(false);
    }

    // Called when the completed training board is closed.
    public void BeginDialogue()
    {
        if (isOpen || !player.isActiveAndEnabled || !trainingChecklist.AllTrainingCompleted) return;
        player.enabled = false;
        isOpen = true;
        accepted = false;
        showingNotice = false;
        // Repeat visits retain the context before showing the exit requirement and choices.
        page = PlayerProgressStore.CompletedWeeks > 0 ? 1 : 0;
        dialoguePanel.SetActive(true);
        if (PlayerProgressStore.IsReleased)
        {
            ShowNotice("סיימת את השירות, חייל.", "אתה משוחרר. שיהיה בהצלחה באזרחות!");
            return;
        }
        if (PlayerProgressStore.HasPendingPromotion)
        {
            if (PlayerProgressStore.Rank == SoldierRank.SamalRishon)
                ShowNotice("סיימת את כל מה שצריך לקראת השחרור.", "גש למשרד השלישות כדי לסיים את השירות.");
            else
                ShowNotice("וואלה, אתה מספיק ותיק לקבל דרגה.", "בוא למשרד שלי ואעניק לך אותה.");
            return;
        }
        ShowPage();
    }

    public void NextLine()
    {
        if (!isOpen) return;
        if (showingNotice)
        {
            CloseDialogue();
            return;
        }
        if (accepted)
        {
            CloseDialogue();
            onAssignmentsAccepted.Invoke();
            return;
        }
        // The last page waits for a choice, rather than advancing past the buttons.
        if (page >= 2) return;
        page++;
        ShowPage();
    }

    public void AcceptAssignments()
    {
        if (!isOpen || page != 2 || accepted || showingNotice) return;
        accepted = true;
        ShowLines(acceptedLine, "");
        ShowChoices(false);
        nextButtonText.text = "קדימה";
    }

    public void ReturnToTraining()
    {
        if (!isOpen || page != 2 || accepted || showingNotice) return;
        CloseDialogue();
    }

    private void ShowPage()
    {
        if (page == 0) ShowLines(firstLine, secondLine);
        else if (page == 1) ShowLines(homeQuestion, PlayerProgressStore.CompletedWeeks > 0 ? repeatWeeklyTasksLine : weeklyTasksLine);
        else ShowLines(requirementLine, startQuestion);
        nextButtonText.text = "המשך";
        ShowChoices(page == 2);
    }

    private void ShowNotice(string first, string second)
    {
        showingNotice = true;
        ShowLines(first, second);
        ShowChoices(false);
        nextButtonText.text = "הבנתי, המפקד";
    }

    private void ShowLines(string first, string second)
    {
        // Separate rows keep the order of Hebrew sentences stable.
        dialogueLines[0].text = first;
        dialogueLines[1].text = second;
    }

    private void ShowChoices(bool show)
    {
        acceptButton.SetActive(show);
        trainButton.SetActive(show);
        nextButton.SetActive(!show);
    }

    private void CloseDialogue()
    {
        isOpen = false;
        dialoguePanel.SetActive(false);
        player.enabled = true;
    }
}
