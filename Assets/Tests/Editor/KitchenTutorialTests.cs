using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TestTools;

// Uses the actual kitchen scene, food buttons, customer sprites and lesson panel.
public class KitchenTutorialTests : RuntimeGameTests
{
    [UnityTest]
    public IEnumerator GuidedLessons_WaitForTheRightClicksAndContinueThroughAllThreeSteps()
    {
        yield return GameTestTools.LoadKitchen(KitchenDifficulty.Tutorial);

        var order = UnityEngine.Object.FindFirstObjectByType<KitchenOrder>();
        var round = UnityEngine.Object.FindFirstObjectByType<KitchenRound>();
        var tutorial = UnityEngine.Object.FindFirstObjectByType<KitchenTutorial>();
        var timer = UnityEngine.Object.FindFirstObjectByType<KitchenRoundTimer>();
        var next = GameTestTools.Get<UnityEngine.UI.Button>(tutorial, "continueButton");
        var view = UnityEngine.Object.FindFirstObjectByType<KitchenOrderView>();
        int completionCount = 0;
        GameTestTools.Get<UnityEvent>(tutorial, "onTutorialCompleted").AddListener(() => completionCount++);
        yield return Until(() => order.IsAcceptingOrders, "Single-food lesson did not open.");
        Assert.That(tutorial.Step, Is.EqualTo(KitchenTutorialStep.SingleFood));
        Assert.That(timer.IsRunning, Is.False);
        float unchangedTime = timer.TimeRemaining;
        Assert.That(GameTestTools.Get<GameObject>(tutorial, "roundHud").activeSelf, Is.False);
        Assert.That(GameTestTools.Get<UnityEngine.UI.Image[]>(view, "requestedFoodImages").Count(image => image.enabled), Is.EqualTo(1));
        Assert.That(GameObject.Find("RiceStation").GetComponent<UnityEngine.UI.Button>().interactable, Is.True);
        Assert.That(GameObject.Find("SaladStation").GetComponent<UnityEngine.UI.Button>().interactable, Is.False);

        tutorial.Continue(); // Cannot skip a lesson before its food has been selected.
        Assert.That(order.TryServeFood(KitchenFood.Salad), Is.False);
        Assert.That(order.IsAcceptingOrders, Is.True);
        Click("RiceStation");
        yield return Until(() => next.gameObject.activeSelf, "Success explanation did not offer Continue.");
        Assert.That(round.CustomersServed, Is.EqualTo(1));
        Assert.That(GameObject.Find("Customer").GetComponent<UnityEngine.UI.Image>().sprite.name, Is.EqualTo("soldier-a-happy"));
        yield return new WaitForSeconds(0.8f);
        Assert.That(tutorial.Step, Is.EqualTo(KitchenTutorialStep.SingleFood), "Feedback should wait for the player.");
        next.onClick.Invoke();
        next.onClick.Invoke(); // Repeated clicks must not skip the following lesson.

        yield return Until(() => tutorial.Step == KitchenTutorialStep.WrongFood && order.IsAcceptingOrders, "Wrong-food lesson did not open.");
        Assert.That(order.TryServeFood(KitchenFood.Schnitzel), Is.False, "This demonstration asks for the wrong food deliberately.");
        Assert.That(order.IsAcceptingOrders, Is.True);
        Click("SaladStation");
        yield return Until(() => next.gameObject.activeSelf, "Wrong-food explanation did not offer Continue.");
        Assert.That(round.CustomersServed, Is.EqualTo(1));
        Assert.That(GameObject.Find("Customer").GetComponent<UnityEngine.UI.Image>().sprite.name, Is.EqualTo("soldier-b-sad"));
        next.onClick.Invoke();

        yield return Until(() => tutorial.Step == KitchenTutorialStep.MultipleFoods && order.IsAcceptingOrders, "Multiple-food lesson did not open.");
        Click("SchnitzelStation");
        Assert.That(order.ServedFoodCount, Is.EqualTo(1));
        Assert.That(order.IsOrderComplete, Is.False);
        Assert.That(next.gameObject.activeSelf, Is.False);
        Assert.That(GameTestTools.Get<TMP_Text[]>(tutorial, "instructionLines")[0].text, Is.EqualTo("מעולה, מאכל אחד כבר במגש."));
        Assert.That(order.TryServeFood(KitchenFood.Schnitzel), Is.False);
        Click("RiceStation");
        yield return Until(() => next.gameObject.activeSelf, "Completed meal did not offer Continue.");
        Assert.That(round.CustomersServed, Is.EqualTo(2), "A two-food order still counts as one customer.");
        next.onClick.Invoke();

        yield return Until(() => tutorial.TutorialCompleted, "Tutorial did not complete.");
        Assert.That(tutorial.Step, Is.EqualTo(KitchenTutorialStep.Completed));
        Assert.That(round.IsOver, Is.True);
        Assert.That(order.IsAcceptingOrders, Is.False);
        Assert.That(timer.IsRunning, Is.False);
        Assert.That(timer.TimeRemaining, Is.EqualTo(unchangedTime));
        Assert.That(next.gameObject.activeSelf, Is.False);
        Assert.That(GameTestTools.Get<GameObject>(tutorial, "instructionPanel").activeSelf, Is.True);
        Assert.That(GameObject.Find("KitchenEndPanel"), Is.Null, "Tutorial should not show the scored-round result.");
        Assert.That(completionCount, Is.EqualTo(1));
        tutorial.BeginTutorial();
        Assert.That(completionCount, Is.EqualTo(1));
    }

    private static void Click(string stationName)
    {
        var button = GameObject.Find(stationName).GetComponent<UnityEngine.UI.Button>();
        Assert.That(button.interactable, Is.True, "Lesson button should be available: " + stationName);
        button.onClick.Invoke();
    }

    private static IEnumerator Until(Func<bool> condition, string message)
    {
        float deadline = Time.realtimeSinceStartup + 10;
        while (!condition() && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(condition(), Is.True, message);
    }
}
