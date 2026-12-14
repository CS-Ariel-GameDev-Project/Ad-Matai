using UnityEngine;

// Changes only the gate artwork. ArrivalController handles when entry is allowed.
public class BaseGateAppearance : MonoBehaviour
{
    [SerializeField] private SpriteRenderer gateRenderer;
    [SerializeField] private Sprite openSprite;
    [SerializeField] private Sprite closedSprite;

    public bool IsClosed { get; private set; }

    public void SetClosed(bool closed)
    {
        IsClosed = closed;
        gateRenderer.sprite = closed ? closedSprite : openSprite;
    }
}
