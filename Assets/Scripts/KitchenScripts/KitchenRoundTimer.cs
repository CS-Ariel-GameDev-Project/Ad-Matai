using System;
using UnityEngine;

// Owns the round clock. Gameplay decides when to start it;
// UI listens for changes instead of handling the countdown itself.
public class KitchenRoundTimer : MonoBehaviour
{
    [SerializeField, Min(1)] private float roundDuration = 30f;

    private float timeRemaining;

    public float TimeRemaining => timeRemaining;
    public bool IsRunning { get; private set; }
    public event Action<float> TimeChanged;
    public event Action Expired;

    private void Awake()
    {
        timeRemaining = Mathf.Max(1f, roundDuration);
    }

    // Difficulty selection supplies the duration before the first customer arrives.
    public void ConfigureRound(float duration)
    {
        roundDuration = Mathf.Max(1f, duration);
        timeRemaining = roundDuration;
        IsRunning = false;
        TimeChanged?.Invoke(timeRemaining);
    }

    public void BeginRound()
    {
        timeRemaining = Mathf.Max(1f, roundDuration);
        IsRunning = true;
        TimeChanged?.Invoke(timeRemaining);
    }

    private void Update()
    {
        if (!IsRunning)
            return;

        timeRemaining = Mathf.Max(0, timeRemaining - Time.deltaTime);
        // Stop first, so listeners cannot trigger the expiry event a second time.
        bool hasExpired = timeRemaining <= 0;
        if (hasExpired)
            IsRunning = false;

        TimeChanged?.Invoke(timeRemaining);
        if (hasExpired)
            Expired?.Invoke();
    }

    public void StopTimer()
    {
        IsRunning = false;
    }
}
