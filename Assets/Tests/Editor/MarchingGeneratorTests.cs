using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Checks generated schedules against the marching rules rather than a fixed random sequence.
public class MarchingGeneratorTests : IsolatedGameTests
{
    private Random.State previousRandom;

    [SetUp]
    public void SaveRandomState() => previousRandom = Random.state;

    [TearDown]
    public void RestoreRandomState() => Random.state = previousRandom;

    private MarchingSequenceGenerator CreateGenerator()
    {
        return GameTestTools.Object("MarchingGeneratorTest", false).AddComponent<MarchingSequenceGenerator>();
    }

    [Test]
    public void RandomRounds_StartLeftNeverRepeatAndLeaveTimeForTheLastPress()
    {
        var generator = CreateGenerator();
        var savedRandom = Random.state;
        try
        {
            for (int seed = 0; seed < 100; seed++)
            {
                Random.InitState(seed);
                var cues = generator.Generate(80, 30);
                Assert.That(cues.Length, Is.GreaterThan(20));
                Assert.That(cues[0].command, Is.EqualTo(MarchingCommand.Left));
                int steps = 0;
                for (int i = 0; i < cues.Length; i++)
                {
                    Assert.That(cues[i].beat * 0.75f, Is.LessThanOrEqualTo(29.65f + 0.001f));
                    if (i > 0)
                    {
                        Assert.That(cues[i].command, Is.Not.EqualTo(cues[i - 1].command));
                        float expectedGap = cues[i - 1].command == MarchingCommand.Stop ? 1.5f : 0.75f;
                        Assert.That((cues[i].beat - cues[i - 1].beat) * 0.75f, Is.EqualTo(expectedGap).Within(0.001f));
                    }
                    if (cues[i].command == MarchingCommand.Stop)
                    {
                        Assert.That(steps, Is.GreaterThanOrEqualTo(2));
                        steps = 0;
                    }
                    else steps++;
                }
            }
        }
        finally { Random.state = savedRandom; }
    }

    [Test]
    public void HighTempo_StillKeepsAnimationsAndDefaultInputWindowsSeparate()
    {
        var generator = CreateGenerator();
        var cues = generator.Generate(240, 30);
        for (int i = 1; i < cues.Length; i++)
            Assert.That((cues[i].beat - cues[i - 1].beat) * 0.25f, Is.GreaterThanOrEqualTo(0.549f));
    }

    [Test]
    public void DisablingStops_ProducesAlternatingSteps()
    {
        var generator = CreateGenerator();
        GameTestTools.Set(generator, "stopChance", 0f);
        var cues = generator.Generate(80, 30);
        CollectionAssert.DoesNotContain(cues.Select(cue => cue.command).ToArray(), MarchingCommand.Stop);
        for (int i = 0; i < cues.Length; i++)
            Assert.That(cues[i].command, Is.EqualTo(i % 2 == 0 ? MarchingCommand.Left : MarchingCommand.Right));
    }

    [Test]
    public void Restart_ReplacesTheSchedule_AndTimerExcludesTheLeadIn()
    {
        var root = GameTestTools.Object("GeneratedSequenceTest", false);
        var generator = root.AddComponent<MarchingSequenceGenerator>();
        var sequence = root.AddComponent<MarchingSequence>();
        GameTestTools.Set(sequence, "generator", generator);
        sequence.RestartExercise();
        var first = sequence.Cues;
        Assert.That(sequence.TimeRemaining, Is.EqualTo(30).Within(0.001));
        GameTestTools.Set(sequence, "startedAt", Time.timeAsDouble - 13);
        Assert.That(sequence.TimeRemaining, Is.EqualTo(20).Within(0.001));
        GameTestTools.Set(sequence, "startedAt", Time.timeAsDouble - 33);
        GameTestTools.Call(sequence, "Update");
        Assert.That(sequence.IsRunning, Is.False);
        Assert.That(sequence.TimeRemaining, Is.Zero);
        sequence.RestartExercise();
        Assert.That(sequence.Cues, Is.Not.SameAs(first));
        Assert.That(sequence.TimeRemaining, Is.EqualTo(30).Within(0.001));
    }
}
