using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Runs the same scene, prefabs, wave coroutine, score events and countdown as a player.
public class ShootingRangeBotTests : RuntimeGameTests
{
    [UnityTest]
    public IEnumerator Bots_SkipBrokenTargets_AndSmartBotPrioritizesNearestRed()
    {
        var redPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/RedTarget.prefab");
        var greenPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/GreenTarget.prefab");
        var firstRed = Own(Object.Instantiate(redPrefab)).GetComponent<Target>();
        var simple = new SimpleTriggerHappyBot();
        Assert.That(simple.Step(new[] { firstRed }), Is.SameAs(firstRed));
        Assert.That(firstRed.GetComponent<Collider2D>().enabled, Is.False);
        Assert.That(simple.Step(new[] { firstRed }), Is.Null);
        Assert.That(simple.ShotsFired, Is.EqualTo(1), "The shatter animation must not count as another hit.");

        var farRed = Own(Object.Instantiate(redPrefab, new Vector3(4, 0), Quaternion.identity)).GetComponent<Target>();
        var nearRed = Own(Object.Instantiate(redPrefab, new Vector3(1, 0), Quaternion.identity)).GetComponent<Target>();
        var green = Own(Object.Instantiate(greenPrefab, Vector3.zero, Quaternion.identity)).GetComponent<Target>();
        var smart = new SmartRedOnlyBot();
        var targets = new[] { green, farRed, nearRed };
        Assert.That(smart.Step(targets), Is.SameAs(nearRed));
        Assert.That(smart.Step(targets), Is.SameAs(farRed));
        Assert.That(smart.Step(targets), Is.Null);
        Assert.That(smart.RedHits, Is.EqualTo(2));
        Assert.That(smart.GreenHits, Is.Zero);
        yield return null;
    }

    [UnityTest]
    [Timeout(360000)]
    public IEnumerator RealSceneBots_CompareDifficultiesAndBalanceParameters()
    {
        var scenarios = new[] {
            new RangeBotScenario("Easy", MinigameMode.Easy),
            new RangeBotScenario("Medium", MinigameMode.Medium),
            new RangeBotScenario("Hard", MinigameMode.Hard),
            new RangeBotScenario("Medium-LessGreen", MinigameMode.Medium, greenChance: .2f),
            new RangeBotScenario("Medium-MoreGreen", MinigameMode.Medium, greenChance: .4f),
            new RangeBotScenario("Medium-LongerDelay", MinigameMode.Medium, waveDelay: .3f)
        };
        var seeds = new[] { 17, 42, 91 };
        var results = new List<RangeBotRunResult>();
        // WaitForSeconds, Update and the bots all use Unity's scaled clock.
        // Four game seconds per real second shorten the experiment without replacing game logic.
        Time.timeScale = ShootingRangeBotReport.TimeScale;
        ShootingRangeBotReport.Write(results, false);

        foreach (var scenario in scenarios)
        foreach (int seed in seeds)
        foreach (bool smart in new[] { false, true })
        {
            using (var session = new ShootingRangeBotSession(scenario, smart, seed))
            {
                yield return session.Load();
                float deadline = Time.realtimeSinceStartup + 25f;
                while (!session.Finished && Time.realtimeSinceStartup < deadline)
                {
                    session.Step();
                    yield return null;
                }
                Assert.That(session.Finished, Is.True, "The actual round did not end: " + scenario.Name);
                yield return null;
                var result = session.Result;
                Assert.That(result.InitialTime, Is.EqualTo(30f).Within(.01f));
                Assert.That(session.Timer.GetTimeRemaining(), Is.Zero.Within(.01f));
                Assert.That(result.FinalScore, Is.EqualTo(session.Score.GetCurrentScore()));
                Assert.That(result.Shots, Is.EqualTo(result.RedHits + result.GreenHits));
                Assert.That(result.ElapsedGameSeconds + result.PenaltySeconds,
                    Is.EqualTo(result.InitialTime).Within(.8f), "Only actual timer ticks and green penalties should use up the round.");
                Assert.That(Object.FindObjectsByType<Target>(FindObjectsSortMode.None), Is.Empty,
                    "The real timer must stop the spawner and clear its last wave.");
                if (smart) Assert.That(result.GreenHits, Is.Zero);
                results.Add(result);
                ShootingRangeBotReport.Write(results, false);
                Debug.Log("[Real range bots] " + results.Count + "/36 | " + scenario.Name +
                    " | seed " + seed + " | " + result.Bot + " | " + result.FinalScore +
                    "/" + result.RequiredScore + " | green hits " + result.GreenHits);
            }
        }

        var smartRuns = results.Where(r => r.Bot == "SmartRedOnlyBot").ToArray();
        var simpleRuns = results.Where(r => r.Bot == "SimpleTriggerHappyBot").ToArray();
        Assert.That(simpleRuns.Sum(r => r.GreenHits), Is.GreaterThan(0));
        Assert.That(smartRuns.Average(r => r.FinalScore), Is.GreaterThan(simpleRuns.Average(r => r.FinalScore)));
        ShootingRangeBotReport.Write(results, true);
    }
}
