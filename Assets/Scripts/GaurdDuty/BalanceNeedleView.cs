using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class BalanceNeedleView : MonoBehaviour
{
    private const float DefaultArcRadius = 460f;
    private const float DefaultMaxSweepDegrees = 32f;
    private const float DefaultVerticalOffset = -425f;

    [Header("Dependencies")]
    [SerializeField] private ChairBalanceController chairController;

    [Header("Arc Geometry")]
    [SerializeField] private float arcRadius = DefaultArcRadius;
    [SerializeField] private float maxSweepDegrees = DefaultMaxSweepDegrees;
    [SerializeField] private float verticalOffset = DefaultVerticalOffset;

    private RectTransform needleRect;

    private void Awake()
    {
        needleRect = GetComponent<RectTransform>();
    }

    private void OnEnable()
    {
        if (chairController != null)
            chairController.OnNormalizedAngleChanged += UpdateNeedleAlongArc;
    }

    private void OnDisable()
    {
        if (chairController != null)
            chairController.OnNormalizedAngleChanged -= UpdateNeedleAlongArc;
    }

    private void UpdateNeedleAlongArc(float normalizedAngle)
    {
        // Invert sign so leaning right (+angle or -Z) moves pointer clockwise to the right
        float sweepAngleDeg = -normalizedAngle * maxSweepDegrees;
        float sweepAngleRad = sweepAngleDeg * Mathf.Deg2Rad;

        float x = Mathf.Sin(sweepAngleRad) * arcRadius;
        float y = (Mathf.Cos(sweepAngleRad) * arcRadius) + verticalOffset;

        needleRect.anchoredPosition = new Vector2(x, y);
        needleRect.localRotation = Quaternion.Euler(0f, 0f, -sweepAngleDeg);
    }
}