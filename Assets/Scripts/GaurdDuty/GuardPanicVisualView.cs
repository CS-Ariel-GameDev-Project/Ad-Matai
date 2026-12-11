using UnityEngine;

public class GuardPanicVisualView : MonoBehaviour
{
    private const float DefaultDangerThreshold = 0.72f;
    private const float PanicJitterDegrees = 3.5f;
    private const float PanicJitterSpeed = 42f;
    private const float PanicPunchScale = 1.04f;

    [Header("Dependencies")]
    [SerializeField] private ChairBalanceController chairController;
    [SerializeField] private SpriteRenderer soldierRenderer;

    [Header("Sprites (Optional Panic Sprite)")]
    [SerializeField] private Sprite sleepingSprite;
    [SerializeField] private Sprite panicEyesOpenSprite;

    [Header("Settings")]
    [SerializeField] private float dangerThreshold = DefaultDangerThreshold;

    private Vector3 baseLocalScale;
    private Quaternion baseLocalRotation;
    private bool isPanicking;

    private void Awake()
    {
        if (soldierRenderer != null)
        {
            baseLocalScale = soldierRenderer.transform.localScale;
            baseLocalRotation = soldierRenderer.transform.localRotation;
            if (sleepingSprite == null)
                sleepingSprite = soldierRenderer.sprite;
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
        bool shouldPanic = Mathf.Abs(normalizedAngle) >= dangerThreshold;
        if (shouldPanic == isPanicking) return;

        isPanicking = shouldPanic;

        if (soldierRenderer == null) return;

        if (isPanicking)
        {
            if (panicEyesOpenSprite != null)
                soldierRenderer.sprite = panicEyesOpenSprite;
            soldierRenderer.transform.localScale = baseLocalScale * PanicPunchScale;
        }
        else
        {
            if (sleepingSprite != null)
                soldierRenderer.sprite = sleepingSprite;
            soldierRenderer.transform.localScale = baseLocalScale;
            soldierRenderer.transform.localRotation = baseLocalRotation;
        }
    }

    private void Update()
    {
        if (!isPanicking || soldierRenderer == null) return;

        float jitterZ = Mathf.Sin(Time.time * PanicJitterSpeed) * PanicJitterDegrees;
        soldierRenderer.transform.localRotation = baseLocalRotation * Quaternion.Euler(0f, 0f, jitterZ);
    }
}