using TMPro;
using UnityEngine;

// Displays the sequence's remaining round time; it does not run a second clock.
public class MarchingTimerView : MonoBehaviour
{
    [SerializeField] private MarchingSequence sequence;
    [SerializeField] private TMP_Text timeText;
    private int lastSecond = -1;

    private void Update()
    {
        int seconds = Mathf.CeilToInt(sequence.TimeRemaining);
        if (seconds == lastSecond) return;
        lastSecond = seconds;
        timeText.text = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
    }
}
