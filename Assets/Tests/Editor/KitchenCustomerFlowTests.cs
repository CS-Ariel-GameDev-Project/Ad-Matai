using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Exercises the actual scene, including animation waits, customer rotation and button resets.
public class KitchenCustomerFlowTests : RuntimeGameTests
{
    [UnityTest]
    public IEnumerator Customers_SlideReactAndRotateWithoutAcceptingFoodDuringTravel()
    {
        yield return GameTestTools.LoadKitchen();
        var order = UnityEngine.Object.FindFirstObjectByType<KitchenOrder>();
        var customer = GameObject.Find("Customer").GetComponent<UnityEngine.UI.Image>();
        var rect = customer.rectTransform;
        Vector3 originalScale = rect.localScale;
        var bubble = GameTestTools.Get<GameObject>(UnityEngine.Object.FindFirstObjectByType<KitchenOrderView>(), "thoughtBubble");
        var trail = rect.Find("SpeedLines").GetComponent<CanvasGroup>();
        var buttons = UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None);

        Assert.That(order.IsAcceptingOrders, Is.False);
        Assert.That(order.TryServeFood(KitchenFood.Rice), Is.False);
        yield return Until(() => trail.alpha > 0.01f, "Entry did not show speed lines.");
        Assert.That(bubble.activeSelf, Is.False, "The bubble should wait for the customer.");
        Assert.That(buttons.All(b => !b.interactable), Is.True);
        yield return Until(() => order.IsAcceptingOrders, "Customer never reached the counter.");
        Vector2 counterPosition = rect.anchoredPosition;

        string[] characters = { "a", "b", "c", "d" };
        for (int i = 0; i < characters.Length; i++)
        {
            Assert.That(customer.sprite.name, Is.EqualTo("soldier-" + characters[i] + "-waiting"));
            Assert.That(bubble.activeSelf, Is.True);
            Assert.That(buttons.All(b => b.interactable), Is.True, "Buttons must reset for each customer.");
            Assert.That(order.ServedFoodCount, Is.Zero);
            Assert.That(GameObject.Find("ServingTray").GetComponentsInChildren<UnityEngine.UI.Image>()
                .Where(image => image.name.StartsWith("Served")).All(image => !image.enabled), Is.True);

            var requiredFoods = order.RequiredFoods.ToArray();
            var view = UnityEngine.Object.FindFirstObjectByType<KitchenOrderView>();
            var requestedImages = GameTestTools.Get<UnityEngine.UI.Image[]>(view, "requestedFoodImages");
            Assert.That(requestedImages.Count(image => image.enabled), Is.EqualTo(requiredFoods.Length));
            Assert.That(requestedImages.Where(image => image.enabled).All(image => image.sprite != null), Is.True);
            if (i == 1) Assert.That(requiredFoods.Length, Is.EqualTo(2));
            if (i == 2) Assert.That(requiredFoods.Length, Is.EqualTo(3));

            // Exercise both supported sizes across the next customer transitions.
            var generator = UnityEngine.Object.FindFirstObjectByType<KitchenOrderGenerator>();
            GameTestTools.Set(generator, "minItems", i == 0 ? 2 : 3);
            GameTestTools.Set(generator, "maxItems", i == 0 ? 2 : 3);

            if (i == 1)
            {
                // A real station click should fail the order without serving anything else.
                var wrongFood = ((KitchenFood[])Enum.GetValues(typeof(KitchenFood))).First(food => !requiredFoods.Contains(food));
                GameObject.Find(wrongFood + "Station").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                order.FailOrder();
                Assert.That(customer.sprite.name, Is.EqualTo("soldier-b-sad"));
                Assert.That(order.IsOrderComplete, Is.False);
                Assert.That(order.ServedFoodCount, Is.Zero);
            }
            else
            {
                foreach (var food in requiredFoods.Reverse())
                    Assert.That(order.TryServeFood(food), Is.True);
                var trayImages = GameTestTools.Get<UnityEngine.UI.Image[]>(view, "trayFoodImages");
                for (int slot = 0; slot < trayImages.Length; slot++)
                {
                    Assert.That(trayImages[slot].enabled, Is.EqualTo(slot < requiredFoods.Length));
                    if (slot < requiredFoods.Length)
                        Assert.That(trayImages[slot].sprite, Is.EqualTo(requestedImages[slot].sprite));
                }
                Assert.That(customer.sprite.name, Is.EqualTo("soldier-" + characters[i] + "-happy"));
                Assert.That(order.IsOrderComplete, Is.True);
            }

            Assert.That(bubble.activeSelf, Is.False);
            Assert.That(buttons.All(b => !b.interactable), Is.True);
            Assert.That(order.TryServeFood(KitchenFood.Rice), Is.False);
            Assert.That(Vector2.Distance(rect.anchoredPosition, counterPosition), Is.LessThan(0.01f), "Show the reaction before leaving.");
            yield return Until(() => trail.alpha > 0.01f, "Exit did not show speed lines.");
            Assert.That(rect.anchoredPosition.x, Is.GreaterThan(counterPosition.x));
            yield return Until(() => order.IsAcceptingOrders, "The next customer did not arrive.");
            Assert.That(Vector2.Distance(rect.anchoredPosition, counterPosition), Is.LessThan(0.01f));
            Assert.That(rect.localScale, Is.EqualTo(originalScale));
            Assert.That(trail.gameObject.activeSelf, Is.False);
        }

        Assert.That(customer.sprite.name, Is.EqualTo("soldier-a-waiting"), "Rotation should wrap back to the first soldier.");
    }

    private static IEnumerator Until(Func<bool> condition, string message)
    {
        float deadline = Time.realtimeSinceStartup + 10;
        while (!condition() && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(condition(), Is.True, message);
    }
}
