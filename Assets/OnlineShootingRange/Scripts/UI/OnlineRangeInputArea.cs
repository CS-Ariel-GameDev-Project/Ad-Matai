using UnityEngine;
using UnityEngine.EventSystems;

namespace AdMatai.OnlineShootingRange
{
    // A miss still fires the local soldier, but does not affect anyone's score.
    public class OnlineRangeInputArea : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField] private OnlineRangeView rangeView;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) rangeView.Shoot(0);
        }
    }
}
