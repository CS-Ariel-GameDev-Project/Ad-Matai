using System.Collections;
using UnityEngine;

// Controls a full-screen black overlay using its CanvasGroup.
public class ScreenFade : MonoBehaviour
{
    [SerializeField] private CanvasGroup overlay;
    [SerializeField, Min(0.01f)] private float duration = 0.7f;

    // Enable in the base scene to reveal it gradually after loading.
    [SerializeField] private bool fadeInOnStart;

    private void Awake()
    {
        // Start black in scenes that should gradually become visible.
        overlay.alpha = fadeInOnStart ? 1f : 0f;
    }

    private void Start()
    {
        if (fadeInOnStart)
            StartCoroutine(FadeFromBlack());
    }

    // Other scripts can wait until the screen is completely black.
    public IEnumerator FadeToBlack()
    {
        yield return FadeTo(1f);
    }

    // Gradually reveal the scene underneath the overlay.
    public IEnumerator FadeFromBlack()
    {
        yield return FadeTo(0f);
    }

    private IEnumerator FadeTo(float targetAlpha)
    {
        float startingAlpha = overlay.alpha;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            // Keep fading even if gameplay time is paused.
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(elapsed / duration);
            overlay.alpha = Mathf.Lerp(
                startingAlpha, targetAlpha, progress
            );

            yield return null;
        }

        // Finish at the exact requested transparency.
        overlay.alpha = targetAlpha;
    }
}