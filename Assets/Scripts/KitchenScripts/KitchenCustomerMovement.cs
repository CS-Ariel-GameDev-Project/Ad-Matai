using System.Collections;
using UnityEngine;

// Moves the whole customer image. The sprite, scale and pose stay unchanged.
// KitchenCustomerFlow waits for these routines before opening the next order.
public class KitchenCustomerMovement : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private RectTransform customer;
    [SerializeField] private CanvasGroup speedLines;

    [Header("Slide Settings")]
    [SerializeField, Min(0)] private float slideDistance = 1800f;
    [SerializeField, Min(0)] private float entryDuration = 0.4f;
    [SerializeField, Min(0)] private float exitDuration = 0.3f;

    private Vector2 waitingPosition;
    private bool slideCancelled;

    private void Awake()
    {
        // Keep the hand-placed position as the destination, then start off-screen.
        waitingPosition = customer.anchoredPosition;
        customer.anchoredPosition = waitingPosition + Vector2.left * slideDistance;
        ClearTrail();
    }

    public IEnumerator Enter()
    {
        yield return Slide(waitingPosition + Vector2.left * slideDistance, waitingPosition, entryDuration, true);
    }

    public IEnumerator Leave()
    {
        yield return Slide(waitingPosition, waitingPosition + Vector2.right * slideDistance, exitDuration, false);
    }

    private IEnumerator Slide(Vector2 from, Vector2 to, float duration, bool isEntering)
    {
        slideCancelled = false;
        customer.anchoredPosition = from;
        speedLines.gameObject.SetActive(true);
        float elapsed = 0;

        while (elapsed < duration && !slideCancelled)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            // Slow down into the counter; accelerate away when leaving.
            float amount = isEntering ? 1f - Mathf.Pow(1f - progress, 3f) : progress * progress;
            customer.anchoredPosition = Vector2.LerpUnclamped(from, to, amount);

            // A short pulse keeps the trail visible only while the customer moves.
            speedLines.alpha = Mathf.Sin(progress * Mathf.PI) * 0.75f;
            yield return null;
        }

        if (!slideCancelled)
            customer.anchoredPosition = to;
        ClearTrail();
    }

    public void CancelSlide()
    {
        slideCancelled = true;
        ClearTrail();
    }

    // Also called when the round ends halfway through a slide.
    public void ClearTrail()
    {
        speedLines.alpha = 0;
        speedLines.gameObject.SetActive(false);
    }
}
