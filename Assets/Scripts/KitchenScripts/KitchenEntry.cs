using UnityEngine;

// Routes scene entry only. Each selected mode owns its own sequence afterwards.
public class KitchenEntry : MonoBehaviour
{
    [SerializeField] private KitchenDifficultySettings difficulty;
    [SerializeField] private KitchenCustomerFlow customers;
    [SerializeField] private KitchenTutorial tutorial;

    private void Start()
    {
        if (difficulty.IsTutorial)
            tutorial.BeginTutorial();
        else
            customers.StartServing();
    }
}
