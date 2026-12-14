using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class BasePatrolNpc : MonoBehaviour
{
    private const float DefaultMoveSpeed = 1.4f;
    private const float DefaultStepInterval = 0.22f;
    private const float DefaultPauseDuration = 2.0f;
    private const float WaypointReachDistance = 0.08f;
    private const float DefaultTalkRadius = 2.4f;
    private const int SortingPrecisionMultiplier = 100;
    private const int FramesPerDirection = 3;
    private const int TotalExpectedSprites = 12;

    private enum FacingDirection
    {
        Down = 0,
        Up = 1,
        Left = 2,
        Right = 3
    }

    [Header("Sprite Sheet (12 Sliced Frames: Down, Up, Left, Right)")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] sheetSprites = new Sprite[TotalExpectedSprites];

    [Header("Patrol Route")]
    // Disable patrol for a stationary NPC while keeping its route and conversation.
    [SerializeField] private bool patrolEnabled = true;
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float moveSpeed = DefaultMoveSpeed;
    [SerializeField] private float pauseAtWaypointSeconds = DefaultPauseDuration;
    [SerializeField] private bool loopPatrol = true;

    [Header("Animation & Sorting")]
    // Optional pose used while patrol is disabled, such as sitting on a bench.
    [SerializeField] private Sprite stationarySprite;
    [SerializeField] private float stepFrameSeconds = DefaultStepInterval;
    [SerializeField] private bool sortByYPosition = false;
    [SerializeField] private int sortingOrderOffset = 1;

    [Header("Dialogue Banner (Reuse DialogueCanvas)")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private GameObject dialoguePanelRoot;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private float talkRadius = DefaultTalkRadius;
    [SerializeField]
    private string[] dialogueLines =
    {
        "מה קורה, אחי? גם אותך טחנו בשמירות?",
        "המפקד מחפש אותך ברחבת המסדרים. תזדרז!"
    };

    private static readonly int[] WalkSequence = { 1, 0, 2, 0 };
    private static BasePatrolNpc activeSpeaker;

    private int currentWaypointIndex;
    private int waypointDirection = 1;
    private float pauseTimer;
    private float animTimer;
    private int walkStepIndex;
    private FacingDirection currentFacing = FacingDirection.Down;
    private bool isWalking;
    private bool isTalkingToPlayer;
    private bool wasPlayerInRange;
    private int currentLineIndex;
    private bool conversationFinishedForVisit;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        ApplySpriteFrame(0);
    }

    private void Update()
    {
        isTalkingToPlayer = false;

        if (playerTransform != null)
            UpdatePlayerProximity();

        if (!isTalkingToPlayer)
            UpdateMovement();

        UpdateSpriteAnimation();

        if (sortByYPosition && spriteRenderer != null)
            spriteRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * SortingPrecisionMultiplier) + sortingOrderOffset;
    }

    private void UpdateMovement()
    {
        if (!patrolEnabled || waypoints == null || waypoints.Length == 0)
        {
            isWalking = false;
            return;
        }

        if (pauseTimer > 0f)
        {
            pauseTimer -= Time.deltaTime;
            isWalking = false;
            return;
        }

        Transform target = waypoints[currentWaypointIndex];
        if (target == null)
        {
            isWalking = false;
            return;
        }

        Vector3 delta = target.position - transform.position;
        delta.z = 0f;

        if (delta.sqrMagnitude <= WaypointReachDistance * WaypointReachDistance)
        {
            isWalking = false;
            pauseTimer = pauseAtWaypointSeconds;
            AdvanceWaypoint();
            return;
        }

        isWalking = true;
        Vector3 direction = delta.normalized;
        transform.position += direction * (moveSpeed * Time.deltaTime);
        currentFacing = ResolveFacing(direction);
    }

    private void AdvanceWaypoint()
    {
        if (waypoints.Length <= 1) return;

        if (loopPatrol)
        {
            currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
        }
        else
        {
            if (currentWaypointIndex + waypointDirection >= waypoints.Length || currentWaypointIndex + waypointDirection < 0)
                waypointDirection *= -1;
            currentWaypointIndex += waypointDirection;
        }
    }

    private FacingDirection ResolveFacing(Vector2 direction)
    {
        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
            return direction.x >= 0f ? FacingDirection.Right : FacingDirection.Left;

        return direction.y >= 0f ? FacingDirection.Up : FacingDirection.Down;
    }

    private void UpdateSpriteAnimation()
    {
        if (!isWalking)
        {
            animTimer = 0f;
            walkStepIndex = 0;
            ApplySpriteFrame(0);
            return;
        }

        animTimer += Time.deltaTime;
        if (animTimer >= stepFrameSeconds)
        {
            animTimer = 0f;
            walkStepIndex = (walkStepIndex + 1) % WalkSequence.Length;
        }

        ApplySpriteFrame(WalkSequence[walkStepIndex]);
    }

    private void ApplySpriteFrame(int localFrameOffset)
    {
        if (spriteRenderer == null)
            return;

        if (!patrolEnabled && stationarySprite != null)
        {
            spriteRenderer.sprite = stationarySprite;
            return;
        }

        if (sheetSprites == null || sheetSprites.Length < TotalExpectedSprites)
            return;

        int index = ((int)currentFacing * FramesPerDirection) + localFrameOffset;
        if (index >= 0 && index < sheetSprites.Length && sheetSprites[index] != null)
            spriteRenderer.sprite = sheetSprites[index];
    }

    private void UpdatePlayerProximity()
    {
        Vector2 delta = playerTransform.position - transform.position;
        bool isInRange = delta.sqrMagnitude <= talkRadius * talkRadius;

        if (!isInRange)
        {
            if (wasPlayerInRange)
                EndConversation();

            wasPlayerInRange = false;
            conversationFinishedForVisit = false;
            return;
        }

        if (!wasPlayerInRange && !conversationFinishedForVisit)
            StartConversation();

        wasPlayerInRange = true;

        if (activeSpeaker == this)
        {
            isTalkingToPlayer = true;
            isWalking = false;
            currentFacing = ResolveFacing(delta);
            ApplySpriteFrame(0);

            if (WasMouseClickedThisFrame())
                AdvanceDialogueLine();
        }
    }

    private void StartConversation()
    {
        if (dialoguePanelRoot == null || dialogueText == null || dialogueLines == null || dialogueLines.Length == 0)
            return;

        if (activeSpeaker != null && activeSpeaker != this)
            return;

        activeSpeaker = this;
        currentLineIndex = 0;
        dialogueText.text = dialogueLines[currentLineIndex];
        dialoguePanelRoot.SetActive(true);
    }

    private void AdvanceDialogueLine()
    {
        currentLineIndex++;
        if (currentLineIndex < dialogueLines.Length)
        {
            dialogueText.text = dialogueLines[currentLineIndex];
        }
        else
        {
            conversationFinishedForVisit = true;
            EndConversation();
        }
    }

    private void EndConversation()
    {
        if (activeSpeaker == this)
            activeSpeaker = null;

        if (dialoguePanelRoot != null)
            dialoguePanelRoot.SetActive(false);
    }

    private static bool WasMouseClickedThisFrame()
    {
        if (Mouse.current != null)
            return Mouse.current.leftButton.wasPressedThisFrame;

        return Input.GetMouseButtonDown(0);
    }
}
