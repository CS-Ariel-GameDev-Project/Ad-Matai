using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Checks each editable profile and the score-based pass condition.
public class MarchingDifficultyTests : IsolatedGameTests
{
    [TestCase(MarchingDifficulty.Easy, 80f, 2000, 0.1f, 0.18f, 0.25f)]
    [TestCase(MarchingDifficulty.Medium, 100f, 3000, 0.09f, 0.16f, 0.23f)]
    [TestCase(MarchingDifficulty.Hard, 120f, 4000, 0.08f, 0.14f, 0.2f)]
    public void Profiles_ConfigureTempoGoalAndTiming(MarchingDifficulty difficulty, float bpm, int goal, float excellent, float veryGood, float good)
    {
        GameProgress.CompleteTutorial(MinigameId.Marching);
        var root = GameTestTools.Object("MarchingDifficultyTest", false);
        var sequence = root.AddComponent<MarchingSequence>();
        var judge = root.AddComponent<MarchingTimingJudge>();
        var settings = root.AddComponent<MarchingDifficultySettings>();
        GameTestTools.Set(settings, "sequence", sequence);
        GameTestTools.Set(settings, "judge", judge);
        GameTestTools.Set(settings, "difficulty", difficulty);
        GameTestTools.Call(settings, "Awake");
        Assert.That(GameTestTools.Get<float>(sequence, "beatsPerMinute"), Is.EqualTo(bpm));
        Assert.That(GameTestTools.Get<float>(sequence, "roundSeconds"), Is.EqualTo(30));
        Assert.That(judge.RequiredScore, Is.EqualTo(goal));
        Assert.That(judge.RateTiming(excellent - 0.001f), Is.EqualTo(MarchingRating.Excellent));
        Assert.That(judge.RateTiming(excellent + 0.001f), Is.EqualTo(MarchingRating.VeryGood));
        Assert.That(judge.RateTiming(veryGood + 0.001f), Is.EqualTo(MarchingRating.Good));
        Assert.That(judge.RateTiming(good + 0.001f), Is.EqualTo(MarchingRating.Miss));
    }

    [Test]
    public void ScoreEvents_ReachTheGoalAndResetForANewRound()
    {
        var root = GameTestTools.Object("MarchingScoreTest", false);
        var sequence = root.AddComponent<MarchingSequence>();
        GameTestTools.Set(sequence, "cues", new[] {
            new MarchingCue { command = MarchingCommand.Left, beat = 0 },
            new MarchingCue { command = MarchingCommand.Right, beat = 1 } });
        var judge = root.AddComponent<MarchingTimingJudge>();
        GameTestTools.Set(judge, "sequence", sequence);
        judge.ConfigureGoal(170);
        sequence.RestartExercise();
        GameTestTools.Call(judge, "ResetExercise");
        var scores = new List<int>();
        judge.ScoreChanged += scores.Add;
        GameTestTools.Set(sequence, "startedAt", Time.timeAsDouble - sequence.GetCueTime(0));
        GameTestTools.Call(judge, "OnCommandPressed", MarchingCommand.Left);
        Assert.That(judge.HasPassed, Is.False);
        GameTestTools.Set(sequence, "startedAt", Time.timeAsDouble - sequence.GetCueTime(1) - 0.12);
        GameTestTools.Call(judge, "OnCommandPressed", MarchingCommand.Right);
        Assert.That(judge.Score, Is.EqualTo(170));
        Assert.That(judge.HasPassed, Is.True);
        GameTestTools.Call(judge, "ResetExercise");
        Assert.That(judge.HasPassed, Is.False);
        CollectionAssert.AreEqual(new[] { 100, 170, 0 }, scores);
    }
}
