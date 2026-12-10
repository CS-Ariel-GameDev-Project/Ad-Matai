using System;
using System.Collections.Generic;
using UnityEngine;

// Owns one order: requested foods, served foods and allowed selections.
// It does not move customers, update UI or count the round's score.
public class KitchenOrder : MonoBehaviour
{
    private KitchenFood[] requiredFoods = Array.Empty<KitchenFood>();
    private KitchenFood[] allowedFoods;
    private readonly HashSet<KitchenFood> servedFoods = new HashSet<KitchenFood>();

    public IReadOnlyList<KitchenFood> RequiredFoods => requiredFoods;
    public int ServedFoodCount => servedFoods.Count;
    public bool IsAcceptingOrders { get; private set; }
    public bool IsOrderComplete { get; private set; }
    public bool IsFinished { get; private set; }

    public event Action Opened;
    public event Action Changed;
    public event Action<int> FoodServed;
    public event Action<bool> Finished;

    public void BeginOrder(KitchenFood[] foods, KitchenFood[] selectableFoods = null)
    {
        requiredFoods = (KitchenFood[])foods.Clone();
        allowedFoods = selectableFoods;
        servedFoods.Clear();
        IsOrderComplete = false;
        IsFinished = false;
        IsAcceptingOrders = true;
        Opened?.Invoke();
        Changed?.Invoke();
    }

    public bool CanSelectFood(KitchenFood food)
    {
        if (!IsAcceptingOrders || servedFoods.Contains(food))
            return false;

        // A lesson may limit selectable foods. Normal orders allow all stations.
        return allowedFoods == null || Array.IndexOf(allowedFoods, food) >= 0;
    }

    // Returns true only when a new requested food was added.
    public bool TryServeFood(KitchenFood food)
    {
        if (!CanSelectFood(food))
            return false;

        int index = Array.IndexOf(requiredFoods, food);
        if (index < 0)
        {
            FailOrder();
            return false;
        }

        servedFoods.Add(food);
        FoodServed?.Invoke(index);
        if (servedFoods.Count == requiredFoods.Length)
            FinishOrder(true);
        else
            Changed?.Invoke();
        return true;
    }

    public void FailOrder()
    {
        if (IsAcceptingOrders)
            FinishOrder(false);
    }

    private void FinishOrder(bool wasSuccessful)
    {
        IsAcceptingOrders = false;
        IsOrderComplete = wasSuccessful;
        IsFinished = true;
        Changed?.Invoke();
        Finished?.Invoke(wasSuccessful);
    }

    // Closing at round end is a cancellation, not a failed meal or a scored result.
    public void Close()
    {
        if (!IsAcceptingOrders)
            return;
        IsAcceptingOrders = false;
        Changed?.Invoke();
    }
}
