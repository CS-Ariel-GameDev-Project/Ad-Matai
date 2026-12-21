using TMPro;
using UnityEngine;
using System;

// Displays the commander's introduction one line at a time.
public class CommanderDialogue : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private PlayerMovement player;
    [SerializeField] private GameObject continueHint;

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
    private string[] activeLines;
    private Action onCompleted;

    private void Awake()
    {
        // Keep the dialogue hidden until the soldier finishes arriving.
        dialoguePanel.SetActive(false);
    }

    // Called by ArrivalController after the soldier enters the base.
    public void BeginDialogue()
    {
        BeginDialogue(lines);
    }

    // Ambient NPCs may use the common panel only while the player has control.
    public bool TryBeginNearbyDialogue(string[] messages, Action completed)
    {
        if (!player.isActiveAndEnabled || isOpen || messages == null || messages.Length == 0)
            return false;

        BeginDialogue(messages, completed);
        return true;
    }

    // Other base conversations can reuse the same panel and click-to-continue behaviour.
    public void BeginDialogue(string[] messages, Action completed = null)
    {
        if (isOpen || messages == null || messages.Length == 0)
            return;

        // Disable movement while the conversation is open.
        player.enabled = false;

        currentLine = 0;
        activeLines = messages;
        onCompleted = completed;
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

        if (currentLine >= activeLines.Length)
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
        dialogueText.text = activeLines[currentLine];
        if (continueHint != null) continueHint.SetActive(currentLine == 0);
    }

    private void EndDialogue()
    {
        isOpen = false;
        dialoguePanel.SetActive(false);

        // Return control before any follow-up action starts.
        player.enabled = true;
        var completion = onCompleted;
        onCompleted = null;
        completion?.Invoke();
    }
}
