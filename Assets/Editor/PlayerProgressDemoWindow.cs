using System;
using UnityEditor;
using UnityEngine;

// Editor-only controls for preparing demonstrations without replaying every weekly run.
// Uses the same save and HUD update methods as normal gameplay.
public class PlayerProgressDemoWindow : EditorWindow
{
    private SoldierRank rank;
    private int experience;
    private bool released;

    public static bool CanApplyProgress => !IsBusy && !EditorApplication.isCompiling &&
        !(EditorApplication.isPlayingOrWillChangePlaymode && !Application.isPlaying);

    [MenuItem("Ad Matai/Player Progress (Demo)")]
    public static void Open()
    {
        var window = GetWindow<PlayerProgressDemoWindow>("Player Progress");
        window.minSize = new Vector2(390, 300);
        window.ReadSavedProgress();
    }

    private void OnEnable() => ReadSavedProgress();

    private void ReadSavedProgress()
    {
        rank = PlayerProgressStore.Rank;
        experience = PlayerProgressStore.Experience;
        released = PlayerProgressStore.IsReleased;
        Repaint();
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(12);
        EditorGUILayout.LabelField("Classroom Demo", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Changes this computer's saved progress. In Play Mode, the base HUD updates immediately. Tutorial completion stays unchanged.", MessageType.Info);
        EditorGUILayout.Space(8);
        rank = (SoldierRank)EditorGUILayout.EnumPopup("Rank", rank);
        experience = Mathf.Max(0, EditorGUILayout.IntField("XP", experience));
        using (new EditorGUI.DisabledScope(rank != SoldierRank.SamalRishon))
            released = EditorGUILayout.Toggle("Already discharged", released);

        bool busy = !CanApplyProgress;
        using (new EditorGUI.DisabledScope(busy))
        {
            EditorGUILayout.Space(8);
            if (GUILayout.Button("Apply Rank and XP", GUILayout.Height(32)))
            {
                ApplyProgress(rank, experience, released);
                ReadSavedProgress();
            }
            if (GUILayout.Button("Prepare Discharge Demo (Samal Rishon, 400 XP)", GUILayout.Height(32)))
            {
                ApplyProgress(SoldierRank.SamalRishon, 400, false);
                ReadSavedProgress();
            }
        }
        if (busy) EditorGUILayout.HelpBox("Finish the weekly run or cutscene before changing progress.", MessageType.Info);
        if (GUILayout.Button("Read Saved Progress")) ReadSavedProgress();
    }

    private static bool IsBusy
    {
        get
        {
            var sequence = WeeklyGameSequence.Instance;
            if (sequence != null && (sequence.IsLoading ||
                (sequence.CurrentRun != null && !sequence.CurrentRun.IsFinished))) return true;
            foreach (var video in UnityEngine.Object.FindObjectsByType<BaseCutscenePlayer>(FindObjectsSortMode.None))
                if (video.IsPlaying) return true;
            return false;
        }
    }

    // Called by the window buttons; never included in a player build.
    public static void ApplyProgress(SoldierRank newRank, int newExperience, bool alreadyDischarged)
    {
        if (IsBusy) throw new InvalidOperationException("Cannot change progress during a weekly run or cutscene.");
        PlayerPrefs.SetInt(PlayerProgressStore.ReleasedKey,
            alreadyDischarged && newRank == SoldierRank.SamalRishon ? 1 : 0);
        PlayerProgressStore.SaveProgress(newRank, newExperience);

        // Edit Mode changes the save only, keeping the scene's default values untouched.
        if (Application.isPlaying)
            foreach (var model in UnityEngine.Object.FindObjectsByType<PlayerExperience>(FindObjectsSortMode.None))
                model.SetProgress(PlayerProgressStore.Rank, PlayerProgressStore.Experience);
        EditorApplication.QueuePlayerLoopUpdate();
    }
}
