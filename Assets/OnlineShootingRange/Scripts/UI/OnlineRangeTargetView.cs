using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AdMatai.OnlineShootingRange
{
    // Displays one replicated target. Clicking requests a hit; it never awards points locally.
    public class OnlineRangeTargetView : MonoBehaviour, IPointerDownHandler, ICanvasRaycastFilter
    {
        [SerializeField] private OnlineRangeView rangeView;
        [SerializeField] private Image targetImage;
        [SerializeField] private Sprite redSprite;
        [SerializeField] private Sprite greenSprite;
        [SerializeField] private Sprite redBrokenSprite;
        [SerializeField] private Sprite greenBrokenSprite;

        private int targetId;
        private bool wasActive;
        private bool active;
        private bool green;
        private float brokenUntil;

        public void Display(OnlineRangeTargetState state)
        {
            if (targetId != state.Id) brokenUntil = 0f;
            else if (wasActive && !state.Active && state.HitSlot >= 0)
                brokenUntil = Time.unscaledTime + 0.18f;
            targetId = state.Id;
            green = state.Green;
            active = wasActive = state.Active;
            targetImage.rectTransform.anchoredPosition = state.Position;
            targetImage.enabled = active || Time.unscaledTime < brokenUntil;
            targetImage.raycastTarget = active;
            targetImage.sprite = active ? (green ? greenSprite : redSprite) : (green ? greenBrokenSprite : redBrokenSprite);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (active && eventData.button == PointerEventData.InputButton.Left) rangeView.Shoot(targetId);
        }

        // Ignore the transparent corners of the square UI image.
        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (!active) return false;
            var rect = targetImage.rectTransform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPoint, eventCamera, out Vector2 local);
            return new Vector2(local.x / rect.rect.width, local.y / rect.rect.height).sqrMagnitude <= 0.34f * 0.34f;
        }
    }
}
