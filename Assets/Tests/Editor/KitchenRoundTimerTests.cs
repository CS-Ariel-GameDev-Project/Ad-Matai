using NUnit.Framework;

public class KitchenRoundTimerTests : IsolatedGameTests
{
    private KitchenRoundTimer timer;

    [SetUp]
    public void CreateTimer()
    {
        timer = GameTestTools.Object("Kitchen timer").AddComponent<KitchenRoundTimer>();
        GameTestTools.Call(timer, "Awake");
    }

    [Test]
    public void BeginRound_StartsAtThirtyAndPublishesTime()
    {
        float displayed = -1;
        timer.TimeChanged += value => displayed = value;
        timer.BeginRound();
        Assert.That(timer.TimeRemaining, Is.EqualTo(30));
        Assert.That(displayed, Is.EqualTo(30));
        Assert.That(timer.IsRunning, Is.True);
    }

    [Test]
    public void Expiry_ClampsAtZeroAndFiresOnlyOnce()
    {
        int expiryCount = 0;
        timer.Expired += () => expiryCount++;
        timer.BeginRound();
        GameTestTools.Set(timer, "timeRemaining", -1f);
        GameTestTools.Call(timer, "Update");
        GameTestTools.Call(timer, "Update");
        Assert.That(timer.TimeRemaining, Is.Zero);
        Assert.That(timer.IsRunning, Is.False);
        Assert.That(expiryCount, Is.EqualTo(1));
    }

    [Test]
    public void StoppedTimer_DoesNotExpireOrChangeTime()
    {
        int expiryCount = 0;
        timer.Expired += () => expiryCount++;
        timer.BeginRound();
        timer.StopTimer();
        GameTestTools.Call(timer, "Update");
        Assert.That(timer.TimeRemaining, Is.EqualTo(30));
        Assert.That(expiryCount, Is.Zero);
    }
}
