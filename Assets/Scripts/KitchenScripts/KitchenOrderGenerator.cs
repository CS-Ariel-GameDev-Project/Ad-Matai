using System;
using System.Collections.Generic;
using UnityEngine;

// Creates orders from all six foods. Difficulty changes the item count,
// while every food remains available at every difficulty.
public class KitchenOrderGenerator : MonoBehaviour
{
    [Header("Items Per Order")]
    // Scene difficulty settings override these defaults when the game starts.
    [SerializeField, Range(1, 3)] private int minItems = 2;
    [SerializeField, Range(1, 3)] private int maxItems = 3;
    private Vector3 itemCountWeights;

    public void ConfigureOrders(int minimum, int maximum, Vector3 weights = default)
    {
        minItems = Mathf.Clamp(minimum, 1, 3);
        maxItems = Mathf.Clamp(maximum, minItems, 3);
        itemCountWeights = weights;
    }

    public KitchenFood[] CreateOrder()
    {
        // Also clamp values loaded from code, and handle a reversed Inspector range.
        int minimum = Mathf.Clamp(minItems, 1, 3);
        int maximum = Mathf.Clamp(maxItems, minimum, 3);
        int itemCount = PickItemCount(minimum, maximum);
        var remainingFoods = new List<KitchenFood>((KitchenFood[])Enum.GetValues(typeof(KitchenFood)));
        var order = new KitchenFood[itemCount];

        for (int i = 0; i < order.Length; i++)
        {
            int foodIndex = UnityEngine.Random.Range(0, remainingFoods.Count);
            order[i] = remainingFoods[foodIndex];
            // Remove each choice so the same food cannot appear twice in one order.
            remainingFoods.RemoveAt(foodIndex);
        }

        return order;
    }

    // A zero-weight profile keeps the uniform draw used by Easy and Hard.
    private int PickItemCount(int minimum, int maximum)
    {
        float total = 0;
        for (int count = minimum; count <= maximum; count++)
            total += Mathf.Max(0, itemCountWeights[count - 1]);
        if (total <= 0) return UnityEngine.Random.Range(minimum, maximum + 1);

        float roll = UnityEngine.Random.Range(0f, total);
        int lastWeightedCount = minimum;
        for (int count = minimum; count <= maximum; count++)
        {
            float weight = itemCountWeights[count - 1];
            if (weight <= 0) continue;
            lastWeightedCount = count;
            if (roll < weight) return count;
            roll -= weight;
        }
        return lastWeightedCount;
    }
}
