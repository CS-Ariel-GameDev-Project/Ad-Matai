using System.Collections;
using TMPro;
using UnityEngine;

// Plays a short visual response near the serving tray.
// KitchenRound owns the score; this component only animates the message.
public class KitchenOrderFeedback : MonoBehaviour
{
    [SerializeField] private KitchenOrder order;
    [SerializeField] private KitchenRound round;
    [SerializeField] private TMP_Text feedbackText;

    [Header("Effect Settings")]
    [SerializeField, Min(0.1f)] private float duration = 0.55f;
    [SerializeField] private float riseDistance = 65f;
    [SerializeField] private Color successColor = new Color(0.3f, 0.85f, 0.25f);
    [SerializeField] private Color failureColor = new Color(1f, 0.25f, 0.2f);

    private Vector2 startingPosition;
    private Coroutine currentEffect;

    private void Awake()
    {
        startingPosition = feedbackText.rectTransform.anchoredPosition;
        feedbackText.enabled = false;
    }

    private void OnEnable()
    {
        order.Finished += ShowFeedback;
        round.Ended += HideFeedback;
    }

    private void OnDisable()
    {
        if (order != null) order.Finished -= ShowFeedback;
        if (round != null) round.Ended -= HideFeedback;
        HideFeedback();
    }

    private void ShowFeedback(bool wasSuccessful)
    {
        HideFeedback();
        currentEffect = StartCoroutine(AnimateFeedback(wasSuccessful));
    }

    private IEnumerator AnimateFeedback(bool wasSuccessful)
    {
        feedbackText.text = wasSuccessful ? "+1" : "X";
        Color color = wasSuccessful ? successColor : failureColor;
        feedbackText.color = color;
        feedbackText.enabled = true;
        float elapsed = 0;

        while (elapsed < duration)
        {
            float progress = Mathf.Clamp01(elapsed / duration);
            var position = startingPosition;
            if (wasSuccessful)
                position.y += riseDistance * progress;
            else
                position.x += Mathf.Sin(progress * Mathf.PI * 6) * 10f * (1f - progress);

            feedbackText.rectTransform.anchoredPosition = position;
            // A quick pop settles to normal size, then fades near the end.
            float pop = Mathf.Sin(Mathf.Clamp01(progress * 3) * Mathf.PI) * 0.22f;
            feedbackText.rectTransform.localScale = Vector3.one * (1f + pop);
            color.a = 1f - Mathf.InverseLerp(0.55f, 1f, progress);
            feedbackText.color = color;
            elapsed += Time.deltaTime;
            yield return null;
        }

        feedbackText.enabled = false;
        currentEffect = null;
    }

    private void HideFeedback()
    {
        if (currentEffect != null)
            StopCoroutine(currentEffect);
        currentEffect = null;
        if (feedbackText == null)
            return;
        feedbackText.enabled = false;
        feedbackText.rectTransform.anchoredPosition = startingPosition;
        feedbackText.rectTransform.localScale = Vector3.one;
    }
}
