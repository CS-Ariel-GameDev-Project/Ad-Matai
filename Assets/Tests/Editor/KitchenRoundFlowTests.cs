using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

public class KitchenRoundFlowTests : RuntimeGameTests
{
    [UnityTest]
    public IEnumerator ExpiryDuringEntry_PreventsTheFirstOrderFromOpening()
    {
        yield return LoadKitchen();
        var round = UnityEngine.Object.FindFirstObjectByType<KitchenRound>();
        var order = UnityEngine.Object.FindFirstObjectByType<KitchenOrder>();
        var timer = UnityEngine.Object.FindFirstObjectByType<KitchenRoundTimer>();
        Assert.That(order.IsAcceptingOrders, Is.False);
        Assert.That(timer.IsRunning, Is.False, "The normal clock waits for arrival.");
        timer.BeginRound();
        GameTestTools.Set(timer, "timeRemaining", 0f);
        yield return Until(() => round.IsOver, "Round did not expire.");
        yield return new WaitForSeconds(0.6f);
        Assert.That(order.IsAcceptingOrders, Is.False);
        Assert.That(timer.IsRunning, Is.False);
        Assert.That(order.TryServeFood(KitchenFood.Rice), Is.False);
        Assert.That(GameObject.Find("KitchenEndPanel"), Is.Not.Null);
    }

    [UnityTest]
    public IEnumerator FeedbackScoreExpiryAndReplay_WorkAcrossRealCustomerTransitions()
    {
        yield return LoadKitchen();
        var round = UnityEngine.Object.FindFirstObjectByType<KitchenRound>();
        var order = UnityEngine.Object.FindFirstObjectByType<KitchenOrder>();
        var timer = UnityEngine.Object.FindFirstObjectByType<KitchenRoundTimer>();
        var feedback = UnityEngine.Object.FindFirstObjectByType<KitchenOrderFeedback>();
        var feedbackText = GameTestTools.Get<TMP_Text>(feedback, "feedbackText");
        yield return Until(() => order.IsAcceptingOrders, "First customer did not arrive.");
        Assert.That(timer.IsRunning, Is.True);

        var required = order.RequiredFoods.ToArray();
        var wrongFood = ((KitchenFood[])Enum.GetValues(typeof(KitchenFood))).First(food => !required.Contains(food));
        GameObject.Find(wrongFood + "Station").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        Assert.That(feedbackText.enabled, Is.True);
        Assert.That(feedbackText.text, Is.EqualTo("X"));
        Assert.That(feedbackText.color.r, Is.GreaterThan(feedbackText.color.g));
        Assert.That(round.CustomersServed, Is.Zero);

        yield return Until(() => order.IsAcceptingOrders, "Next customer did not arrive.");
        required = order.RequiredFoods.ToArray();
        foreach (var food in required) order.TryServeFood(food);
        Assert.That(round.CustomersServed, Is.EqualTo(1));
        Assert.That(feedbackText.text, Is.EqualTo("+1"));
        Assert.That(feedbackText.color.g, Is.GreaterThan(feedbackText.color.r));
        Assert.That(GameObject.Find("ServedCountText").GetComponent<TMP_Text>().text, Is.EqualTo($"1 / {round.RequiredCustomers}"));
        order.TryServeFood(required[0]);
        Assert.That(round.CustomersServed, Is.EqualTo(1), "A repeated click cannot score twice.");

        var customer = GameObject.Find("Customer").GetComponent<RectTransform>();
        float counterX = customer.anchoredPosition.x;
        yield return Until(() => customer.anchoredPosition.x > counterX + 100, "Customer never began leaving.");
        GameTestTools.Set(timer, "timeRemaining", 0f);
        yield return Until(() => round.IsOver, "Round did not end during exit.");
        Vector2 stoppedPosition = customer.anchoredPosition;
        Assert.That(feedbackText.enabled, Is.False);
        Assert.That(customer.Find("SpeedLines").gameObject.activeSelf, Is.False);
        Assert.That(GameObject.Find("TimerText").GetComponent<TMP_Text>().text, Is.EqualTo("00:00"));
        Assert.That(GameObject.Find("FinalCountText").GetComponent<TMP_Text>().text, Is.EqualTo($"1 / {round.RequiredCustomers}"));
        Assert.That(GameObject.Find("ResultTitle").GetComponent<TMP_Text>().text, Is.EqualTo("לא הגעת ליעד"));
        Assert.That(UnityEngine.Object.FindObjectsByType<KitchenFoodButton>(FindObjectsSortMode.None)
            .All(button => !button.GetComponent<UnityEngine.UI.Button>().interactable), Is.True);
        yield return new WaitForSeconds(1.6f);
        Assert.That(Vector2.Distance(customer.anchoredPosition, stoppedPosition), Is.LessThan(0.01f));
        Assert.That(order.IsAcceptingOrders, Is.False);
        Assert.That(round.CustomersServed, Is.EqualTo(1));

        // Use the same button the player sees, then wait for a clean scene reload.
        GameObject.Find("PlayAgainButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        yield return Until(() =>
        {
            var next = UnityEngine.Object.FindFirstObjectByType<KitchenRound>();
            return next != null && next != round && UnityEngine.Object.FindFirstObjectByType<KitchenOrder>().IsAcceptingOrders;
        }, "Play Again did not start a new round.");
        var restarted = UnityEngine.Object.FindFirstObjectByType<KitchenRound>();
        Assert.That(restarted.CustomersServed, Is.Zero);
        Assert.That(restarted.IsOver, Is.False);
        Assert.That(restarted.GetComponent<KitchenRoundTimer>().TimeRemaining, Is.InRange(29f, 30f));
        Assert.That(GameObject.Find("KitchenEndPanel"), Is.Null);
    }

    [UnityTest]
    public IEnumerator ReachingGoal_ShowsSuccessWhenTimeExpires()
    {
        yield return LoadKitchen();
        var round = UnityEngine.Object.FindFirstObjectByType<KitchenRound>();
        var order = UnityEngine.Object.FindFirstObjectByType<KitchenOrder>();
        yield return Until(() => order.IsAcceptingOrders, "Customer did not arrive.");
        round.ConfigureRound(1, true);
        foreach (var food in order.RequiredFoods.ToArray())
            order.TryServeFood(food);
        Assert.That(round.HasReachedGoal, Is.True);
        Assert.That(round.IsOver, Is.False, "Reaching the goal should not end the clock early.");
        GameTestTools.Set(UnityEngine.Object.FindFirstObjectByType<KitchenRoundTimer>(), "timeRemaining", 0f);
        yield return Until(() => round.IsOver, "Round did not end.");
        Assert.That(GameObject.Find("ResultTitle").GetComponent<TMP_Text>().text, Is.EqualTo("השלב הושלם!"));
        Assert.That(GameObject.Find("FinalCountText").GetComponent<TMP_Text>().text, Is.EqualTo("1 / 1"));
    }

    private static IEnumerator LoadKitchen()
    {
        yield return GameTestTools.LoadKitchen();
    }

    private static IEnumerator Until(Func<bool> condition, string message)
    {
        float deadline = Time.realtimeSinceStartup + 10;
        while (!condition() && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(condition(), Is.True, message);
    }
}
