using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

[Category("AdMatai")]
public class RangeSessionTests
{
    private RangeMode mode;
    private Vector2 position;
    private bool hasPosition;
    private bool returning;

    [SetUp]
    public void SaveSession()
    {
        mode = RangeSession.Mode;
        position = RangeSession.BaseReturnPosition;
        hasPosition = RangeSession.HasBaseReturnPosition;
        returning = RangeSession.ReturningToBase;
    }

    [TearDown]
    public void RestoreSession()
    {
        RangeSession.Mode = mode;
        RangeSession.ReturningToBase = returning;
        typeof(RangeSession).GetField("<BaseReturnPosition>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, position);
        typeof(RangeSession).GetField("<HasBaseReturnPosition>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, hasPosition);
    }

    [TestCase(RangeMode.Tutorial)]
    [TestCase(RangeMode.Easy)]
    [TestCase(RangeMode.Medium)]
    [TestCase(RangeMode.Hard)]
    public void SelectedMode_CanPassBetweenScenes(RangeMode selected)
    {
        RangeSession.Mode = selected;
        Assert.That(RangeSession.Mode, Is.EqualTo(selected));
    }

    [TestCase(0f, 0f)]
    [TestCase(-14.5f, 2.75f)]
    public void ReturnPosition_RemembersZeroAndNegativeCoordinates(float x, float y)
    {
        RangeSession.RememberBasePosition(new Vector2(x, y));
        Assert.That(RangeSession.HasBaseReturnPosition, Is.True);
        Assert.That(RangeSession.BaseReturnPosition, Is.EqualTo(new Vector2(x, y)));
    }

    [Test]
    public void RememberingPosition_DoesNotRequestReturnOrChangeMode()
    {
        RangeSession.Mode = RangeMode.Hard;
        RangeSession.ReturningToBase = false;
        RangeSession.RememberBasePosition(Vector2.one);
        Assert.That(RangeSession.Mode, Is.EqualTo(RangeMode.Hard));
        Assert.That(RangeSession.ReturningToBase, Is.False);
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
