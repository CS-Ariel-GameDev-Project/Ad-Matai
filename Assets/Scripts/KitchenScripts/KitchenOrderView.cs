using System.Collections.Generic;
using UnityEngine;

// Updates the customer, thought bubble and personal tray.
// Listens to order events; this component only changes the visuals.
public class KitchenOrderView : MonoBehaviour
{
    [SerializeField] private KitchenOrder order;
    [System.Serializable]
    private class CustomerSprites
    {
        public Sprite waiting;
        public Sprite happy;
        public Sprite sad;
    }

    [System.Serializable]
    private class FoodIcon
    {
        public KitchenFood food;
        public Sprite sprite;
    }

    [Header("Customer")]
    [SerializeField] private UnityEngine.UI.Image customerImage;
    [SerializeField] private CustomerSprites[] customers;

    [Header("Order Display")]
    [SerializeField] private GameObject thoughtBubble;
    // These are display slots; their sprites change with each new order.
    [SerializeField] private UnityEngine.UI.Image[] requestedFoodImages;
    [SerializeField] private UnityEngine.UI.Image[] trayFoodImages;

    [Header("Food Icons")]
    [SerializeField] private FoodIcon[] foodIcons;

    private int currentCustomer;

    private void OnEnable()
    {
        if (order == null) return;
        order.Opened += OnOrderOpened;
        order.FoodServed += ShowServedFood;
        order.Finished += ShowCustomerReaction;
    }

    private void OnDisable()
    {
        if (order == null) return;
        order.Opened -= OnOrderOpened;
        order.FoodServed -= ShowServedFood;
        order.Finished -= ShowCustomerReaction;
    }

    private void OnOrderOpened()
    {
        ShowOrder(order.RequiredFoods);
    }

    public void PrepareCustomer(int customerIndex)
    {
        // Cycle through the existing characters without changing their proportions.
        currentCustomer = customerIndex % customers.Length;
        customerImage.sprite = customers[currentCustomer].waiting;
        thoughtBubble.SetActive(false);

        // Keep the tray visible, but leave its compartments empty at the start.
        foreach (var foodImage in trayFoodImages)
            foodImage.enabled = false;
    }

    public void ShowOrder(IReadOnlyList<KitchenFood> foods)
    {
        for (int i = 0; i < requestedFoodImages.Length; i++)
        {
            var image = requestedFoodImages[i];
            image.enabled = i < foods.Count;
            if (!image.enabled)
                continue;

            image.sprite = GetFoodSprite(foods[i]);
            // Centre two or three icons inside the same bubble.
            var position = image.rectTransform.anchoredPosition;
            position.x = thoughtBubble.GetComponent<RectTransform>().rect.width * 0.5f
                + (i - (foods.Count - 1) * 0.5f) * 205f;
            image.rectTransform.anchoredPosition = position;
        }

        // The order appears only after the customer reaches the counter.
        thoughtBubble.SetActive(true);
    }

    private Sprite GetFoodSprite(KitchenFood food)
    {
        foreach (var icon in foodIcons)
            if (icon.food == food)
                return icon.sprite;

        return null;
    }

    public void ShowServedFood(int foodIndex)
    {
        // Reuse the small order icon rather than the large pile in the food pan.
        var trayImage = trayFoodImages[foodIndex];
        trayImage.sprite = requestedFoodImages[foodIndex].sprite;
        trayImage.enabled = true;
    }

    public void ShowCustomerReaction(bool wasSuccessful)
    {
        var sprites = customers[currentCustomer];
        customerImage.sprite = wasSuccessful ? sprites.happy : sprites.sad;
        thoughtBubble.SetActive(false);
    }

    public void HideOrder()
    {
        thoughtBubble.SetActive(false);
    }
}
