using UnityEngine;
using UnityEngine.EventSystems;

// Shows the weekly-assignment explanation while the cursor is over the rank HUD.
public class ExperienceHelpTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private GameObject tooltip;

    public void OnPointerEnter(PointerEventData eventData) => tooltip.SetActive(true);
    public void OnPointerExit(PointerEventData eventData) => tooltip.SetActive(false);
    private void OnDisable() => tooltip.SetActive(false);
}
