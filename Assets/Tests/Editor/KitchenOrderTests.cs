using NUnit.Framework;

// Order rules are checked separately from the scene layout and customer art.
public class KitchenOrderTests : IsolatedGameTests
{
    private KitchenOrder order;

    [SetUp]
    public void CreateOrder()
    {
        order = GameTestTools.Object("KitchenOrder").AddComponent<KitchenOrder>();
        BeginFixedOrder();
    }

    private void BeginFixedOrder()
    {
        // Keep rule tests deterministic; randomness is tested separately.
        order.BeginOrder(new[] { KitchenFood.Rice, KitchenFood.Schnitzel });
    }

    [Test]
    public void NewOrder_StartsEmptyAndIncomplete()
    {
        Assert.That(order.ServedFoodCount, Is.Zero);
        Assert.That(order.IsOrderComplete, Is.False);
    }

    [TestCase(KitchenFood.Rice, KitchenFood.Schnitzel)]
    [TestCase(KitchenFood.Schnitzel, KitchenFood.Rice)]
    public void RequestedFoods_CompleteOrderInEitherOrder(KitchenFood first, KitchenFood second)
    {
        Assert.That(order.TryServeFood(first), Is.True);
        Assert.That(order.IsOrderComplete, Is.False);
        Assert.That(order.TryServeFood(second), Is.True);
        Assert.That(order.ServedFoodCount, Is.EqualTo(2));
        Assert.That(order.IsOrderComplete, Is.True);
    }

    [Test]
    public void DuplicateFood_DoesNotCountAsSecondItem()
    {
        order.TryServeFood(KitchenFood.Rice);
        Assert.That(order.TryServeFood(KitchenFood.Rice), Is.False);
        Assert.That(order.ServedFoodCount, Is.EqualTo(1));
        Assert.That(order.IsOrderComplete, Is.False);
    }

    [TestCase(KitchenFood.MashedPotatoes)]
    [TestCase(KitchenFood.Salad)]
    [TestCase(KitchenFood.GreenBeans)]
    public void UnrequestedFood_ImmediatelyFailsOrder(KitchenFood food)
    {
        Assert.That(order.TryServeFood(food), Is.False);
        Assert.That(order.ServedFoodCount, Is.Zero);
        Assert.That(order.IsAcceptingOrders, Is.False);
        Assert.That(order.IsOrderComplete, Is.False);
        Assert.That(order.TryServeFood(KitchenFood.Rice), Is.False);
    }

    [Test]
    public void WrongFoodAfterCorrectFood_FailsWithoutWaitingForRemainingItems()
    {
        order.TryServeFood(KitchenFood.Rice);
        Assert.That(order.TryServeFood(KitchenFood.Salad), Is.False);
        Assert.That(order.ServedFoodCount, Is.EqualTo(1));
        Assert.That(order.IsAcceptingOrders, Is.False);
        Assert.That(order.IsOrderComplete, Is.False);
        Assert.That(order.TryServeFood(KitchenFood.Schnitzel), Is.False);
    }

    [Test]
    public void CompletedOrder_RejectsFurtherFood()
    {
        order.TryServeFood(KitchenFood.Rice);
        order.TryServeFood(KitchenFood.Schnitzel);
        Assert.That(order.TryServeFood(KitchenFood.Schnitzel), Is.False);
        Assert.That(order.TryServeFood(KitchenFood.Salad), Is.False);
        Assert.That(order.ServedFoodCount, Is.EqualTo(2));
    }

    [Test]
    public void FailedOrder_StopsAcceptingFoodWithoutMarkingSuccess()
    {
        order.TryServeFood(KitchenFood.Rice);
        order.FailOrder();
        Assert.That(order.IsAcceptingOrders, Is.False);
        Assert.That(order.IsOrderComplete, Is.False);
        Assert.That(order.TryServeFood(KitchenFood.Schnitzel), Is.False);
    }

    [Test]
    public void NextOrder_ClearsServedFoodsAndAllowsThemAgain()
    {
        order.TryServeFood(KitchenFood.Rice);
        order.TryServeFood(KitchenFood.Schnitzel);
        BeginFixedOrder();
        Assert.That(order.ServedFoodCount, Is.Zero);
        Assert.That(order.IsOrderComplete, Is.False);
        Assert.That(order.IsAcceptingOrders, Is.True);
        Assert.That(order.TryServeFood(KitchenFood.Rice), Is.True);
    }

    [Test]
    public void RestrictedSelections_IgnoreUnrelatedClicksWithoutFailingOrder()
    {
        order.BeginOrder(new[] { KitchenFood.Rice }, new[] { KitchenFood.Rice });
        Assert.That(order.TryServeFood(KitchenFood.Salad), Is.False);
        Assert.That(order.IsAcceptingOrders, Is.True);
        Assert.That(order.TryServeFood(KitchenFood.Rice), Is.True);
    }

    [Test]
    public void ClosingOrder_DoesNotPublishAFoodResult()
    {
        int results = 0;
        order.Finished += success => results++;
        order.Close();
        Assert.That(order.TryServeFood(KitchenFood.Rice), Is.False);
        Assert.That(results, Is.Zero);
    }
}
