using NUnit.Framework;

// Round progress is tested against order events, without UI or customer movement.
public class KitchenRoundTests : IsolatedGameTests
{
    private KitchenOrder order;
    private KitchenRound round;
    private KitchenRoundTimer timer;

    [SetUp]
    public void CreateRound()
    {
        var go = GameTestTools.Object("Round test", false);
        order = go.AddComponent<KitchenOrder>();
        timer = go.AddComponent<KitchenRoundTimer>();
        round = go.AddComponent<KitchenRound>();
        GameTestTools.Set(round, "order", order);
        GameTestTools.Set(round, "timer", timer);
        GameTestTools.Call(timer, "Awake");
        GameTestTools.Call(round, "OnEnable");
    }

    [TearDown]
    public void RemoveRoundListeners()
    {
        GameTestTools.Call(round, "OnDisable");
    }

    private void BeginOrder()
    {
        order.BeginOrder(new[] { KitchenFood.Rice, KitchenFood.Schnitzel });
    }

    private void ServeMeal()
    {
        order.TryServeFood(KitchenFood.Rice);
        order.TryServeFood(KitchenFood.Schnitzel);
    }

    [Test]
    public void SuccessfulOrders_CountOnceAndFailuresDoNotDeduct()
    {
        BeginOrder();
        ServeMeal();
        order.TryServeFood(KitchenFood.Schnitzel);
        Assert.That(round.CustomersServed, Is.EqualTo(1));
        BeginOrder();
        order.TryServeFood(KitchenFood.Salad);
        Assert.That(round.CustomersServed, Is.EqualTo(1));
    }

    [Test]
    public void EndRound_FiresOnceAndClosesTheCurrentOrder()
    {
        BeginOrder();
        int endCount = 0;
        round.Ended += () => endCount++;
        round.EndRound();
        round.EndRound();
        Assert.That(endCount, Is.EqualTo(1));
        Assert.That(round.IsOver, Is.True);
        Assert.That(order.IsAcceptingOrders, Is.False);
        Assert.That(order.TryServeFood(KitchenFood.Rice), Is.False);
        Assert.That(timer.IsRunning, Is.False);
    }

    [TestCase(4, false)]
    [TestCase(5, true)]
    public void RoundResult_UsesTheConfiguredCustomerGoal(int customers, bool success)
    {
        round.ConfigureRound(5, true);
        for (int i = 0; i < customers; i++)
        {
            BeginOrder();
            ServeMeal();
        }
        round.EndRound();
        Assert.That(round.HasReachedGoal, Is.EqualTo(success));
    }

    [Test]
    public void Clock_StartsOnFirstOrderAndDoesNotResetForTheNextCustomer()
    {
        Assert.That(timer.IsRunning, Is.False);
        BeginOrder();
        Assert.That(timer.IsRunning, Is.True);
        GameTestTools.Set(timer, "timeRemaining", 11f);
        BeginOrder();
        Assert.That(timer.TimeRemaining, Is.EqualTo(11));
    }

    [Test]
    public void UntimedRound_CountsDemonstratedSuccessWithoutStartingClock()
    {
        round.ConfigureRound(1, false);
        BeginOrder();
        ServeMeal();
        Assert.That(timer.IsRunning, Is.False);
        Assert.That(round.CustomersServed, Is.EqualTo(1));
    }
}
