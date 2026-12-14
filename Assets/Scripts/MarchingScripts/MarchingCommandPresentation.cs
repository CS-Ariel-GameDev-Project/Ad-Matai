using TMPro;
using UnityEngine;

// Presents each scheduled command through the commander and the four demonstration soldiers.
public class MarchingCommandPresentation : MonoBehaviour
{
    [SerializeField] private MarchingSequence sequence;
    [SerializeField] private MarchingTimingJudge judge;
    [SerializeField] private MarchingDifficultySettings difficulty;
    [SerializeField] private TMP_Text commandText;
    [SerializeField] private MarchingSoldierAnimation[] formation;

    private int countdown = -1;

    private void OnEnable()
    {
        sequence.Restarted += OnRestart;
        sequence.CommandDue += ShowCommand;
        sequence.Completed += OnCompleted;
    }

    private void OnDisable()
    {
        sequence.Restarted -= OnRestart;
        sequence.CommandDue -= ShowCommand;
        sequence.Completed -= OnCompleted;
    }

    private void OnRestart()
    {
        countdown = -1;
        foreach (var soldier in formation) soldier.PlayCommand(MarchingCommand.Stop);
    }

    private void Update()
    {
        if (!sequence.IsRunning || sequence.Cues.Length == 0) return;
        double remaining = sequence.GetCueTime(0) - sequence.ElapsedTime;
        if (remaining <= 0) return;
        int value = Mathf.CeilToInt((float)remaining);
        if (value == countdown) return;
        countdown = value;
        commandText.isRightToLeftText = false;
        commandText.text = value.ToString();
    }

    private void ShowCommand(int index, MarchingCommand command)
    {
        commandText.isRightToLeftText = true;
        commandText.text = command == MarchingCommand.Left ? "שמאל!"
            : command == MarchingCommand.Right ? "ימין!" : "עצור!";
        foreach (var soldier in formation) soldier.PlayCommand(command);
    }

    private void OnCompleted()
    {
        commandText.isRightToLeftText = true;
        commandText.text = difficulty != null && difficulty.IsTutorial ? "סיום התרגול"
            : judge != null ? (judge.HasPassed ? "עברת!" : "לא עברת") : "סיום התרגול";
        foreach (var soldier in formation) soldier.PlayCommand(MarchingCommand.Stop);
    }
}
