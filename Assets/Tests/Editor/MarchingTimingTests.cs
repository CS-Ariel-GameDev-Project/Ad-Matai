using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Checks timing rules and the shared command clock without needing rendered arrows or real input.
public class MarchingTimingTests : IsolatedGameTests
{
    private MarchingSequence sequence;
    private MarchingTimingJudge judge;

    private void CreateExercise()
    {
        var root = GameTestTools.Object("MarchingTest", false);
        sequence = root.AddComponent<MarchingSequence>();
        GameTestTools.Set(sequence, "cues", new[]
        {
            new MarchingCue { command = MarchingCommand.Left, beat = 0 },
            new MarchingCue { command = MarchingCommand.Right, beat = 1 },
            new MarchingCue { command = MarchingCommand.Stop, beat = 2 }
        });
        judge = root.AddComponent<MarchingTimingJudge>();
        GameTestTools.Set(judge, "sequence", sequence);
        sequence.RestartExercise();
        GameTestTools.Call(judge, "ResetExercise");
    }

    private void At(double time) => GameTestTools.Set(sequence, "startedAt", Time.timeAsDouble - time);

    [TestCase(-0.079, MarchingRating.Excellent)]
    [TestCase(0.079, MarchingRating.Excellent)]
    [TestCase(-0.081, MarchingRating.VeryGood)]
    [TestCase(0.149, MarchingRating.VeryGood)]
    [TestCase(-0.151, MarchingRating.Good)]
    [TestCase(0.229, MarchingRating.Good)]
    [TestCase(-0.231, MarchingRating.Miss)]
    [TestCase(0.231, MarchingRating.Miss)]
    public void EarlyAndLatePresses_UseTheSameWindows(double offset, MarchingRating expected)
    {
        CreateExercise();
        Assert.That(judge.RateTiming(offset), Is.EqualTo(expected));
    }

    [Test]
    public void ACommand_CannotBeScoredTwice_AndExtraPressesReduceAccuracy()
    {
        CreateExercise();
        At(sequence.GetCueTime(0));
        var ratings = new List<MarchingRating>();
        judge.Judged += (index, rating) => ratings.Add(rating);
        GameTestTools.Call(judge, "OnCommandPressed", MarchingCommand.Left);
        GameTestTools.Call(judge, "OnCommandPressed", MarchingCommand.Left);
        CollectionAssert.AreEqual(new[] { MarchingRating.Excellent, MarchingRating.Miss }, ratings);
        Assert.That(judge.AccuracyPercent, Is.EqualTo(25).Within(0.01f));
    }

    [Test]
    public void WrongDirection_ConsumesTheNearbyCommandAsAMiss()
    {
        CreateExercise();
        At(sequence.GetCueTime(0));
        GameTestTools.Call(judge, "OnCommandPressed", MarchingCommand.Right);
        Assert.That(judge.IsResolved(0), Is.True);
        Assert.That(judge.AccuracyPercent, Is.Zero);
    }

    [Test]
    public void UnpressedStop_IsMissedOnlyOnce_AndCanBeScoredAfterRestart()
    {
        CreateExercise();
        int stopMisses = 0;
        judge.Judged += (index, rating) => { if (index == 2 && rating == MarchingRating.Miss) stopMisses++; };
        At(sequence.GetCueTime(2) + 0.3);
        GameTestTools.Call(judge, "Update");
        GameTestTools.Call(judge, "Update");
        Assert.That(stopMisses, Is.EqualTo(1));
        GameTestTools.Call(judge, "ResetExercise");
        At(sequence.GetCueTime(2));
        GameTestTools.Call(judge, "OnCommandPressed", MarchingCommand.Stop);
        Assert.That(judge.IsResolved(2), Is.True);
        Assert.That(judge.AccuracyPercent, Is.EqualTo(100f / 3).Within(0.01f));
    }

    [Test]
    public void PressingTooEarly_DoesNotConsumeTheFutureCommand()
    {
        CreateExercise();
        At(sequence.GetCueTime(0) - 0.4);
        GameTestTools.Call(judge, "OnCommandPressed", MarchingCommand.Left);
        Assert.That(judge.IsResolved(0), Is.False);
        At(sequence.GetCueTime(0));
        GameTestTools.Call(judge, "OnCommandPressed", MarchingCommand.Left);
        Assert.That(judge.IsResolved(0), Is.True);
    }

    [Test]
    public void SharedClock_FiresEachCommandOnce_AndCatchesUpAfterASlowFrame()
    {
        CreateExercise();
        var indices = new List<int>();
        sequence.CommandDue += (index, command) => indices.Add(index);
        At(sequence.GetCueTime(0) - 0.01);
        GameTestTools.Call(sequence, "Update");
        Assert.That(indices, Is.Empty);
        At(sequence.GetCueTime(0) + 0.01);
        GameTestTools.Call(sequence, "Update");
        GameTestTools.Call(sequence, "Update");
        At(sequence.GetCueTime(2) + 0.01);
        GameTestTools.Call(sequence, "Update");
        CollectionAssert.AreEqual(new[] { 0, 1, 2 }, indices);
    }
}
