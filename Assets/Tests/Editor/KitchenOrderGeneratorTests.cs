using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class KitchenOrderGeneratorTests : IsolatedGameTests
{
    private KitchenOrderGenerator generator;
    private UnityEngine.Random.State previousRandomState;

    [SetUp]
    public void CreateGenerator()
    {
        generator = GameTestTools.Object("Order generator").AddComponent<KitchenOrderGenerator>();
        previousRandomState = UnityEngine.Random.state;
        UnityEngine.Random.InitState(12345);
    }

    [TearDown]
    public void RestoreRandomState()
    {
        UnityEngine.Random.state = previousRandomState;
    }

    [TestCase(1, 1)]
    [TestCase(1, 2)]
    [TestCase(1, 3)]
    [TestCase(2, 2)]
    [TestCase(2, 3)]
    [TestCase(3, 3)]
    public void GeneratedOrders_RespectItemRangeAndContainNoDuplicates(int minimum, int maximum)
    {
        GameTestTools.Set(generator, "minItems", minimum);
        GameTestTools.Set(generator, "maxItems", maximum);
        var seenFoods = new HashSet<KitchenFood>();
        var seenSizes = new HashSet<int>();
        for (int i = 0; i < 100; i++)
        {
            var order = generator.CreateOrder();
            Assert.That(order.Length, Is.InRange(minimum, maximum));
            Assert.That(order.Distinct().Count(), Is.EqualTo(order.Length));
            Assert.That(order.All(food => Enum.IsDefined(typeof(KitchenFood), food)), Is.True);
            seenFoods.UnionWith(order);
            seenSizes.Add(order.Length);
        }

        // Every order-size setting must draw from all six foods.
        Assert.That(seenFoods.Count, Is.EqualTo(6));
        Assert.That(seenSizes.Count, Is.EqualTo(maximum - minimum + 1));
    }

    [TestCase(0, 10, 1, 3)]
    [TestCase(3, 2, 3, 3)]
    public void InvalidSettings_StayWithinTrayCapacity(int minimum, int maximum, int expectedMin, int expectedMax)
    {
        GameTestTools.Set(generator, "minItems", minimum);
        GameTestTools.Set(generator, "maxItems", maximum);
        for (int i = 0; i < 20; i++)
            Assert.That(generator.CreateOrder().Length, Is.InRange(expectedMin, expectedMax));
    }

    [Test]
    public void MediumOrderWeights_ProduceTheRequestedMix()
    {
        generator.ConfigureOrders(1, 3, new Vector3(10, 60, 30));
        int[] counts = new int[4];
        const int sampleSize = 3000;
        for (int i = 0; i < sampleSize; i++)
            counts[generator.CreateOrder().Length]++;

        Assert.That((float)counts[1] / sampleSize, Is.InRange(.07f, .13f));
        Assert.That((float)counts[2] / sampleSize, Is.InRange(.57f, .63f));
        Assert.That((float)counts[3] / sampleSize, Is.InRange(.27f, .33f));
    }
}
