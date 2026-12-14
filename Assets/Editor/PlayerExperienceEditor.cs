using UnityEditor;
using UnityEngine;

// Makes Inspector changes use the same save and HUD refresh path as the demo window.
[CustomEditor(typeof(PlayerExperience))]
public class PlayerExperienceEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var progress = (PlayerExperience)target;
        using (new EditorGUI.DisabledScope(!PlayerProgressDemoWindow.CanApplyProgress))
        {
            bool changed = DrawDefaultInspector();
            // In Play Mode, changing the fields should immediately affect office checks.
            if (changed && Application.isPlaying) ApplyInspectorValues(progress);

            EditorGUILayout.Space(8);
            EditorGUILayout.HelpBox(Application.isPlaying
                ? "Rank and XP changes update the save and HUD immediately."
                : "Saved progress overrides these defaults when Play starts. Apply these values to use them in the game.", MessageType.Info);
            if (GUILayout.Button("Apply Inspector Rank and XP to Save", GUILayout.Height(30)))
                ApplyInspectorValues(progress);
        }
        EditorGUILayout.LabelField("Saved progress", PlayerProgressStore.Rank + " / " + PlayerProgressStore.Experience + " XP");
        if (GUILayout.Button("Open Progress Demo Window")) PlayerProgressDemoWindow.Open();
    }

    // Also works before Play, without needing the persistence component to be enabled.
    public static void ApplyInspectorValues(PlayerExperience progress)
    {
        PlayerProgressDemoWindow.ApplyProgress(progress.Rank, progress.Experience, false);
    }
}
