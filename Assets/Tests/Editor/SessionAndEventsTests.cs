using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

[Category("AdMatai")]
public class MinigameSessionTests
{
    private MinigameMode mode;
    private Vector2 position;
    private bool hasPosition;
    private bool returning;
    private MinigameId selectedGame;
    private bool hasSelection;

    [SetUp]
    public void SaveSession()
    {
        mode = MinigameSession.Mode;
        position = MinigameSession.BaseReturnPosition;
        hasPosition = MinigameSession.HasBaseReturnPosition;
        returning = MinigameSession.ReturningToBase;
        selectedGame = MinigameSession.SelectedGame;
        hasSelection = MinigameSession.HasSelection;
    }

    [TearDown]
    public void RestoreSession()
    {
        MinigameSession.Mode = mode;
        MinigameSession.ReturningToBase = returning;
        typeof(MinigameSession).GetField("<SelectedGame>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, selectedGame);
        typeof(MinigameSession).GetField("<HasSelection>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, hasSelection);
        typeof(MinigameSession).GetField("<BaseReturnPosition>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, position);
        typeof(MinigameSession).GetField("<HasBaseReturnPosition>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, hasPosition);
    }

    [TestCase(MinigameMode.Tutorial)]
    [TestCase(MinigameMode.Easy)]
    [TestCase(MinigameMode.Medium)]
    [TestCase(MinigameMode.Hard)]
    public void SelectedMode_CanPassBetweenScenes(MinigameMode selected)
    {
        MinigameSession.Mode = selected;
        Assert.That(MinigameSession.Mode, Is.EqualTo(selected));
    }

    [TestCase(0f, 0f)]
    [TestCase(-14.5f, 2.75f)]
    public void ReturnPosition_RemembersZeroAndNegativeCoordinates(float x, float y)
    {
        MinigameSession.RememberBasePosition(new Vector2(x, y));
        Assert.That(MinigameSession.HasBaseReturnPosition, Is.True);
        Assert.That(MinigameSession.BaseReturnPosition, Is.EqualTo(new Vector2(x, y)));
    }

    [Test]
    public void RememberingPosition_DoesNotRequestReturnOrChangeMode()
    {
        MinigameSession.Mode = MinigameMode.Hard;
        MinigameSession.ReturningToBase = false;
        MinigameSession.RememberBasePosition(Vector2.one);
        Assert.That(MinigameSession.Mode, Is.EqualTo(MinigameMode.Hard));
        Assert.That(MinigameSession.ReturningToBase, Is.False);
    }

    [Test]
    public void KitchenSelection_RemembersModeAndExactReturnPosition()
    {
        var position = new Vector2(-17, -0.5f);
        MinigameSession.Select(MinigameId.Kitchen, MinigameMode.Hard, position);
        Assert.That(MinigameSession.SelectedGame, Is.EqualTo(MinigameId.Kitchen));
        Assert.That(MinigameSession.Mode, Is.EqualTo(MinigameMode.Hard));
        Assert.That(MinigameSession.HasSelection, Is.True);
        Assert.That(MinigameSession.BaseReturnPosition, Is.EqualTo(position));
        Assert.That(MinigameSession.ReturningToBase, Is.False);
    }
}

[Category("AdMatai")]
public class TargetEventsTests
{
    [Test]
    public void RedHit_DoesNotPublishGreenHit()
    {
        int red = 0, green = 0;
        Action onRed = () => red++;
        Action onGreen = () => green++;
        TargetEvents.OnScoreTargetHit += onRed;
        TargetEvents.OnPenaltyTargetHit += onGreen;
        try
        {
            TargetEvents.TriggerScoreHit();
            Assert.That(red, Is.EqualTo(1));
            Assert.That(green, Is.Zero);
        }
        finally { TargetEvents.OnScoreTargetHit -= onRed; TargetEvents.OnPenaltyTargetHit -= onGreen; }
    }

    [Test]
    public void GreenHit_DoesNotPublishRedHit()
    {
        int red = 0, green = 0;
        Action onRed = () => red++;
        Action onGreen = () => green++;
        TargetEvents.OnScoreTargetHit += onRed;
        TargetEvents.OnPenaltyTargetHit += onGreen;
        try
        {
            TargetEvents.TriggerPenaltyHit();
            Assert.That(green, Is.EqualTo(1));
            Assert.That(red, Is.Zero);
        }
        finally { TargetEvents.OnScoreTargetHit -= onRed; TargetEvents.OnPenaltyTargetHit -= onGreen; }
    }

    [TestCase(true)]
    [TestCase(false)]
    public void MissEvent_PreservesTargetType(bool isGreen)
    {
        bool? received = null;
        Action<bool> listener = value => received = value;
        TargetEvents.OnTargetMissed += listener;
        try { TargetEvents.TriggerTargetMissed(isGreen); Assert.That(received, Is.EqualTo(isGreen)); }
        finally { TargetEvents.OnTargetMissed -= listener; }
    }

    [Test]
    public void PenaltyEvent_PreservesSeconds()
    {
        float received = -1;
        Action<float> listener = seconds => received = seconds;
        TargetEvents.OnTimePenaltyTriggered += listener;
        try { TargetEvents.TriggerTimePenalty(2.5f); Assert.That(received, Is.EqualTo(2.5f)); }
        finally { TargetEvents.OnTimePenaltyTriggered -= listener; }
    }

    [Test]
    public void RemovedListener_IsNotCalledAgain()
    {
        int count = 0;
        Action listener = () => count++;
        TargetEvents.OnScoreTargetHit += listener;
        TargetEvents.OnScoreTargetHit -= listener;
        TargetEvents.TriggerScoreHit();
        Assert.That(count, Is.Zero);
    }
}
