using System;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class ShiftTimer : MonoBehaviour
{
    private const float DefaultShiftDurationSeconds = 30f;
    private const string TimerFormat = "00:{0:00}";

    [SerializeField] private float shiftDurationSeconds = DefaultShiftDurationSeconds;

    public event Action OnShiftCompleted;

    private TMP_Text timerLabel;
    private float remainingTime;
    private bool isRunning;

    private void Awake()
    {
        timerLabel = GetComponent<TMP_Text>();
        remainingTime = shiftDurationSeconds;
        RefreshLabel();
    }

    public void StartTimer()
    {
        remainingTime = shiftDurationSeconds;
        isRunning = true;
        RefreshLabel();
    }

    public void StopTimer()
    {
        isRunning = false;
    }

    public void SetShiftDuration(float seconds)
    {
        shiftDurationSeconds = seconds;
        remainingTime = shiftDurationSeconds;
        RefreshLabel();
    }

    private void Update()
    {
        if (!isRunning) return;

        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            isRunning = false;
            RefreshLabel();
            OnShiftCompleted?.Invoke();
            return;
        }

        RefreshLabel();
    }

    private void RefreshLabel()
    {
        int seconds = Mathf.CeilToInt(remainingTime);
        timerLabel.text = string.Format(TimerFormat, seconds);
    }
}