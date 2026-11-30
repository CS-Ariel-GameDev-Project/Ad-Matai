using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

// Runs the guided lessons using the existing spawner and target events.
public class ShootingRangeTutorial : MonoBehaviour
{
    [Header("Gameplay References")]
    [SerializeField] private WaveSpawner spawner;
    [SerializeField] private ShootingRangeTimer timer;
    [SerializeField] private ShooterController shooter;

    [Header("UI References")]
    [SerializeField] private GameObject scoreText;
    [SerializeField] private GameObject timerText;
    [SerializeField] private GameObject instructionPanel;
    [SerializeField] private TMP_Text instructionText;

    [Header("Red Target Lesson")]
    [SerializeField] private Vector2 redTargetPosition = new Vector2(0f, -0.5f);
    [SerializeField, TextArea(2, 3)]
    private string redTargetInstruction =
        "לחץ על המטרה האדומה";
    [SerializeField, TextArea(2, 3)]
    private string redTargetFeedback =
        "יפה! פגיעה במטרה אדומה מוסיפה נקודות.";

    [Header("Green Target Lesson")]
    [SerializeField] private Vector2 greenTargetPosition = new Vector2(0f, -0.5f);
    [SerializeField, Min(0f)] private float greenTargetPenalty = 2f;
    [SerializeField, TextArea(2, 3)]
    private string greenTargetInstruction =
        "להדגמה: לחץ על הירוקה וצפה בזמן שנותר.";
    [SerializeField, TextArea(2, 3)]
    private string greenTargetFeedback =
        "הזמן ירד ב־{0} שניות. באימון נמנעים מירוקות!";

    [Header("Target Wave Lesson")]
    [SerializeField]
    private Vector2[] waveRedPositions =
    {
        new Vector2(-3f, -0.5f),
        new Vector2(0f, 1f)
    };
    [SerializeField] private Vector2 waveGreenPosition = new Vector2(3f, -0.5f);
    [SerializeField, TextArea(2, 3)]
    private string waveInstruction =
        "גל מטרות: פגע בכל האדומות והימנע מהירוקה.";
    [SerializeField, TextArea(2, 3)]
    private string lastRedInstruction =
        "נשארה עוד מטרה אדומה בגל. הירוקה נשארת עד סיומו.";
    [SerializeField, TextArea(2, 3)]
    private string wavePenaltyFeedback =
        "פגיעה בירוקה גוררת קנס. נסיים את האדומות וננסה שוב.";
    [SerializeField, TextArea(2, 3)]
    private string waveRetryInstruction =
        "ננסה שוב: פגע בכל האדומות והשאר את הירוקה ללא פגיעה.";
    [SerializeField, TextArea(2, 3)]
    private string waveFeedback =
        "כל האדומות נפגעו! הירוקה נעלמה ללא קנס.";

    [Header("Lesson Transitions")]
    [SerializeField, Min(0f)] private float feedbackDuration = 3.5f;
    [SerializeField, TextArea(2, 3)]
    private string completionInstruction =
        "סיימת את ההדרכה! עכשיו אתה מוכן לאימון.";
    [SerializeField] private UnityEvent onTutorialCompleted = new UnityEvent();

    private bool hasStarted;
    private bool waitingForRedHit;
    private bool waitingForGreenHit;
    private bool watchingWave;
    private bool waveHadPenalty;
    private int remainingRedHits;
    private float timeBeforeGreenHit;

    // These properties describe the demonstration, not a scored round.
    public bool RedTargetStepCompleted { get; private set; }
    public bool GreenTargetStepCompleted { get; private set; }
    public bool WaveStepCompleted { get; private set; }
    public bool TutorialCompleted { get; private set; }

    private void Awake()
    {
        instructionPanel.SetActive(false);
    }

    // Called by the existing start screen after its click has finished.
    public void BeginTutorial()
    {
        if (hasStarted)
            return;

        hasStarted = true;

        // The first lesson has no countdown or random target waves.
        timer.StopTimer();
        timer.enabled = false;
        spawner.enabled = false;
        timerText.SetActive(false);

        // Enabling the existing score object subscribes it to target hits.
        scoreText.SetActive(true);
        shooter.enabled = true;
        instructionPanel.SetActive(true);
        TargetEvents.OnScoreTargetHit += OnRedTargetHit;
        TargetEvents.OnPenaltyTargetHit += OnGreenTargetHit;
        StartCoroutine(RunLessons());
    }

    private IEnumerator RunLessons()
    {
        // First demonstrate scoring with one red target.
        waitingForRedHit = true;
        ShowInstruction(redTargetInstruction);
        spawner.SpawnTutorialRedTarget(redTargetPosition);
        yield return new WaitUntil(() => RedTargetStepCompleted);
        yield return new WaitForSeconds(feedbackDuration);

        // Keep the countdown disabled; the existing timer still applies penalties.
        timer.ConfigureRound(greenTargetPenalty);
        timerText.SetActive(true);
        timeBeforeGreenHit = timer.GetTimeRemaining();
        waitingForGreenHit = true;
        ShowInstruction(greenTargetInstruction);
        spawner.SpawnTutorialGreenTarget(greenTargetPosition);
        yield return new WaitUntil(() => GreenTargetStepCompleted);
        yield return new WaitForSeconds(feedbackDuration);

        // A wave ends only when every red target is gone, just like normal play.
        do
        {
            waveHadPenalty = false;
            remainingRedHits = waveRedPositions.Length;
            watchingWave = true;
            ShowInstruction(waveInstruction);

            foreach (Vector2 position in waveRedPositions)
                spawner.SpawnTutorialRedTarget(position);

            spawner.SpawnTutorialGreenTarget(waveGreenPosition);
            yield return new WaitUntil(() => spawner.AllRedTargetsCleared());
            watchingWave = false;

            // Cleanup destroys untouched greens without publishing a hit event.
            spawner.ClearRemainingGreenTargets();

            if (waveHadPenalty)
            {
                ShowInstruction(waveRetryInstruction);
                yield return new WaitForSeconds(feedbackDuration);
            }
        }
        while (waveHadPenalty);

        WaveStepCompleted = true;
        ShowInstruction(waveFeedback);
        yield return new WaitForSeconds(feedbackDuration);

        TutorialCompleted = true;
        shooter.enabled = false;
        ShowInstruction(completionInstruction);
        TargetEvents.OnScoreTargetHit -= OnRedTargetHit;
        TargetEvents.OnPenaltyTargetHit -= OnGreenTargetHit;
        onTutorialCompleted.Invoke();
    }

    private void OnRedTargetHit()
    {
        if (waitingForRedHit)
        {
            waitingForRedHit = false;
            RedTargetStepCompleted = true;

            // Target and ShootingRangeScore handle shattering and points.
            ShowInstruction(redTargetFeedback);
        }
        else if (watchingWave)
        {
            remainingRedHits--;

            if (remainingRedHits == 1 && !waveHadPenalty)
                ShowInstruction(lastRedInstruction);
        }
    }

    private void OnGreenTargetHit()
    {
        if (!waitingForGreenHit && !watchingWave)
            return;

        // The timer component is disabled, so this is its only penalty call.
        // The existing score listener independently applies its point penalty.
        timer.DeductTime();

        if (waitingForGreenHit)
        {
            waitingForGreenHit = false;
            GreenTargetStepCompleted = true;
            int deduction = Mathf.RoundToInt(timeBeforeGreenHit - timer.GetTimeRemaining());
            ShowInstruction(string.Format(greenTargetFeedback, deduction));
        }
        else
        {
            waveHadPenalty = true;
            ShowInstruction(wavePenaltyFeedback);
        }
    }

    private void ShowInstruction(string message)
    {
        instructionText.isRightToLeftText = true;
        instructionText.text = message;
    }

    private void OnDisable()
    {
        // Avoid leaving a static event listener behind when the scene closes.
        TargetEvents.OnScoreTargetHit -= OnRedTargetHit;
        TargetEvents.OnPenaltyTargetHit -= OnGreenTargetHit;
        StopAllCoroutines();
    }
}
