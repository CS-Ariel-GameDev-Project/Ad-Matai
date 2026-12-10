using NUnit.Framework;

public class KitchenDifficultySettingsTests : IsolatedGameTests
{
    private KitchenDifficultySettings settings;
    private KitchenOrderGenerator generator;
    private KitchenRoundTimer timer;
    private KitchenRound round;

    [SetUp]
    public void CreateSettings()
    {
        var controller = GameTestTools.Object("Kitchen difficulty", false);
        generator = controller.AddComponent<KitchenOrderGenerator>();
        timer = controller.AddComponent<KitchenRoundTimer>();
        round = controller.AddComponent<KitchenRound>();
        settings = controller.AddComponent<KitchenDifficultySettings>();
        GameTestTools.Set(settings, "orderGenerator", generator);
        GameTestTools.Set(settings, "roundTimer", timer);
        GameTestTools.Set(settings, "round", round);
    }

    [TestCase(KitchenDifficulty.Easy, 1, 2, 5)]
    [TestCase(KitchenDifficulty.Medium, 1, 3, 6)]
    [TestCase(KitchenDifficulty.Hard, 2, 3, 8)]
    public void SelectedDifficulty_AppliesItsOwnOrderRangeTimeAndGoal(KitchenDifficulty difficulty, int minimum, int maximum, int goal)
    {
        GameTestTools.Set(settings, "difficulty", difficulty);
        GameTestTools.Call(settings, "Awake");
        Assert.That(GameTestTools.Get<int>(generator, "minItems"), Is.EqualTo(minimum));
        Assert.That(GameTestTools.Get<int>(generator, "maxItems"), Is.EqualTo(maximum));
        Assert.That(timer.TimeRemaining, Is.EqualTo(30));
        Assert.That(timer.IsRunning, Is.False);
        Assert.That(round.RequiredCustomers, Is.EqualTo(goal));
    }

    [Test]
    public void TweakingEasy_DoesNotChangeOtherProfiles()
    {
        var easy = GameTestTools.Get<KitchenDifficultyValues>(settings, "easy");
        easy.minItems = 1;
        easy.maxItems = 1;
        easy.roundDuration = 45;
        easy.requiredCustomers = 7;
        GameTestTools.Call(settings, "Awake");
        Assert.That(timer.TimeRemaining, Is.EqualTo(45));
        Assert.That(round.RequiredCustomers, Is.EqualTo(7));
        Assert.That(GameTestTools.Get<int>(generator, "maxItems"), Is.EqualTo(1));

        GameTestTools.Set(settings, "difficulty", KitchenDifficulty.Medium);
        GameTestTools.Call(settings, "Awake");
        Assert.That(timer.TimeRemaining, Is.EqualTo(30));
        Assert.That(round.RequiredCustomers, Is.EqualTo(6));
        Assert.That(GameTestTools.Get<int>(generator, "maxItems"), Is.EqualTo(3));
        Assert.That(GameTestTools.Get<KitchenDifficultyValues>(settings, "hard").requiredCustomers, Is.EqualTo(8));
    }

    [Test]
    public void TutorialSelection_UsesGuidedModeWithoutStartingTimer()
    {
        GameTestTools.Set(settings, "difficulty", KitchenDifficulty.Tutorial);
        GameTestTools.Call(settings, "Awake");
        Assert.That(settings.IsTutorial, Is.True);
        Assert.That(round.IsTimed, Is.False);
        Assert.That(timer.IsRunning, Is.False);
    }
}
