using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

// Starts the mode selected at the base and runs the guard's existing guided lessons.
public class GuardDutyModeFlow : MonoBehaviour
{

    // Positive normalizedTilt = leaning left; Negative normalizedTilt = leaning right
    private const float LeftTiltGoal = 0.35f;
    private const float RightTiltGoal = -0.35f;
    private const float StepFeedbackDelaySeconds = 1.4f;
    private const float TutorialPracticeSeconds = 10f;

    private const string Step1Prompt = "להדרכה: לחץ על חץ שמאלה או על המקש A כדי להטות את הכיסא שמאלה";
    private const string Step1DonePrompt = "יפה! ככה מאזנים לצד שמאל.";
    private const string Step2Prompt = "עכשיו לחץ על חץ ימינה או על המקש D כדי להטות ימינה";
    private const string Step2DonePrompt = "מצוין! עכשיו בוא נתרגל שמירה קצרה.";
    private const string Step3Prompt = "שמור על שיווי משקל למשך 01 שניות מבלי ליפול מהכיסא!";
    private const string TutorialCompletePrompt = "כל הכבוד! סיימת את ההדרכה בהצלחה.";

    [Serializable]
    public struct DifficultyPreset
    {
        public string label;
        public float shiftDurationSeconds;
        public float maxTiltAngle;
        public float gravityTorque;
        public float playerTorque;
        public float drowsinessJitter;
    }

    [Header("Gameplay Dependencies")]
    [SerializeField] private ChairBalanceController chairController;
    [SerializeField] private ShiftTimer shiftTimer;
    [SerializeField] private EndResultPanel endResultPanel;

    [Header("Interactive Tutorial Banner")]
    [SerializeField] private GameObject tutorialBanner;
    [SerializeField] private TMP_Text tutorialBannerText;
    [SerializeField] private GameObject endPanelRoot;
    [SerializeField] private UnityEvent onTutorialCompleted = new UnityEvent();

    [Header("Difficulty Presets")]
    [SerializeField]
    private DifficultyPreset tutorialPreset = new DifficultyPreset
    {
        label = "Tutorial",
        shiftDurationSeconds = TutorialPracticeSeconds,
        maxTiltAngle = 44f,
        gravityTorque = 32f,
        playerTorque = 95f,
        drowsinessJitter = 12f
    };

    [SerializeField]
    private DifficultyPreset easyPreset = new DifficultyPreset
    {
        label = "Easy",
        shiftDurationSeconds = 25f,
        maxTiltAngle = 36f,
        gravityTorque = 75f,
        playerTorque = 135f,
        drowsinessJitter = 34f
    };

    [SerializeField]
    private DifficultyPreset mediumPreset = new DifficultyPreset
    {
        label = "Medium",
        shiftDurationSeconds = 35f,
        maxTiltAngle = 31f,
        gravityTorque = 110f,
        playerTorque = 185f,
        drowsinessJitter = 52f
    };

    [SerializeField]
    private DifficultyPreset hardPreset = new DifficultyPreset
    {
        label = "Hard",
        shiftDurationSeconds = 45f,
        maxTiltAngle = 26f,
        gravityTorque = 150f,
        playerTorque = 245f,
        drowsinessJitter = 74f
    };

    private float latestNormalizedTilt;
    private bool isRunningGuidedTutorial;
    private float tutorialPracticeElapsed;
    private Coroutine tutorialRoutine;

    private void OnEnable()
    {
        if (chairController != null)
        {
            chairController.OnNormalizedAngleChanged += HandleNormalizedTiltChanged;
            chairController.OnChairTipped += HandleChairTippedDuringTutorial;
        }

    }

    private void OnDisable()
    {
        if (chairController != null)
        {
            chairController.OnNormalizedAngleChanged -= HandleNormalizedTiltChanged;
            chairController.OnChairTipped -= HandleChairTippedDuringTutorial;
        }

    }

    private void Start()
    {
        if (tutorialBanner != null) tutorialBanner.SetActive(false);

        // Direct scene entry defaults to the tutorial. Normal rounds require saved training.
        MinigameMode mode = MinigameSession.HasSelection && MinigameSession.SelectedGame == MinigameId.GuardDuty
            ? MinigameSession.Mode : MinigameMode.Tutorial;
        if (!GameProgress.HasCompletedTutorial(MinigameId.GuardDuty))
            mode = MinigameMode.Tutorial;

        switch (mode)
        {
            case MinigameMode.Easy: StartEasyShift(); break;
            case MinigameMode.Medium: StartMediumShift(); break;
            case MinigameMode.Hard: StartHardShift(); break;
            default: StartInteractiveTutorial(); break;
        }
    }

    public void StartInteractiveTutorial()
    {
        StopTutorialRoutine();
        if (endPanelRoot != null) endPanelRoot.SetActive(false);
        tutorialRoutine = StartCoroutine(RunInteractiveTutorialRoutine());
    }

    private IEnumerator RunInteractiveTutorialRoutine()
    {
        isRunningGuidedTutorial = true;
        if (endResultPanel != null) endResultPanel.SetSuppressed(true);

        if (tutorialBanner != null) tutorialBanner.SetActive(true);

        chairController.ApplyDifficultyPhysics(
            tutorialPreset.maxTiltAngle,
            tutorialPreset.gravityTorque,
            tutorialPreset.playerTorque,
            0f
        );
        chairController.BeginBalancing();

        // Step 1: Lean Left (positive angle)
        SetBannerText(Step1Prompt);
        yield return new WaitUntil(() => latestNormalizedTilt >= LeftTiltGoal);
        SetBannerText(Step1DonePrompt);
        yield return new WaitForSeconds(StepFeedbackDelaySeconds);

        // Step 2: Lean Right (negative angle)
        SetBannerText(Step2Prompt);
        yield return new WaitUntil(() => latestNormalizedTilt <= RightTiltGoal);
        SetBannerText(Step2DonePrompt);
        yield return new WaitForSeconds(StepFeedbackDelaySeconds);

        // Step 3: 10-second gentle balance practice
        SetBannerText(Step3Prompt);
        chairController.ApplyDifficultyPhysics(
            tutorialPreset.maxTiltAngle,
            tutorialPreset.gravityTorque,
            tutorialPreset.playerTorque,
            tutorialPreset.drowsinessJitter
        );
        chairController.BeginBalancing();
        ActivateAndStartTimer(TutorialPracticeSeconds);

        tutorialPracticeElapsed = 0f;
        while (tutorialPracticeElapsed < TutorialPracticeSeconds)
        {
            tutorialPracticeElapsed += Time.deltaTime;
            yield return null;
        }

        isRunningGuidedTutorial = false;
        if (endResultPanel != null) endResultPanel.SetSuppressed(false);
        chairController.StopBalancing();
        if (shiftTimer != null) shiftTimer.StopTimer();
        SetBannerText(TutorialCompletePrompt);
        // The shared return component saves completion and allows time to read this banner.
        tutorialRoutine = null;
        onTutorialCompleted.Invoke();
    }

    private void HandleChairTippedDuringTutorial()
    {
        if (!isRunningGuidedTutorial) return;

        if (endPanelRoot != null) endPanelRoot.SetActive(false);
        tutorialPracticeElapsed = 0f;
        chairController.BeginBalancing();
        if (shiftTimer != null && shiftTimer.gameObject.activeInHierarchy)
            shiftTimer.StartTimer();
    }

    private void HandleNormalizedTiltChanged(float normalizedTilt)
    {
        latestNormalizedTilt = normalizedTilt;
    }

    private void StartEasyShift() => ApplyPresetAndStart(easyPreset);
    private void StartMediumShift() => ApplyPresetAndStart(mediumPreset);
    private void StartHardShift() => ApplyPresetAndStart(hardPreset);

    private void ApplyPresetAndStart(DifficultyPreset preset)
    {
        StopTutorialRoutine();
        if (tutorialBanner != null) tutorialBanner.SetActive(false);

        chairController.ApplyDifficultyPhysics(
            preset.maxTiltAngle,
            preset.gravityTorque,
            preset.playerTorque,
            preset.drowsinessJitter
        );
        chairController.BeginBalancing();

        ActivateAndStartTimer(preset.shiftDurationSeconds);
    }

    private void ActivateAndStartTimer(float durationSeconds)
    {
        if (shiftTimer == null) return;

        if (shiftTimer.transform.parent != null)
            shiftTimer.transform.parent.gameObject.SetActive(true);
        shiftTimer.gameObject.SetActive(true);
        shiftTimer.SetShiftDuration(durationSeconds);
        shiftTimer.StartTimer();
    }

    private void SetBannerText(string message)
    {
        if (tutorialBannerText != null)
            tutorialBannerText.text = message;
    }

    private void StopTutorialRoutine()
    {
        isRunningGuidedTutorial = false;
        if (endResultPanel != null) endResultPanel.SetSuppressed(false);
        if (tutorialRoutine != null)
        {
            StopCoroutine(tutorialRoutine);
            tutorialRoutine = null;
        }
    }

}
