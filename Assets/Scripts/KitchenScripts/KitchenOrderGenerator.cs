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

    public void ConfigureOrders(int minimum, int maximum)
    {
        minItems = Mathf.Clamp(minimum, 1, 3);
        maxItems = Mathf.Clamp(maximum, minItems, 3);
    }

    public KitchenFood[] CreateOrder()
    {
        // Also clamp values loaded from code, and handle a reversed Inspector range.
        int minimum = Mathf.Clamp(minItems, 1, 3);
        int maximum = Mathf.Clamp(maxItems, minimum, 3);
        int itemCount = UnityEngine.Random.Range(minimum, maximum + 1);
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
}
