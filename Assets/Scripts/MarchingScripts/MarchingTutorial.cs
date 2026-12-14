using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public enum MarchingTutorialStep { NotStarted, Left, Right, Stop, ShortSequence, Completed }

// Guides four short exercises with the existing timeline and timing judge.
public class MarchingTutorial : MonoBehaviour
{
    [Header("Gameplay")]
    [SerializeField] private MarchingSequence sequence;
    [SerializeField] private MarchingTimingJudge judge;
    [SerializeField] private MarchingPlayerInput playerInput;
    [SerializeField] private GameObject[] roundHud;
    [SerializeField] private float lessonTempo = 80;

    [Header("Instructions")]
    [SerializeField] private GameObject instructionPanel;
    [SerializeField] private TMP_Text instructionTitle;
    [SerializeField] private TMP_Text stepText;
    [SerializeField] private TMP_Text[] instructionLines;
    [SerializeField] private Button continueButton;
    [SerializeField] private TMP_Text continueLabel;
    [SerializeField] private UnityEvent onTutorialCompleted = new UnityEvent();

    private readonly MarchingCommand[][] lessons = {
        new[] { MarchingCommand.Left }, new[] { MarchingCommand.Right }, new[] { MarchingCommand.Stop },
        new[] { MarchingCommand.Left, MarchingCommand.Right, MarchingCommand.Stop, MarchingCommand.Left, MarchingCommand.Right }
    };
    private readonly string[] instructions = {
        "נתחיל בצעד שמאלה.\nכשהחץ במרכז המסגרת, לחץ על חץ שמאלה.\nהכיוונים הם לפי מה שרואים במסך.",
        "עכשיו צעד ימינה.\nכשהחץ במרכז המסגרת, לחץ על חץ ימינה.\nכל צעד נסגר בחזרה לעמידה.",
        "החץ האדום למטה הוא פקודת עצירה.\nלחץ על חץ למטה כשהוא במרכז המסגרת.\nצריך לתזמן גם עצירה, אפילו כשכבר עומדים.",
        "עכשיו נחבר לרצף קצר: שמאל, ימין, עצור, שמאל, ימין.\nלחץ בכל פעם כשהחץ מגיע למרכז המסגרת.\nאחרי העצירה מחכים פעימה נוספת ואז ממשיכים."
    };
    private bool started;
    private bool attemptRunning;
    private bool[] successful;
    private int lessonIndex;
    public MarchingTutorialStep Step { get; private set; }
    public bool TutorialCompleted { get; private set; }

    private void Awake() => instructionPanel.SetActive(false);

    public void BeginTutorial()
    {
        if (started) return;
        started = true;
        foreach (var item in roundHud) item.SetActive(false);
        judge.Judged += OnJudged;
        sequence.Completed += OnLessonEnded;
        ShowLessonInstruction(false);
    }

    // Connected to the existing Continue button copied from the kitchen tutorial.
    public void Continue()
    {
        if (!started || TutorialCompleted || attemptRunning) return;
        successful = new bool[lessons[lessonIndex].Length];
        attemptRunning = true;
        instructionPanel.SetActive(false);
        playerInput.enabled = true;
        sequence.PlayLesson(lessons[lessonIndex], lessonTempo);
    }

    private void OnJudged(int index, MarchingRating rating)
    {
        if (attemptRunning && index >= 0 && index < successful.Length)
            successful[index] = rating != MarchingRating.Miss;
    }

    private void OnLessonEnded()
    {
        if (!attemptRunning) return;
        attemptRunning = false;
        playerInput.enabled = false;
        if (!successful.All(value => value))
        {
            ShowLessonInstruction(true);
            return;
        }
        lessonIndex++;
        if (lessonIndex < lessons.Length)
        {
            ShowLessonInstruction(false);
            return;
        }
        TutorialCompleted = true;
        Step = MarchingTutorialStep.Completed;
        instructionTitle.text = "ההדרכה הושלמה!";
        stepText.text = "";
        ShowLines("עכשיו אתה מוכן לשלבים הרגילים.\nבכל שלב יש חצי דקה להגיע ליעד הניקוד.\nחוזרים לבסיס. בהצלחה במסדר!");
        continueButton.gameObject.SetActive(false);
        instructionPanel.SetActive(true);
        onTutorialCompleted.Invoke();
    }

    private void ShowLessonInstruction(bool retry)
    {
        Step = (MarchingTutorialStep)(lessonIndex + 1);
        playerInput.enabled = false;
        instructionTitle.text = retry ? "אין לחץ, ננסה שוב" : lessonIndex == 0 ? "הדרכת צעידה" : "מצוין! ממשיכים";
        stepText.text = (lessonIndex + 1) + " / 4";
        ShowLines(instructions[lessonIndex]);
        continueLabel.text = retry ? "נסה שוב" : "המשך";
        continueButton.gameObject.SetActive(true);
        instructionPanel.SetActive(true);
    }

    private void ShowLines(string message)
    {
        var lines = message.Split('\n');
        for (int i = 0; i < instructionLines.Length; i++)
        {
            instructionLines[i].isRightToLeftText = true;
            instructionLines[i].text = i < lines.Length ? lines[i] : "";
        }
    }

    private void OnDisable()
    {
        if (judge != null) judge.Judged -= OnJudged;
        if (sequence != null) sequence.Completed -= OnLessonEnded;
    }
}
