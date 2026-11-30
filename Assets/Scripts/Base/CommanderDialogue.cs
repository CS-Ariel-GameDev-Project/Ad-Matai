using TMPro;
using UnityEngine;

// Displays the commander's introduction one line at a time.
public class CommanderDialogue : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private PlayerMovement player;

    [Header("Dialogue Lines")]
    [SerializeField, TextArea(2, 4)]
    private string[] lines =
    {
        "ברוך הבא לבסיס, חייל!",
        "בוא נראה קודם איך אתה מסתדר עם נשק.",
        "לך למטווח שמימין לרחבת המסדרים.",
        "כשתגיע לעמדה, לחץ E. שם תקבל הסבר לפני האימון."
    };

    private int currentLine;
    private bool isOpen;

    private void Awake()
    {
        // Keep the dialogue hidden until the soldier finishes arriving.
        dialoguePanel.SetActive(false);
    }

    // Called by ArrivalController after the soldier enters the base.
    public void BeginDialogue()
    {
        if (isOpen || lines.Length == 0)
            return;

        // Disable movement while the conversation is open.
        player.enabled = false;

        currentLine = 0;
        isOpen = true;
        dialoguePanel.SetActive(true);

        ShowCurrentLine();
    }

    // Connect this method to the dialogue panel's Button.
    public void NextLine()
    {
        if (!isOpen)
            return;

        currentLine++;

        if (currentLine >= lines.Length)
        {
            EndDialogue();
            return;
        }

        ShowCurrentLine();
    }

    private void ShowCurrentLine()
    {
        // Keep Hebrew text in its logical order in the Inspector.
        dialogueText.isRightToLeftText = true;
        dialogueText.text = lines[currentLine];
    }

    private void EndDialogue()
    {
        isOpen = false;
        dialoguePanel.SetActive(false);

        // The player can now walk to the shooting range.
        player.enabled = true;
    }
}