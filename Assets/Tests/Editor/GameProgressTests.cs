using NUnit.Framework;
using UnityEngine;

// Save and restore the real preference so tests never erase the player's progress.
[Category("AdMatai")]
public class GameProgressTests
{
    private const string ProgressKey = "RangeTutorialCompleted";
    private bool hadSavedValue;
    private int savedValue;

    [SetUp]
    public void SetUp()
    {
        hadSavedValue = PlayerPrefs.HasKey(ProgressKey);
        savedValue = PlayerPrefs.GetInt(ProgressKey, 0);
        PlayerPrefs.DeleteKey(ProgressKey);
    }

    [TearDown]
    public void TearDown()
    {
        if (hadSavedValue)
            PlayerPrefs.SetInt(ProgressKey, savedValue);
        else
            PlayerPrefs.DeleteKey(ProgressKey);

        PlayerPrefs.Save();
    }

    [Test]
    public void NewPlayer_HasNotCompletedTutorial()
    {
        Assert.That(GameProgress.HasCompletedRangeTutorial, Is.False);
    }

    [Test]
    public void CompletingTutorial_UnlocksLaterVisits()
    {
        GameProgress.CompleteRangeTutorial();

        Assert.That(GameProgress.HasCompletedRangeTutorial, Is.True);
        Assert.That(PlayerPrefs.GetInt(ProgressKey), Is.EqualTo(1));
    }

    [Test]
    public void CompletingTwice_KeepsTheSameProgress()
    {
        GameProgress.CompleteRangeTutorial();
        GameProgress.CompleteRangeTutorial();

        Assert.That(GameProgress.HasCompletedRangeTutorial, Is.True);
    }

    [Test]
    public void ResetTutorial_LocksNormalRoundsAgain()
    {
        GameProgress.CompleteRangeTutorial();
        GameProgress.ResetRangeTutorial();

        Assert.That(GameProgress.HasCompletedRangeTutorial, Is.False);
        Assert.That(PlayerPrefs.HasKey(ProgressKey), Is.False);
    }

    [TestCase(-1)]
    [TestCase(0)]
    [TestCase(2)]
    public void UnexpectedSavedValue_DoesNotUnlockTutorial(int value)
    {
        PlayerPrefs.SetInt(ProgressKey, value);

        Assert.That(GameProgress.HasCompletedRangeTutorial, Is.False);
    }
}
