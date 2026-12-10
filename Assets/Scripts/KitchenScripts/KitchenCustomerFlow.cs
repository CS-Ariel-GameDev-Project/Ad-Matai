using System.Collections;
using UnityEngine;

// Handles arrival, reaction time, departure and rotation between customers.
// Normal play uses a loop; the tutorial calls the same arrival/departure routines.
public class KitchenCustomerFlow : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private KitchenOrder order;
    [SerializeField] private KitchenOrderGenerator generator;
    [SerializeField] private KitchenRound round;
    [SerializeField] private KitchenCustomerMovement movement;
    [SerializeField] private KitchenOrderView orderView;

    [Header("Customer Timing")]
    [SerializeField, Min(0)] private float reactionDuration = 0.65f;
    [SerializeField, Min(0)] private float customerGap = 0.15f;

    private int currentCustomer;
    private bool isStopped;
    private Coroutine servingLoop;

    private void OnEnable()
    {
        isStopped = false;
        if (round != null)
            round.Ended += StopServing;
    }

    private void OnDisable()
    {
        if (round != null)
            round.Ended -= StopServing;
        StopServing();
    }

    public void StartServing()
    {
        if (servingLoop != null || round.IsOver)
            return;
        isStopped = false;
        servingLoop = StartCoroutine(ServeCustomers());
    }

    private IEnumerator ServeCustomers()
    {
        while (!isStopped)
        {
            yield return PresentCustomer(generator.CreateOrder());
            if (isStopped) yield break;
            yield return new WaitUntil(() => order.IsFinished || isStopped);
            if (isStopped) yield break;
            yield return new WaitForSeconds(reactionDuration);
            yield return DismissCustomer();
        }
    }

    public IEnumerator PresentCustomer(KitchenFood[] foods, KitchenFood[] selectableFoods = null)
    {
        if (isStopped) yield break;
        order.Close();
        orderView.PrepareCustomer(currentCustomer);
        yield return movement.Enter();
        // Cancellation can happen while the slide is running.
        if (!isStopped)
            order.BeginOrder(foods, selectableFoods);
    }

    public IEnumerator DismissCustomer()
    {
        if (isStopped) yield break;
        yield return movement.Leave();
        if (isStopped) yield break;
        yield return new WaitForSeconds(customerGap);
        currentCustomer++;
    }

    public void StopServing()
    {
        isStopped = true;
        StopAllCoroutines();
        servingLoop = null;
        if (order != null) order.Close();
        if (movement != null) movement.CancelSlide();
        if (orderView != null) orderView.HideOrder();
    }
}
