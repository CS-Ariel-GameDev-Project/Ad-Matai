using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Positions command arrows from the shared clock; the timing judge never depends on pixels.
public class MarchingRhythmLane : MonoBehaviour
{
    [SerializeField] private MarchingSequence sequence;
    [SerializeField] private MarchingTimingJudge judge;
    [SerializeField] private RectTransform noteArea;
    [SerializeField] private Image notePrefab;
    [SerializeField, Min(0.5f)] private float approachSeconds = 2.25f;
    [SerializeField] private Color stopColor = new Color(1f, 0.4f, 0.35f);

    private readonly List<Image> notes = new List<Image>();

    private void OnEnable() => sequence.Restarted += RebuildNotes;

    private void OnDisable() => sequence.Restarted -= RebuildNotes;

    private void RebuildNotes()
    {
        // Reuse images, even when the new random schedule has a different command count.
        while (notes.Count < sequence.Cues.Length)
            notes.Add(Instantiate(notePrefab, noteArea));
        for (int i = 0; i < notes.Count; i++)
        {
            var note = notes[i];
            note.gameObject.SetActive(false);
            if (i >= sequence.Cues.Length) continue;
            note.name = "Command" + (i + 1) + "_" + sequence.Cues[i].command;
            note.rectTransform.localScale = Vector3.one;
            note.rectTransform.localRotation = Quaternion.identity;
            note.color = notePrefab.color;
            var command = sequence.Cues[i].command;
            if (command == MarchingCommand.Left) note.rectTransform.localScale = new Vector3(-1, 1, 1);
            if (command == MarchingCommand.Stop)
            {
                note.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
                note.color = stopColor;
            }
        }
        Update();
    }

    private void Update()
    {
        if (notes.Count < sequence.Cues.Length) return;
        float speed = noteArea.rect.width * 0.5f / approachSeconds;
        for (int i = 0; i < sequence.Cues.Length; i++)
        {
            double remaining = sequence.GetCueTime(i) - sequence.ElapsedTime;
            bool visible = sequence.IsRunning && !judge.IsResolved(i)
                && remaining <= approachSeconds + 0.3f && remaining >= -0.5f;
            notes[i].gameObject.SetActive(visible);
            // At remaining == 0, the arrow center is exactly inside the hit window.
            if (visible) notes[i].rectTransform.anchoredPosition = new Vector2((float)remaining * speed, 0);
        }
    }
}
