using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Test-only access to the game's private callbacks and Inspector fields.
// Production scripts do not need extra public methods just for the tests.
internal static class GameTestTools
{
    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private const string ScopeKey = "AdMatai.Tests.SceneScope";
    private const string ProgressKey = "RangeTutorialCompleted";

    [Serializable] private class SavedScene { public string path; public bool loaded; public bool active; }
    [Serializable] private class SavedSetup
    {
        public SavedScene[] scenes;
        public bool hadProgress;
        public int progress;
        public RangeMode mode;
        public Vector2 returnPosition;
        public bool hadPosition;
        public bool returning;
    }

    public static void Set(object target, string name, object value)
    {
        var field = target.GetType().GetField(name, Fields);
        Assert.That(field, Is.Not.Null, "Missing game field: " + name);
        field.SetValue(target, value);
    }

    public static T Get<T>(object target, string name)
    {
        var field = target.GetType().GetField(name, Fields);
        Assert.That(field, Is.Not.Null, "Missing game field: " + name);
        return (T)field.GetValue(target);
    }

    public static object Call(object target, string name, params object[] arguments)
    {
        var method = target.GetType().GetMethod(name, Fields);
        Assert.That(method, Is.Not.Null, "Missing game callback: " + name);
        try { return method.Invoke(target, arguments); }
        catch (TargetInvocationException error) { throw error.InnerException ?? error; }
    }

    public static void SaveEditorState()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
            Assert.That(SceneManager.GetSceneAt(i).isDirty, Is.False, "Save open scenes before running tests.");

        var setup = new SavedSetup
        {
            scenes = EditorSceneManager.GetSceneManagerSetup().Select(s => new SavedScene
                { path = s.path, loaded = s.isLoaded, active = s.isActive }).ToArray(),
            hadProgress = PlayerPrefs.HasKey(ProgressKey),
            progress = PlayerPrefs.GetInt(ProgressKey, 0),
            mode = RangeSession.Mode,
            returnPosition = RangeSession.BaseReturnPosition,
            hadPosition = RangeSession.HasBaseReturnPosition,
            returning = RangeSession.ReturningToBase
        };
        SessionState.SetString(ScopeKey, JsonUtility.ToJson(setup));
    }

    public static void RestoreEditorState()
    {
        string json = SessionState.GetString(ScopeKey, "");
        if (string.IsNullOrEmpty(json)) return;
        var setup = JsonUtility.FromJson<SavedSetup>(json);

        if (setup.hadProgress) PlayerPrefs.SetInt(ProgressKey, setup.progress);
        else PlayerPrefs.DeleteKey(ProgressKey);
        PlayerPrefs.Save();
        RangeSession.Mode = setup.mode;
        RangeSession.ReturningToBase = setup.returning;
        typeof(RangeSession).GetField("<BaseReturnPosition>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic)
            .SetValue(null, setup.returnPosition);
        typeof(RangeSession).GetField("<HasBaseReturnPosition>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic)
            .SetValue(null, setup.hadPosition);

        var scenes = setup.scenes.Where(s => !string.IsNullOrEmpty(s.path)).Select(s => new SceneSetup
            { path = s.path, isLoaded = s.loaded, isActive = s.active }).ToArray();
        if (scenes.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(scenes);
        SessionState.EraseString(ScopeKey);
    }

    public static GameObject Object(string name, bool active = true)
    {
        var go = new GameObject(name);
        go.SetActive(active);
        return go;
    }

    public static TextMeshProUGUI Text(string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        var text = go.AddComponent<TextMeshProUGUI>();
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Signage/Rubik-Bold-Hebrew.asset");
        return text;
    }

    public static PlayerMovement Player(string name = "TestPlayer")
    {
        var go = Object(name);
        go.AddComponent<SpriteRenderer>();
        var body = go.AddComponent<Rigidbody2D>();
        body.gravityScale = 0;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        var animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/Player.controller");
        return go.AddComponent<PlayerMovement>();
    }

    public static void RunImmediate(IEnumerator routine)
    {
        // Used only for zero-duration fades and immediate return branches.
        int remaining = 100;
        while (routine.MoveNext())
        {
            Assert.That(--remaining, Is.GreaterThan(0), "Routine did not finish immediately.");
            if (routine.Current is IEnumerator nested) RunImmediate(nested);
            else Assert.Fail("This test expected no frame or time wait.");
        }
    }
}

// Each fixture gets an empty scene. No test objects are saved to game scenes.
[Category("AdMatai")]
public abstract class IsolatedGameTests
{
    [SetUp]
    public void CreateTestScene()
    {
        GameTestTools.SaveEditorState();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    [TearDown]
    public void RestoreScene()
    {
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            UnityEngine.Object.DestroyImmediate(root);
        GameTestTools.RestoreEditorState();
    }
}
