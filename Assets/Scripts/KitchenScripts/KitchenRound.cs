using System;
using UnityEngine;

// Owns round progress: served-customer count, goal and round completion.
// It observes order results and the clock without controlling customer movement or UI.
public class KitchenRound : MonoBehaviour
{
    [SerializeField] private KitchenOrder order;
    [SerializeField] private KitchenRoundTimer timer;
    private bool clockStarted;

    public int CustomersServed { get; private set; }
    public int RequiredCustomers { get; private set; } = 5;
    public bool HasReachedGoal => CustomersServed >= RequiredCustomers;
    public bool IsOver { get; private set; }
    public bool IsTimed { get; private set; } = true;

    public event Action<int> ScoreChanged;
    public event Action Ended;

    public void ConfigureRound(int requiredCustomers, bool useTimer)
    {
        RequiredCustomers = Mathf.Max(1, requiredCustomers);
        IsTimed = useTimer;
    }

    private void OnEnable()
    {
        if (order != null)
        {
            order.Opened += OnOrderOpened;
            order.Finished += OnOrderFinished;
        }
        if (timer != null)
            timer.Expired += EndRound;
    }

    private void OnDisable()
    {
        if (order != null)
        {
            order.Opened -= OnOrderOpened;
            order.Finished -= OnOrderFinished;
        }
        if (timer != null)
            timer.Expired -= EndRound;
    }

    private void OnOrderOpened()
    {
        if (IsOver || clockStarted || !IsTimed)
            return;
        // Start once, when the first customer is ready, not while entering.
        clockStarted = true;
        if (timer != null)
            timer.BeginRound();
    }

    private void OnOrderFinished(bool wasSuccessful)
    {
        if (IsOver || !wasSuccessful)
            return;
        CustomersServed++;
        ScoreChanged?.Invoke(CustomersServed);
    }

    public void EndRound()
    {
        if (IsOver)
            return;
        IsOver = true;
        if (order != null)
            order.Close();
        if (timer != null)
            timer.StopTimer();
        Ended?.Invoke();
    }
}
