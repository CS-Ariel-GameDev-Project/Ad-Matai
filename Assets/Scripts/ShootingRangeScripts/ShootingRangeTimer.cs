using System;
using UnityEngine;
using TMPro;

// Counts down the round, applies time penalties, and reports the final result.
public class ShootingRangeTimer : MonoBehaviour
{
    // Notify gameplay listeners to clean up before the result is displayed.
    public static event Action OnTimerExpired;
    // Send the final score and required score to the result panel.
    public event Action<int, int> RoundFinished;
    // Reports the actual loss after clamping at zero, including guided lessons.
    public event Action<float> TimeDeducted;
    // Constants declared at class level
    private const float DEFAULT_TIME_REMAINING = 60f;
    private const float DEFAULT_PENALTY_DEDUCTION = 5f;
    private const int DEFAULT_REQUIRED_SCORE = 350;
    private const int SECONDS_PER_MINUTE = 60;
    private const float ZERO_TIME = 0f;

    [Header("Timer Settings")]
    [SerializeField, Min(1f)] private float roundDuration = 30f;
    [SerializeField] private float timeRemaining = DEFAULT_TIME_REMAINING;
    [SerializeField] private float penaltyTimeDeduction = DEFAULT_PENALTY_DEDUCTION;

    [Header("UI Reference")]
    [SerializeField] private TextMeshProUGUI timerText;

    private bool timerIsRunning = false;
    private Color normalTimerColor;
    private bool hasTimerColor;

    private void Awake()
    {
        CacheTimerColor();
    }

    private void CacheTimerColor()
    {
        if (timerText == null)
            timerText = GetComponent<TextMeshProUGUI>();
        if (timerText != null && !hasTimerColor)
        {
            normalTimerColor = timerText.color;
            hasTimerColor = true;
        }
    }

    private void OnEnable()
    {
        TargetEvents.OnPenaltyTargetHit += DeductTime;
    }

    private void OnDisable()
    {
        TargetEvents.OnPenaltyTargetHit -= DeductTime;
    }

    // The start panel controls when this component is first enabled.
    private void Start()
    {
        StartTimer();
    }

    private void Update()
    {
        if (timerText != null)
        {
            bool isUrgent = timerIsRunning && timeRemaining <= 5;
            float scale = isUrgent ? 1f + Mathf.Sin(Time.time * 8f) * 0.05f : 1f;
            timerText.rectTransform.localScale = Vector3.one * scale;
        }
        if (!timerIsRunning) return;

        if (timeRemaining > ZERO_TIME)
        {
            timeRemaining -= Time.deltaTime;
            UpdateDisplay(timeRemaining);
        }
        else
        {
            timeRemaining = ZERO_TIME;
            timerIsRunning = false;
            UpdateDisplay(timeRemaining);
            TriggerTimerExpired();
        }
    }

    // Every round starts with 30 seconds.
    // Difficulty controls the penalty for hitting a green target.
    public void ConfigureRound(float greenTargetPenalty)
    {
        timerIsRunning = false;
        timeRemaining = Mathf.Max(1f, roundDuration);
        penaltyTimeDeduction = Mathf.Max(0f, greenTargetPenalty);

        UpdateDisplay(timeRemaining);
    }
    public void StartTimer()
    {
        timerIsRunning = true;
    }

    public void StopTimer()
    {
        timerIsRunning = false;
    }

    // A penalty can end the round immediately if it uses up the remaining time.
    public void DeductTime()
    {
        float previousTime = timeRemaining;
        timeRemaining = Mathf.Max(ZERO_TIME, timeRemaining - penaltyTimeDeduction);
        UpdateDisplay(timeRemaining);
        if (timeRemaining < previousTime)
            TimeDeducted?.Invoke(previousTime - timeRemaining);

        if (timeRemaining <= ZERO_TIME && timerIsRunning)
        {
            timerIsRunning = false;
            TriggerTimerExpired();
        }
    }

    public float GetTimeRemaining()
    {
        return timeRemaining;
    }

    // Capture the score and goal before notifying cleanup and result listeners.
    private void TriggerTimerExpired()
    {
        Debug.Log("Time's Up!");

        ShootingRangeScore scoreComponent = FindFirstObjectByType<ShootingRangeScore>();
        int finalScore = scoreComponent != null ? scoreComponent.GetCurrentScore() : 0;

        WaveSpawner spawner = FindFirstObjectByType<WaveSpawner>();
        int requiredScore = spawner != null ? spawner.TargetScoreToPass : DEFAULT_REQUIRED_SCORE;

        if (finalScore >= requiredScore)
        {
            Debug.Log($"STAGE PASSED! Final Score: {finalScore} (Required: {requiredScore})");
        }
        else
        {
            Debug.Log($"STAGE FAILED! Final Score: {finalScore} (Required: {requiredScore})");
        }

        OnTimerExpired?.Invoke();
        RoundFinished?.Invoke(finalScore, requiredScore);
    }

    // Use the same clock format and low-time warning as the kitchen.
    private void UpdateDisplay(float timeToDisplay)
    {
        // Difficulty settings can configure this timer before its own Awake runs.
        CacheTimerColor();
        int totalSeconds = Mathf.CeilToInt(Mathf.Max(0f, timeToDisplay));

        if (timerText != null)
        {
            timerText.text = $"{totalSeconds / SECONDS_PER_MINUTE:00}:{totalSeconds % SECONDS_PER_MINUTE:00}";
            timerText.color = timeToDisplay <= 5 ? new Color(0.85f, 0.15f, 0.1f) : normalTimerColor;
        }
    }
}
