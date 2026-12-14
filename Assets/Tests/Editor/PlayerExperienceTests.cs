using NUnit.Framework;
using UnityEngine;

// Tests use a temporary component and never touch saved player progress.
[Category("AdMatai")]
public class PlayerExperienceTests
{
    private GameObject player;
    private PlayerExperience experience;

    [SetUp]
    public void SetUp()
    {
        player = new GameObject("ExperienceTestPlayer");
        experience = player.AddComponent<PlayerExperience>();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(player);
    }

    [Test]
    public void NewPlayer_StartsAsTuraiWithAnEmptyBar()
    {
        Assert.That(experience.Rank, Is.EqualTo(SoldierRank.Turai));
        Assert.That(experience.Experience, Is.Zero);
        Assert.That(experience.Progress, Is.Zero);
    }

    [TestCase(SoldierRank.Turai, 40, 0.4f)]
    [TestCase(SoldierRank.RavTurai, 100, 0.5f)]
    [TestCase(SoldierRank.Samal, 225, 0.75f)]
    [TestCase(SoldierRank.SamalRishon, 400, 1f)]
    public void Bar_UsesTheCurrentRanksRequirement(SoldierRank rank, int xp, float fraction)
    {
        experience.SetProgress(rank, xp);
        Assert.That(experience.Progress, Is.EqualTo(fraction).Within(0.001f));
    }

    [Test]
    public void CrossingTheRequirement_PreservesOverflowWithoutPromoting()
    {
        experience.SetProgress(SoldierRank.Turai, 90);
        experience.AddExperience(50);
        Assert.That(experience.Experience, Is.EqualTo(140));
        Assert.That(experience.Progress, Is.EqualTo(1f));
        Assert.That(experience.Rank, Is.EqualTo(SoldierRank.Turai));
    }

    [Test]
    public void NegativeInput_CannotRemoveEarnedExperience()
    {
        experience.SetProgress(SoldierRank.Turai, 40);
        experience.AddExperience(-10);
        Assert.That(experience.Experience, Is.EqualTo(40));
        experience.SetProgress(SoldierRank.Turai, -20);
        Assert.That(experience.Experience, Is.Zero);
    }
}
