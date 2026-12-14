using System;
using System.Linq;
using NUnit.Framework;

[Category("AdMatai")]
public class WeeklyRunTests
{
    [TestCase(SoldierRank.Turai, 4, 0, 0)]
    [TestCase(SoldierRank.RavTurai, 2, 2, 0)]
    [TestCase(SoldierRank.Samal, 1, 2, 1)]
    [TestCase(SoldierRank.SamalRishon, 0, 2, 2)]
    public void EveryPlan_ContainsAllFourGamesWithTheRanksDifficultyMix(SoldierRank rank, int easy, int medium, int hard)
    {
        for (int seed = 0; seed < 100; seed++)
        {
            var plan = WeeklyAssignmentGenerator.Generate(rank, new Random(seed));
            Assert.That(plan.Select(item => item.Game).Distinct().Count(), Is.EqualTo(4));
            Assert.That(plan.Count(item => item.Mode == MinigameMode.Easy), Is.EqualTo(easy));
            Assert.That(plan.Count(item => item.Mode == MinigameMode.Medium), Is.EqualTo(medium));
            Assert.That(plan.Count(item => item.Mode == MinigameMode.Hard), Is.EqualTo(hard));
        }
    }

    [Test]
    public void DifferentSeeds_ChangeBothGameOrderAndWhichGamesAreHard()
    {
        var plans = Enumerable.Range(0, 100).Select(seed => WeeklyAssignmentGenerator.Generate(SoldierRank.Samal, new Random(seed))).ToArray();
        Assert.That(plans.Select(plan => string.Join(",", plan.Select(item => item.Game))).Distinct().Count(), Is.GreaterThan(1));
        Assert.That(plans.Select(plan => plan.Single(item => item.Mode == MinigameMode.Hard).Game).Distinct().Count(), Is.EqualTo(4));
    }

    [Test]
    public void AllResultCombinations_StopAtTwoFailuresAndPayOnlyEarnedRewards()
    {
        for (int outcome = 0; outcome < 16; outcome++)
        {
            var run = new WeeklyRun(SoldierRank.Turai, new Random(1));
            int wins = 0, losses = 0, played = 0, paid = 0;
            while (played < 4 && losses < 2)
            {
                bool passed = (outcome & (1 << played)) != 0;
                if (passed) wins++; else losses++;
                played++;
                paid += run.CompleteCurrentGame(passed);
            }
            int expected = wins * 10 + (wins == 4 ? 60 : wins == 3 ? 20 : 0);
            Assert.That(run.IsFinished, Is.True);
            Assert.That(run.HasEarnedLeave, Is.EqualTo(wins >= 3));
            Assert.That(run.CompletedGames, Is.EqualTo(played));
            Assert.That(run.ExperienceEarned, Is.EqualTo(expected));
            Assert.That(paid, Is.EqualTo(expected));
            Assert.That(run.CompleteCurrentGame(true), Is.Zero, "A finished week cannot award XP twice.");
        }
    }
}
