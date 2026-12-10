using System.Collections;
using TMPro;
using UnityEngine;

// Animates a short HUD message without changing the underlying score or timer.
public class FloatingTextFeedback : MonoBehaviour
{
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField, Min(0.1f)] private float duration = 0.7f;
    [SerializeField] private float riseDistance = 35f;

    private Vector2 startingPosition;
    private Coroutine currentEffect;

    private void Awake()
    {
        startingPosition = feedbackText.rectTransform.anchoredPosition;
        feedbackText.enabled = false;
    }

    // A new hit replaces the previous message, so fast hits do not overlap.
    public void Show(string message, Color color)
    {
        if (!isActiveAndEnabled)
            return;
        Hide();
        currentEffect = StartCoroutine(Animate(message, color));
    }

    private IEnumerator Animate(string message, Color color)
    {
        feedbackText.text = message;
        feedbackText.enabled = true;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float progress = Mathf.Clamp01(elapsed / duration);
            feedbackText.rectTransform.anchoredPosition = startingPosition + Vector2.up * riseDistance * progress;
            float pop = Mathf.Sin(Mathf.Clamp01(progress * 3f) * Mathf.PI) * 0.22f;
            feedbackText.rectTransform.localScale = Vector3.one * (1f + pop);
            color.a = 1f - Mathf.InverseLerp(0.55f, 1f, progress);
            feedbackText.color = color;
            elapsed += Time.deltaTime;
            yield return null;
        }
        feedbackText.enabled = false;
        currentEffect = null;
    }

    private void OnDisable() => Hide();

    private void Hide()
    {
        if (currentEffect != null) StopCoroutine(currentEffect);
        currentEffect = null;
        if (feedbackText == null) return;
        feedbackText.enabled = false;
        feedbackText.rectTransform.anchoredPosition = startingPosition;
        feedbackText.rectTransform.localScale = Vector3.one;
    }
}
