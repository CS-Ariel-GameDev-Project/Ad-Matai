using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class SleepBubbleView : MonoBehaviour
{
    private const float DefaultDangerThreshold = 0.65f;
    private const string CalmText = "Zzz...";
    private const string DangerText = "!?";

    [SerializeField] private ChairBalanceController chairController;
    [SerializeField] private float dangerThreshold = DefaultDangerThreshold;
    [SerializeField] private Color calmColor = Color.yellow;
    [SerializeField] private Color dangerColor = Color.red;

    private TMP_Text bubbleText;

    private void Awake()
    {
        bubbleText = GetComponent<TMP_Text>();
        bubbleText.text = CalmText;
        bubbleText.color = calmColor;
    }

    private void OnEnable()
    {
        if (chairController != null)
            chairController.OnNormalizedAngleChanged += UpdateBubble;
    }

    private void OnDisable()
    {
        if (chairController != null)
            chairController.OnNormalizedAngleChanged -= UpdateBubble;
    }

    private void UpdateBubble(float normalizedAngle)
    {
        bool isInDanger = Mathf.Abs(normalizedAngle) >= dangerThreshold;
        bubbleText.text = isInDanger ? DangerText : CalmText;
        bubbleText.color = isInDanger ? dangerColor : calmColor;
    }
}