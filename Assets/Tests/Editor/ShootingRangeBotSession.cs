using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// A test scenario copies a scene difficulty and can override one parameter for comparison.
internal sealed class RangeBotScenario
{
    public string Name;
    public MinigameMode Mode;
    public float? GreenChance;
    public float? WaveDelay;

    public RangeBotScenario(string name, MinigameMode mode, float? greenChance = null, float? waveDelay = null)
    {
        Name = name;
        Mode = mode;
        GreenChance = greenChance;
        WaveDelay = waveDelay;
    }
}

internal sealed class RangeBotRunResult
{
    public string Scenario;
    public string Bot;
    public int Seed;
    public int MinTargets;
    public int MaxTargets;
    public float GreenChance;
    public float WaveDelay;
    public float GreenPenalty;
    public int RequiredScore;
    public float InitialTime;
    public float ElapsedGameSeconds;
    public float PenaltySeconds;
    public int FinalScore;
    public int Shots;
    public int RedHits;
    public int GreenHits;
    public int ObservedWaves;
    public bool Passed;
}

// Drives a bot through the real scene. It never ticks a substitute timer or creates waves.
// Scene-only overrides are discarded on unload; player preferences are handled by the test scope.
internal sealed class ShootingRangeBotSession : IDisposable
{
    public const float ShotInterval = .35f;
    public bool Finished { get; private set; }
    public RangeBotRunResult Result { get; private set; }
    public ShootingRangeScore Score { get; private set; }
    public ShootingRangeTimer Timer { get; private set; }

    private readonly RangeBotScenario scenario;
    private readonly bool useSmartBot;
    private readonly int seed;
    private readonly HashSet<int> observedTargets = new HashSet<int>();
    private IShootingRangeBot bot;
    private float startedAt = -1f;
    private float nextShotAt;

    public ShootingRangeBotSession(RangeBotScenario scenario, bool useSmartBot, int seed)
    {
        this.scenario = scenario;
        this.useSmartBot = useSmartBot;
        this.seed = seed;
    }

    public AsyncOperation Load()
    {
        MinigameSession.Select(MinigameId.ShootingRange, scenario.Mode, Vector2.zero);
        SceneManager.sceneLoaded += ConfigureScene;
        return SceneManager.LoadSceneAsync("ShootingRangeMG");
    }

    // sceneLoaded runs after Awake and before Start, so the selected settings are
    // available while the actual spawner and timer have not begun their round yet.
    private void ConfigureScene(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "ShootingRangeMG") return;
        SceneManager.sceneLoaded -= ConfigureScene;
        var settings = Object.FindFirstObjectByType<RangeDifficultySettings>();
        var values = GameTestTools.Get<RangeDifficultyValues>(settings,
            scenario.Mode == MinigameMode.Easy ? "easy" : scenario.Mode == MinigameMode.Hard ? "hard" : "medium");
        var spawner = Object.FindFirstObjectByType<WaveSpawner>(FindObjectsInactive.Include);
        Timer = Object.FindFirstObjectByType<ShootingRangeTimer>(FindObjectsInactive.Include);
        Score = Object.FindFirstObjectByType<ShootingRangeScore>(FindObjectsInactive.Include);
        float green = scenario.GreenChance ?? values.greenChance;
        float delay = scenario.WaveDelay ?? values.waveDelay;
        spawner.ConfigureRound(values.minTargets, values.maxTargets, green, delay, values.requiredScore, false);
        Timer.ConfigureRound(values.greenPenalty);

        // Keep comparisons offline and quiet without changing saved scene settings or system volume.
        foreach (var remote in Object.FindObjectsByType<RangeRemoteConfig>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            remote.enabled = false;
        foreach (var audio in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            audio.mute = true;

        bot = useSmartBot
            ? (IShootingRangeBot)new SmartRedOnlyBot(GameTestTools.Get<Vector2>(spawner, "spawnCenter"))
            : new SimpleTriggerHappyBot();
        Result = new RangeBotRunResult {
            Scenario = scenario.Name, Bot = bot.BotName, Seed = seed,
            MinTargets = values.minTargets, MaxTargets = values.maxTargets,
            GreenChance = green, WaveDelay = delay, GreenPenalty = values.greenPenalty,
            RequiredScore = values.requiredScore, InitialTime = Timer.GetTimeRemaining()
        };
        Timer.TimeDeducted += RecordPenalty;
        Timer.RoundFinished += RecordFinish;
        UnityEngine.Random.InitState(seed);
    }

    // Called once per frame by Unity Test. Both bots share the same shooting interval.
    public void Step()
    {
        if (Finished || Timer == null || !GameTestTools.Get<bool>(Timer, "timerIsRunning")) return;
        if (startedAt < 0f)
        {
            startedAt = Time.time;
            nextShotAt = startedAt + ShotInterval;
        }
        var targets = Object.FindObjectsByType<Target>(FindObjectsSortMode.InstanceID);
        bool newWave = false;
        foreach (var target in targets)
            if (observedTargets.Add(target.GetInstanceID())) newWave = true;
        if (newWave) Result.ObservedWaves++;
        if (Time.time < nextShotAt) return;
        if (bot.Step(targets) != null) nextShotAt = Time.time + ShotInterval;
    }

    private void RecordPenalty(float seconds) => Result.PenaltySeconds += seconds;

    private void RecordFinish(int score, int requiredScore)
    {
        if (Finished) return;
        Finished = true;
        Result.FinalScore = score;
        Result.RequiredScore = requiredScore;
        Result.Passed = score >= requiredScore;
        Result.ElapsedGameSeconds = startedAt < 0f ? 0f : Time.time - startedAt;
        Result.Shots = bot.ShotsFired;
        Result.RedHits = bot.RedHits;
        Result.GreenHits = bot.GreenHits;
    }

    public void Dispose()
    {
        SceneManager.sceneLoaded -= ConfigureScene;
        if (Timer == null) return;
        Timer.TimeDeducted -= RecordPenalty;
        Timer.RoundFinished -= RecordFinish;
    }
}
