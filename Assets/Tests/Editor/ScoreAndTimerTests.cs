using NUnit.Framework;
using TMPro;
using UnityEngine;

public class ShootingRangeScoreTests : IsolatedGameTests
{
    private ShootingRangeScore score;

    [SetUp]
    public void CreateScore()
    {
        score = GameTestTools.Text("Score").gameObject.AddComponent<ShootingRangeScore>();
        GameTestTools.Call(score, "Awake");
        GameTestTools.Call(score, "OnEnable");
        GameTestTools.Call(score, "Start");
    }

    [TearDown]
    public void RemoveScoreListener() { GameTestTools.Call(score, "OnDisable"); }

    [Test]
    public void NewRound_DisplaysZeroScore()
    {
        Assert.That(score.GetCurrentScore(), Is.Zero);
        Assert.That(score.GetComponent<TMP_Text>().text, Is.EqualTo("Score: 0"));
    }

    [Test]
    public void MultipleRedHits_AddConfiguredPointsAndUpdateText()
    {
        GameTestTools.Set(score, "pointsPerRedTarget", 12);
        TargetEvents.TriggerScoreHit();
        TargetEvents.TriggerScoreHit();
        Assert.That(score.GetCurrentScore(), Is.EqualTo(24));
        Assert.That(score.GetComponent<TMP_Text>().text, Is.EqualTo("Score: 24"));
    }

    [Test]
    public void GreenPenalty_NeverMakesScoreNegative()
    {
        TargetEvents.TriggerScoreHit();
        for (int i = 0; i < 10; i++) TargetEvents.TriggerPenaltyHit();
        Assert.That(score.GetCurrentScore(), Is.Zero);
    }

    [Test]
    public void GreenAtZero_LeavesScoreAtZero()
    {
        TargetEvents.TriggerPenaltyHit();
        Assert.That(score.GetCurrentScore(), Is.Zero);
    }

    [Test]
    public void DisabledScore_DoesNotReceiveHits()
    {
        GameTestTools.Call(score, "OnDisable");
        TargetEvents.TriggerScoreHit();
        Assert.That(score.GetCurrentScore(), Is.Zero);
    }
}

public class ShootingRangeTimerTests : IsolatedGameTests
{
    private ShootingRangeTimer timer;
    private TextMeshProUGUI display;

    [SetUp]
    public void CreateTimer()
    {
        display = GameTestTools.Text("TimerText");
        timer = GameTestTools.Object("Timer").AddComponent<ShootingRangeTimer>();
        GameTestTools.Set(timer, "timerText", display);
        GameTestTools.Call(timer, "Awake");
    }

    [Test]
    public void ConfiguredRound_UsesInspectorDuration()
    {
        GameTestTools.Set(timer, "roundDuration", 30f);
        timer.ConfigureRound(2f);
        Assert.That(timer.GetTimeRemaining(), Is.EqualTo(30f));
        Assert.That(display.text, Is.EqualTo("Time: 00:30"));
    }

    [TestCase(0f)]
    [TestCase(-5f)]
    public void InvalidDuration_IsClampedToOneSecond(float duration)
    {
        GameTestTools.Set(timer, "roundDuration", duration);
        timer.ConfigureRound(2f);
        Assert.That(timer.GetTimeRemaining(), Is.EqualTo(1f));
    }

    [Test]
    public void NegativePenalty_DoesNotAddTime()
    {
        timer.ConfigureRound(-10f);
        timer.DeductTime();
        Assert.That(timer.GetTimeRemaining(), Is.EqualTo(30f));
    }

    [Test]
    public void Penalty_UpdatesTimeAndDisplay()
    {
        timer.ConfigureRound(2f);
        timer.DeductTime();
        Assert.That(timer.GetTimeRemaining(), Is.EqualTo(28f));
        Assert.That(display.text, Is.EqualTo("Time: 00:28"));
    }

    [Test]
    public void DemonstrationPenalty_ChangesTimeWithoutEndingRound()
    {
        int finished = 0;
        timer.RoundFinished += (score, goal) => finished++;
        timer.ConfigureRound(100f);
        timer.DeductTime();
        Assert.That(timer.GetTimeRemaining(), Is.Zero);
        Assert.That(finished, Is.Zero, "The stopped demonstration must not open Game Over.");
    }

    [Test]
    public void RunningTimer_ExpiresOnlyOnceAtZero()
    {
        int finished = 0;
        timer.RoundFinished += (score, goal) => finished++;
        timer.ConfigureRound(100f);
        timer.StartTimer();
        timer.DeductTime();
        timer.DeductTime();
        GameTestTools.Call(timer, "Update");
        Assert.That(timer.GetTimeRemaining(), Is.Zero);
        Assert.That(finished, Is.EqualTo(1));
    }

    [Test]
    public void StoppedTimer_DoesNotCountDown()
    {
        timer.ConfigureRound(2f);
        timer.StartTimer();
        timer.StopTimer();
        for (int i = 0; i < 10; i++) GameTestTools.Call(timer, "Update");
        Assert.That(timer.GetTimeRemaining(), Is.EqualTo(30f));
    }

    [TestCase(20, 30)]
    [TestCase(30, 30)]
    [TestCase(40, 30)]
    public void RoundResult_ReportsActualScoreAndConfiguredGoal(int points, int goal)
    {
        var score = GameTestTools.Text("Score").gameObject.AddComponent<ShootingRangeScore>();
        GameTestTools.Call(score, "Awake");
        GameTestTools.Set(score, "currentScore", points);
        var spawner = GameTestTools.Object("Spawner").AddComponent<WaveSpawner>();
        spawner.ConfigureRound(2, 3, .2f, .15f, goal, false);
        int reportedScore = -1, reportedGoal = -1;
        timer.RoundFinished += (s, g) => { reportedScore = s; reportedGoal = g; };
        timer.ConfigureRound(100f);
        timer.StartTimer();
        timer.DeductTime();
        Assert.That(reportedScore, Is.EqualTo(points));
        Assert.That(reportedGoal, Is.EqualTo(goal));
    }

    [Test]
    public void DisabledTimer_UnsubscribesFromPenaltyEvents()
    {
        timer.ConfigureRound(2f);
        GameTestTools.Call(timer, "OnEnable");
        GameTestTools.Call(timer, "OnDisable");
        TargetEvents.TriggerPenaltyHit();
        Assert.That(timer.GetTimeRemaining(), Is.EqualTo(30f));
    }

    [Test]
    public void CountdownAtZero_ReportsExpiryOnlyOnceAcrossFurtherFrames()
    {
        int finished = 0;
        timer.RoundFinished += (score, goal) => finished++;
        timer.ConfigureRound(2);
        GameTestTools.Set(timer, "timeRemaining", 0f);
        timer.StartTimer();
        for (int i = 0; i < 5; i++) GameTestTools.Call(timer, "Update");
        Assert.That(finished, Is.EqualTo(1));
        Assert.That(timer.GetTimeRemaining(), Is.Zero);
        Assert.That(display.text, Is.EqualTo("Time: 00:00"));
    }
}
