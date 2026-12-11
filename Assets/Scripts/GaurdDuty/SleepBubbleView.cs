using TMPro;
using UnityEngine;

public class SleepBubbleView : MonoBehaviour
{
    private const float DefaultDangerThreshold = 0.72f;
    private const float BobSpeed = 2.6f;
    private const float BobHeightPixels = 10f;
    private const float PulseSpeed = 3.2f;
    private const float PulseScaleAmount = 0.12f;
    private const float DotCycleSeconds = 0.45f;
    private const float PanicShakeAngle = 8f;
    private const float PanicShakeSpeed = 38f;
    private const float PanicScaleMultiplier = 1.25f;

    private static readonly string[] SleepFrames = { "Zzz.", "Zzz..", "Zzz..." };
    private const string PanicText = "!?";

    [Header("Dependencies")]
    [SerializeField] private ChairBalanceController chairController;
    [SerializeField] private TMP_Text bubbleText;

    [Header("Settings")]
    [SerializeField] private float dangerThreshold = DefaultDangerThreshold;
    [SerializeField] private Color sleepingColor = new Color(1f, 0.92f, 0.55f, 1f);
    [SerializeField] private Color panicColor = new Color(1f, 0.22f, 0.18f, 1f);

    private RectTransform rectTransform;
    private Vector2 baseAnchoredPosition;
    private Vector3 baseScale;
    private bool isPanicking;
    private float dotTimer;
    private int dotIndex;

    private void Awake()
    {
        rectTransform = bubbleText != null ? bubbleText.rectTransform : GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            baseAnchoredPosition = rectTransform.anchoredPosition;
            baseScale = rectTransform.localScale;
        }
    }

    private void OnEnable()
    {
        if (chairController != null)
            chairController.OnNormalizedAngleChanged += HandleAngleChanged;
    }

    private void OnDisable()
    {
        if (chairController != null)
            chairController.OnNormalizedAngleChanged -= HandleAngleChanged;
    }

    private void HandleAngleChanged(float normalizedAngle)
    {
        isPanicking = Mathf.Abs(normalizedAngle) >= dangerThreshold;
    }

    private void Update()
    {
        if (bubbleText == null || rectTransform == null) return;

        if (isPanicking)
        {
            bubbleText.text = PanicText;
            bubbleText.color = panicColor;

            float shakeZ = Mathf.Sin(Time.time * PanicShakeSpeed) * PanicShakeAngle;
            rectTransform.localRotation = Quaternion.Euler(0f, 0f, shakeZ);
            rectTransform.anchoredPosition = baseAnchoredPosition + new Vector2(0f, BobHeightPixels * 0.5f);
            rectTransform.localScale = baseScale * PanicScaleMultiplier;
        }
        else
        {
            dotTimer += Time.deltaTime;
            if (dotTimer >= DotCycleSeconds)
            {
                dotTimer = 0f;
                dotIndex = (dotIndex + 1) % SleepFrames.Length;
            }

            bubbleText.text = SleepFrames[dotIndex];
            bubbleText.color = sleepingColor;

            float bobOffset = Mathf.Sin(Time.time * BobSpeed) * BobHeightPixels;
            float pulse = 1f + (Mathf.Sin(Time.time * PulseSpeed) * PulseScaleAmount);

            rectTransform.localRotation = Quaternion.identity;
            rectTransform.anchoredPosition = baseAnchoredPosition + new Vector2(0f, bobOffset);
            rectTransform.localScale = baseScale * pulse;
        }
    }
}