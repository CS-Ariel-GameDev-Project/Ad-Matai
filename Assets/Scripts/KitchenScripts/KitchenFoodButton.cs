using UnityEngine;

// Attach to a food station with a UI Button.
// Sends the selected food to the current order without handling its rules itself.
[RequireComponent(typeof(UnityEngine.UI.Button))]
public class KitchenFoodButton : MonoBehaviour
{
    [SerializeField] private KitchenFood food;
    [SerializeField] private KitchenOrder order;

    private UnityEngine.UI.Button button;

    private void Awake()
    {
        button = GetComponent<UnityEngine.UI.Button>();
    }

    private void OnEnable()
    {
        button.onClick.AddListener(ServeFood);
        if (order != null)
            order.Changed += RefreshButton;
        RefreshButton();
    }

    private void OnDisable()
    {
        // Remove our own listener so re-enabling the station does not add it twice.
        button.onClick.RemoveListener(ServeFood);
        if (order != null)
            order.Changed -= RefreshButton;
    }

    private void ServeFood()
    {
        if (order != null)
            order.TryServeFood(food);
    }

    private void RefreshButton()
    {
        // Lock input during travel and reset served buttons for each new customer.
        button.interactable = order != null && order.CanSelectFood(food);
    }
}
