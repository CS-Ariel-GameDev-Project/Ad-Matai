using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public class WeeklyGameScene
{
    public MinigameId game;
    public string sceneName;
}

// Moves one weekly run between the existing game scenes and the final summary.
// The run calculates rewards; the progress store saves them; individual games only report results.
public class WeeklyGameSequence : MonoBehaviour
{
    public static WeeklyGameSequence Instance { get; private set; }

    [SerializeField] private WeeklyGameScene[] gameScenes;
    [SerializeField] private WeeklyRunSummaryView summaryView;
    [SerializeField] private WeeklyTransitionView transitionView;
    [SerializeField] private string baseSceneName = "MainScene";
    [SerializeField, Min(0f)] private float resultPause = 0.6f;
    [SerializeField, Min(0f)] private float transitionDuration = 4f;

    public WeeklyRun CurrentRun { get; private set; }
    public bool IsLoading { get; private set; }
    private MinigameId loadedGame;
    private bool ownsGameScene;
    private bool waitingForResult;
    private static bool returningFromHome;
    private static bool returningFromFailedWeek;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        Instance = null;
        returningFromHome = returningFromFailedWeek = false;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Connected to the commander's acceptance event in the base scene.
    public void StartWeek()
    {
        // Newly loaded base scenes contain a duplicate which forwards to the persistent sequence.
        if (Instance != this)
        {
            if (Instance != null) Instance.StartWeek();
            return;
        }
        if (IsLoading || ownsGameScene || (CurrentRun != null && !CurrentRun.IsFinished)) return;
        foreach (MinigameId game in Enum.GetValues(typeof(MinigameId)))
            if (!GameProgress.HasCompletedTutorial(game)) return;

        var experience = FindFirstObjectByType<PlayerExperience>();
        if (experience != null)
            PlayerProgressStore.SaveProgress(experience.Rank, experience.Experience);
        if (PlayerProgressStore.HasPendingPromotion || PlayerProgressStore.IsReleased) return;

        var player = FindFirstObjectByType<PlayerMovement>();
        if (player != null)
        {
            MinigameSession.RememberBasePosition(player.GetComponent<Rigidbody2D>().position);
            player.enabled = false;
        }
        CurrentRun = new WeeklyRun(PlayerProgressStore.Rank, new System.Random());
        summaryView.Hide();
        StartCoroutine(LoadNextGame());
    }

    // Result views use the return value to keep their standalone retry panels out of a weekly run.
    public static bool TryCompleteRound(MinigameId game, bool passed)
    {
        var sequence = Instance;
        if (sequence == null || !sequence.ownsGameScene || sequence.loadedGame != game ||
            SceneManager.GetActiveScene().name != sequence.SceneName(game)) return false;
        if (!sequence.waitingForResult) return true;

        sequence.waitingForResult = false;
        int reward = sequence.CurrentRun.CompleteCurrentGame(passed);
        PlayerProgressStore.AddExperience(reward);
        if (sequence.CurrentRun.IsFinished) PlayerProgressStore.CompleteWeek();
        sequence.StartCoroutine(sequence.ContinueAfterResult());
        return true;
    }

    private IEnumerator ContinueAfterResult()
    {
        yield return new WaitForSecondsRealtime(resultPause);
        if (CurrentRun.IsFinished) summaryView.Show(CurrentRun);
        else yield return LoadNextGame();
    }

    private IEnumerator LoadNextGame()
    {
        IsLoading = true;
        WeeklyAssignment assignment = CurrentRun.CurrentAssignment;
        waitingForResult = false;
        transitionView.Show(CurrentRun);

        // Prepare the next scene behind the briefing. Its gameplay cannot start
        // until activation, so the countdown never consumes the next game's timer.
        var loading = SceneManager.LoadSceneAsync(SceneName(assignment.Game));
        loading.allowSceneActivation = false;
        float remaining = transitionDuration;
        while (remaining > 0f)
        {
            transitionView.SetCountdown(remaining, transitionDuration);
            yield return null;
            remaining -= Time.unscaledDeltaTime;
        }
        transitionView.ShowLoading();
        while (loading.progress < 0.9f) yield return null;

        loadedGame = assignment.Game;
        ownsGameScene = true;
        waitingForResult = true;
        MinigameSession.Select(assignment.Game, assignment.Mode, MinigameSession.BaseReturnPosition);
        loading.allowSceneActivation = true;
        yield return loading;
        transitionView.Hide();
        IsLoading = false;
    }

    private string SceneName(MinigameId game)
    {
        foreach (var entry in gameScenes)
            if (entry.game == game) return entry.sceneName;
        throw new InvalidOperationException("No weekly game scene configured for " + game);
    }

    public void ReturnToBase()
    {
        if (IsLoading || CurrentRun == null || !CurrentRun.IsFinished || !ownsGameScene) return;
        IsLoading = true;
        returningFromHome = CurrentRun.HasEarnedLeave;
        returningFromFailedWeek = !CurrentRun.HasEarnedLeave;
        ownsGameScene = false;
        summaryView.Hide();
        // A failed week returns to the commander; home leave plays the base arrival again.
        if (returningFromFailedWeek) MinigameSession.RequestReturn(loadedGame);
        StartCoroutine(LoadBase());
    }

    private IEnumerator LoadBase()
    {
        yield return SceneManager.LoadSceneAsync(baseSceneName);
        IsLoading = false;
    }

    public static bool ConsumeHomeReturn()
    {
        bool pending = returningFromHome;
        returningFromHome = false;
        return pending;
    }

    public static bool ConsumeFailedReturn()
    {
        bool pending = returningFromFailedWeek;
        returningFromFailedWeek = false;
        return pending;
    }

    // A new game starts a fresh service record, including any unfinished in-memory week.
    public static void ResetForNewGame()
    {
        returningFromHome = returningFromFailedWeek = false;
        if (Instance == null) return;
        Instance.StopAllCoroutines();
        Instance.CurrentRun = null;
        Instance.ownsGameScene = false;
        Instance.waitingForResult = false;
        Instance.IsLoading = false;
        Instance.summaryView.Hide();
        Instance.transitionView.Hide();
    }
}
