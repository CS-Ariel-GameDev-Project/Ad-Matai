using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;

public class ShootingRangeBotTests
{
    private const int PassScoreThreshold = 350;
    private const float InitialRoundTimeSeconds = 30f;
    private const float WaveIntervalSeconds = 0.65f;
    private const float TimePenaltyPerGreenHitSeconds = 2.0f;

    private readonly List<GameObject> spawnedObjects = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        for (int i = spawnedObjects.Count - 1; i >= 0; i--)
        {
            if (spawnedObjects[i] != null)
            {
                var score = spawnedObjects[i].GetComponent<ShootingRangeScore>();
                if (score != null)
                    InvokeLifecycle(score, "OnDisable");

                Object.DestroyImmediate(spawnedObjects[i]);
            }
        }
        spawnedObjects.Clear();
    }

    [Test]
    public void SimpleBot_ShootsGreenPenaltyTargets_LosesTime_AndFailsPassScore()
    {
        ShootingRangeScore scoreTracker = CreateScoreTracker();
        var simpleBot = new SimpleTriggerHappyBot();

        float remainingTime = RunTimedRangeSession(simpleBot);
        int finalScore = scoreTracker.GetCurrentScore();

        Debug.Log($"[{simpleBot.BotName}] Shots: {simpleBot.ShotsFired} | Red: {simpleBot.RedHits} | Green Penalties: {simpleBot.GreenHits} | Time Left: {remainingTime:F1}s | Final Score: {finalScore}");

        Assert.Greater(simpleBot.RedHits, 0, "Simple bot should shoot red targets when they appear first.");
        Assert.Greater(simpleBot.GreenHits, 0, "Simple bot should also mistakenly shoot green penalty targets.");
        Assert.Less(finalScore, PassScoreThreshold, "Time penalties from green targets should cut the 30s round short before reaching 350 points.");
    }

    [Test]
    public void SmartBot_AvoidsGreenTargets_PreservesTime_AndClears350PassScore()
    {
        ShootingRangeScore scoreTracker = CreateScoreTracker();
        var smartBot = new SmartRedOnlyBot();

        float remainingTime = RunTimedRangeSession(smartBot);
        int finalScore = scoreTracker.GetCurrentScore();

        Debug.Log($"[{smartBot.BotName}] Shots: {smartBot.ShotsFired} | Red: {smartBot.RedHits} | Green Penalties: {smartBot.GreenHits} | Time Left: {remainingTime:F1}s | Final Score: {finalScore}");

        Assert.AreEqual(0, smartBot.GreenHits, "Smart bot must never shoot a green penalty target.");
        Assert.GreaterOrEqual(finalScore, PassScoreThreshold, "Smart bot should keep the full 30s round time and reach at least 350 points.");
    }

    [Test]
    public void SmartBot_SignificantlyOutscores_SimpleBot()
    {
        ShootingRangeScore simpleScoreTracker = CreateScoreTracker();
        var simpleBot = new SimpleTriggerHappyBot();
        RunTimedRangeSession(simpleBot);
        int simpleFinalScore = simpleScoreTracker.GetCurrentScore();

        TearDown();

        ShootingRangeScore smartScoreTracker = CreateScoreTracker();
        var smartBot = new SmartRedOnlyBot();
        RunTimedRangeSession(smartBot);
        int smartFinalScore = smartScoreTracker.GetCurrentScore();

        Debug.Log($"Shooting Range Bot Comparison (30s Round) -> Simple: {simpleFinalScore} pts vs Smart: {smartFinalScore} pts");

        Assert.Greater(smartFinalScore, simpleFinalScore);
    }

    private ShootingRangeScore CreateScoreTracker()
    {
        var canvasGo = new GameObject("TestCanvas");
        canvasGo.AddComponent<Canvas>();
        spawnedObjects.Add(canvasGo);

        var scoreGo = new GameObject("TestShootingRangeScore");
        scoreGo.transform.SetParent(canvasGo.transform);
        spawnedObjects.Add(scoreGo);

        var tmp = scoreGo.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset[] fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        if (fonts != null && fonts.Length > 0)
            tmp.font = fonts[0];

        var score = scoreGo.AddComponent<ShootingRangeScore>();
        FieldInfo penaltyPointsField = typeof(ShootingRangeScore).GetField("pointsDeductedPerGreenTarget", BindingFlags.Instance | BindingFlags.NonPublic);
        penaltyPointsField?.SetValue(score, 0);

        InvokeLifecycle(score, "Awake");
        InvokeLifecycle(score, "OnEnable");

        return score;
    }

    private float RunTimedRangeSession(IShootingRangeBot bot)
    {
        float timeRemaining = InitialRoundTimeSeconds;
        var rng = new System.Random(42);
        int wave = 0;

        void OnPenaltyHit() => timeRemaining -= TimePenaltyPerGreenHitSeconds;
        TargetEvents.OnPenaltyTargetHit += OnPenaltyHit;

        try
        {
            while (timeRemaining > 0f)
            {
                Target greenTarget = CreateTarget($"GreenTarget_{wave}", isPenalty: true, new Vector2(-1.5f, 0f));
                Target redTarget = CreateTarget($"RedTarget_{wave}", isPenalty: false, new Vector2(1.5f, 0f));

                var activeWaveTargets = rng.Next(0, 2) == 0
                    ? new List<Target> { greenTarget, redTarget }
                    : new List<Target> { redTarget, greenTarget };

                bot.Step(activeWaveTargets);

                timeRemaining -= WaveIntervalSeconds;
                wave++;
            }
        }
        finally
        {
            TargetEvents.OnPenaltyTargetHit -= OnPenaltyHit;
        }

        return Mathf.Max(0f, timeRemaining);
    }

    private Target CreateTarget(string name, bool isPenalty, Vector2 position)
    {
        var go = new GameObject(name);
        go.transform.position = position;
        spawnedObjects.Add(go);

        go.AddComponent<SpriteRenderer>();
        go.AddComponent<BoxCollider2D>();
        var target = go.AddComponent<Target>();

        FieldInfo penaltyField = typeof(Target).GetField("isPenaltyTarget", BindingFlags.Instance | BindingFlags.NonPublic);
        penaltyField?.SetValue(target, isPenalty);

        return target;
    }

    private static void InvokeLifecycle(object target, string methodName)
    {
        MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        method?.Invoke(target, null);
    }
}