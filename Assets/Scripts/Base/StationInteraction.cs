using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

// Attach to the shooting range's InteractPoint.
public class StationInteraction : MonoBehaviour
{
    [SerializeField] private GameObject interactionPrompt;

    // The tutorial or difficulty menu will be connected here later.
    [SerializeField] private UnityEvent onInteract = new UnityEvent();

    private PlayerMovement nearbyPlayer;
    private InputAction interactAction;

    private void Awake()
    {
        // Create a button action for the E key.
        interactAction = new InputAction(
            name: "Interact",
            type: InputActionType.Button,
            binding: "<Keyboard>/e"
        );

        interactionPrompt.SetActive(false);
    }

    private void OnEnable()
    {
        interactAction.Enable();
    }

    private void OnDisable()
    {
        interactAction.Disable();

        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);
    }

    private void OnDestroy()
    {
        interactAction.Dispose();
    }

    private void Update()
    {
        // Hide the prompt during cutscenes and conversations.
        bool canInteract =
            nearbyPlayer != null && nearbyPlayer.isActiveAndEnabled;

        if (interactionPrompt.activeSelf != canInteract)
            interactionPrompt.SetActive(canInteract);

        if (canInteract && interactAction.WasPressedThisFrame())
            Interact();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Ignore objects that are not the player.
        PlayerMovement candidate =
            other.GetComponentInParent<PlayerMovement>();

        if (candidate != null)
            nearbyPlayer = candidate;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        PlayerMovement candidate =
            other.GetComponentInParent<PlayerMovement>();

        if (candidate != null && candidate == nearbyPlayer)
            nearbyPlayer = null;
    }

    // Can also be called by a mobile interaction button later.
    public void Interact()
    {
        if (nearbyPlayer == null || !nearbyPlayer.isActiveAndEnabled)
            return;

        onInteract.Invoke();
    }
}