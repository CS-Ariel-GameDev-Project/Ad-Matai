using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

// One editable entry on the commander's training board.
[Serializable]
public class TrainingChecklistEntry
{
    public MinigameId game;
    // Unconnected stations stay incomplete until their tutorial is available.
    public bool isConnected = true;
    public GameObject completionMark;
    public TMP_Text statusText;
}

// Reads saved tutorial progress whenever the player talks to the commander.
public class CommanderTrainingChecklist : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private PlayerMovement player;
    [SerializeField] private GameObject checklistPanel;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private TrainingChecklistEntry[] entries = new TrainingChecklistEntry[0];

    [Header("Commander Messages")]
    [SerializeField, TextArea(2, 4)] private string unfinishedMessage = "עוד לא סיימת הכל. תחזור אליי כשתסיים.";
    [SerializeField, TextArea(2, 4)] private string completedMessage = "עברת את כל ההדרכות. כל הכבוד, חייל!";
    [SerializeField] private UnityEvent onCompletedBoardClosed = new UnityEvent();

    private bool isOpen;

    public bool AllTrainingCompleted
    {
        get
        {
            if (entries.Length == 0) return false;
            foreach (var entry in entries)
                if (!entry.isConnected || !GameProgress.HasCompletedTutorial(entry.game)) return false;
            return true;
        }
    }

    private void Awake()
    {
        checklistPanel.SetActive(false);
    }

    // Connected to the commander's StationInteraction event.
    public void OpenChecklist()
    {
        // The introduction or another menu may already be using player control.
        if (isOpen || !player.isActiveAndEnabled)
            return;

        // After the first weekly attempt, the commander goes straight to the next offer
        // or promotion notice instead of reopening an already completed checklist.
        if (AllTrainingCompleted && PlayerProgressStore.CompletedWeeks > 0)
        {
            onCompletedBoardClosed.Invoke();
            return;
        }

        bool allCompleted = entries.Length > 0;
        foreach (var entry in entries)
        {
            bool completed = entry.isConnected && GameProgress.HasCompletedTutorial(entry.game);
            entry.completionMark.SetActive(completed);
            entry.statusText.text = completed ? "הושלם" : "טרם הושלם";
            allCompleted &= completed;
        }

        // Opening the board only reads progress; it never completes an exercise.
        messageText.text = allCompleted ? completedMessage : unfinishedMessage;
        player.enabled = false;
        isOpen = true;
        checklistPanel.SetActive(true);
    }

    // The close button returns control to the player.
    public void CloseChecklist()
    {
        if (!isOpen)
            return;

        checklistPanel.SetActive(false);
        isOpen = false;
        player.enabled = true;

        // The following conversation decides what to offer after training.
        if (AllTrainingCompleted)
            onCompletedBoardClosed.Invoke();
    }
}
