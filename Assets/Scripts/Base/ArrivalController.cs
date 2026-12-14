using System.Collections;
using System.Linq;
using UnityEngine;

// Plays the arrival sequence inside the base map.
public class ArrivalController : MonoBehaviour
{
    [Header("Characters")]
    [SerializeField] private PlayerMovement player;
    [SerializeField] private Transform bus;

    [Header("Arrival Positions")]
    [SerializeField] private Transform arrivalStart;
    [SerializeField] private Transform busExitPoint;
    [SerializeField] private Transform[] playerWaypoints;
    [Header("Gate")]
    [SerializeField] private GameObject gateBlocker;
    [SerializeField] private BaseGateAppearance gateAppearance;
    [SerializeField, Min(0)] private int closeGateAfterWaypoint = 1;
    [Header("Dialogue")]
    [SerializeField] private CommanderDialogue commanderDialogue;

    [Header("Return From Minigames")]
    [UnityEngine.Serialization.FormerlySerializedAs("rangeReturnPoint")]
    [SerializeField] private Transform defaultReturnPoint;

    [Header("Timing and Movement")]
    [SerializeField, Min(0f)] private float departureDelay = 1f;
    [SerializeField, Min(0.1f)] private float busSpeed = 9f;
    [SerializeField, Min(0.1f)] private float walkSpeed = 3f;
    [SerializeField, Min(0f)] private float walkingDelay = 0.35f;

    private Rigidbody2D playerBody;
    private Animator playerAnimator;

    // Remember the arrival when switching scenes during this play session.
    private static bool arrivalCompleted;

    // Reset the session flag when starting the game in the Editor or a build.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        ResetForNewGame();
    }

    public static void ResetForNewGame() => arrivalCompleted = false;

    private IEnumerator Start()
    {
        bool returningFromHome = WeeklyGameSequence.ConsumeHomeReturn();
        // A return from training places the soldier near the visited station,
        // without replaying the bus or the commander's introduction.
        if (MinigameSession.ReturningToBase && !returningFromHome)
        {
            SetGateClosed(true);
            bus.gameObject.SetActive(false);

            playerBody = player.GetComponent<Rigidbody2D>();
            var station = FindObjectsByType<MinigameStation>(FindObjectsSortMode.None)
                .FirstOrDefault(candidate => candidate.Game == MinigameSession.SelectedGame);
            playerBody.position = MinigameSession.HasBaseReturnPosition
                ? MinigameSession.BaseReturnPosition
                : station != null ? (Vector2)station.transform.position : (Vector2)defaultReturnPoint.position;
            playerBody.linearVelocity = Vector2.zero;

            playerAnimator = player.GetComponent<Animator>();
            playerAnimator.SetBool("IsMoving", false);
            playerAnimator.SetInteger("Direction", 0);

            arrivalCompleted = true;
            MinigameSession.ReturningToBase = false;
            player.enabled = true;
            if (WeeklyGameSequence.ConsumeFailedReturn())
                commanderDialogue.BeginDialogue(new[] {
                    "הפעם לא הצלחת, חייל.",
                    "אפשר להתאמן בתחנות או לחזור אליי לניסיון נוסף." });
            yield break;
        }

        // Returning from a minigame should not replay the arrival.
        // Keep the exit blocked when returning from a minigame.
        if (arrivalCompleted && !returningFromHome)
        {
            SetGateClosed(true);
            bus.gameObject.SetActive(false);
            yield break;
        }

        // Allow the soldier to enter during the arrival sequence.
        SetGateClosed(false);
        bus.gameObject.SetActive(true);
        MinigameSession.ReturningToBase = false;

        playerBody = player.GetComponent<Rigidbody2D>();
        playerAnimator = player.GetComponent<Animator>();

        // Temporarily disable keyboard control.
        // PlayerMovement.OnDisable also stops its current movement.
        player.enabled = false;

        // Place the soldier behind the parked bus.
        playerBody.position = arrivalStart.position;
        playerBody.linearVelocity = Vector2.zero;
        playerAnimator.SetBool("IsMoving", false);
        playerAnimator.SetInteger("Direction", 0);

        yield return new WaitForSeconds(departureDelay);

        // The bus moves away while the soldier remains at the station.
        while (Vector3.Distance(
            bus.position, busExitPoint.position) > 0.01f)
        {
            bus.position = Vector3.MoveTowards(
                bus.position,
                busExitPoint.position,
                busSpeed * Time.deltaTime
            );

            yield return null;
        }

        // Hide the bus once it has left the map.
        bus.gameObject.SetActive(false);

        yield return new WaitForSeconds(walkingDelay);

        // Follow the route in the same order as the Inspector list.
        for (int i = 0; i < playerWaypoints.Length; i++)
        {
            yield return WalkTo(playerWaypoints[i].position);
            if (i >= closeGateAfterWaypoint) SetGateClosed(true);
        }

        playerBody.linearVelocity = Vector2.zero;
        playerAnimator.SetBool("IsMoving", false);

        // Block the exit after the soldier has entered the base.
        SetGateClosed(true);
        arrivalCompleted = true;

        // Begin the conversation while player movement remains disabled.
        // CommanderDialogue restores control after the final line.
        if (returningFromHome)
            commanderDialogue.BeginDialogue(new[] { "מקווה שנהנית בסופ״ש.", "עוד שבוע מוצלח לפנינו." });
        else if (PlayerProgressStore.NeedsIntroduction)
        {
            PlayerProgressStore.MarkIntroductionSeen();
            commanderDialogue.BeginDialogue();
        }
        else if (!GameProgress.HasCompletedAllTutorials)
            commanderDialogue.BeginDialogue(new[] { "נשארו לך עוד הדרכות להשלים.", "תעבור בתחנות, ואז תחזור אליי." });
        else
            commanderDialogue.BeginDialogue(new[] { "טוב שחזרת לבסיס, חייל.", "כשתהיה מוכן למשימות השבוע, תיגש אליי." });
    }

    private void SetGateClosed(bool closed)
    {
        gateBlocker.SetActive(closed);
        if (gateAppearance != null) gateAppearance.SetClosed(closed);
    }

    private IEnumerator WalkTo(Vector2 destination)
    {
        var physicsStep = new WaitForFixedUpdate();

        Vector2 initialOffset = destination - playerBody.position;

        // Choose one movement axis for this entire route segment.
        // Small sideways deviations must not cause an extra turn.
        bool horizontal =
            Mathf.Abs(initialOffset.x) > Mathf.Abs(initialOffset.y);

        while (true)
        {
            Vector2 position = playerBody.position;

            float remaining = horizontal
                ? destination.x - position.x
                : destination.y - position.y;

            if (Mathf.Abs(remaining) <= 0.03f)
                break;

            Vector2 direction = horizontal
                ? new Vector2(Mathf.Sign(remaining), 0f)
                : new Vector2(0f, Mathf.Sign(remaining));

            // Slow down for the last physics step to avoid overshooting.
            float speed = Mathf.Min(
                walkSpeed,
                Mathf.Abs(remaining) / Time.fixedDeltaTime
            );

            playerBody.linearVelocity = direction * speed;
            UpdateWalkingAnimation(direction);

            yield return physicsStep;
        }

        playerBody.linearVelocity = Vector2.zero;

        // Align precisely on the completed axis.
        Vector2 finalPosition = playerBody.position;

        if (horizontal)
            finalPosition.x = destination.x;
        else
            finalPosition.y = destination.y;

        playerBody.position = finalPosition;

        // Keep the walking animation active between route segments.
        // Start() switches to idle after the entire route is complete.
    }

    private void UpdateWalkingAnimation(Vector2 direction)
    {
        playerAnimator.SetBool("IsMoving", true);

        // Use the same direction values as PlayerMovement.
        if (direction == Vector2.down)
            playerAnimator.SetInteger("Direction", 0);
        else if (direction == Vector2.up)
            playerAnimator.SetInteger("Direction", 1);
        else if (direction == Vector2.left)
            playerAnimator.SetInteger("Direction", 2);
        else if (direction == Vector2.right)
            playerAnimator.SetInteger("Direction", 3);
    }
}
