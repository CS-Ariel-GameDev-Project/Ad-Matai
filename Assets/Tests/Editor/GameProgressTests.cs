using NUnit.Framework;
using UnityEngine;

// Save and restore the real preference so tests never erase the player's progress.
[Category("AdMatai")]
public class GameProgressTests
{
    private const string ProgressKey = "RangeTutorialCompleted";
    private bool hadSavedValue;
    private int savedValue;
    private bool hadKitchenValue;
    private int kitchenValue;

    [SetUp]
    public void SetUp()
    {
        hadSavedValue = PlayerPrefs.HasKey(ProgressKey);
        savedValue = PlayerPrefs.GetInt(ProgressKey, 0);
        hadKitchenValue = PlayerPrefs.HasKey("KitchenTutorialCompleted");
        kitchenValue = PlayerPrefs.GetInt("KitchenTutorialCompleted", 0);
        PlayerPrefs.DeleteKey(ProgressKey);
        PlayerPrefs.DeleteKey("KitchenTutorialCompleted");
    }

    [TearDown]
    public void TearDown()
    {
        if (hadSavedValue)
            PlayerPrefs.SetInt(ProgressKey, savedValue);
        else
            PlayerPrefs.DeleteKey(ProgressKey);

        if (hadKitchenValue) PlayerPrefs.SetInt("KitchenTutorialCompleted", kitchenValue);
        else PlayerPrefs.DeleteKey("KitchenTutorialCompleted");
        PlayerPrefs.Save();
    }

    [Test]
    public void NewPlayer_HasNotCompletedTutorial()
    {
        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.ShootingRange), Is.False);
    }

    [Test]
    public void CompletingTutorial_UnlocksLaterVisits()
    {
        GameProgress.CompleteTutorial(MinigameId.ShootingRange);

        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.ShootingRange), Is.True);
        Assert.That(PlayerPrefs.GetInt(ProgressKey), Is.EqualTo(1));
    }

    [Test]
    public void CompletingTwice_KeepsTheSameProgress()
    {
        GameProgress.CompleteTutorial(MinigameId.ShootingRange);
        GameProgress.CompleteTutorial(MinigameId.ShootingRange);

        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.ShootingRange), Is.True);
    }

    [Test]
    public void ResetTutorial_LocksNormalRoundsAgain()
    {
        GameProgress.CompleteTutorial(MinigameId.ShootingRange);
        GameProgress.ResetTutorial(MinigameId.ShootingRange);

        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.ShootingRange), Is.False);
        Assert.That(PlayerPrefs.HasKey(ProgressKey), Is.False);
    }

    [TestCase(-1)]
    [TestCase(0)]
    [TestCase(2)]
    public void UnexpectedSavedValue_DoesNotUnlockTutorial(int value)
    {
        PlayerPrefs.SetInt(ProgressKey, value);

        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.ShootingRange), Is.False);
    }

    [Test]
    public void StationTutorials_UnlockAndResetIndependently()
    {
        GameProgress.CompleteTutorial(MinigameId.ShootingRange);
        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.Kitchen), Is.False);
        GameProgress.CompleteTutorial(MinigameId.Kitchen);
        GameProgress.ResetTutorial(MinigameId.ShootingRange);
        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.Kitchen), Is.True);
        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.ShootingRange), Is.False);
    }
}
