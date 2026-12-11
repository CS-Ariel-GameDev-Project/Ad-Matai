using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GuardDutyModeFlow : MonoBehaviour
{
    private const string TutorialSeenPrefKey = "GuardDuty_HasCompletedTutorial";
    private const string DefaultBaseSceneName = "MainScene";
    private const int NotSeenValue = 0;
    private const int SeenValue = 1;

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

    [Header("Difficulty Menu Panel (Matches Shooting Range)")]
    [SerializeField] private GameObject difficultyPanel;
    [SerializeField] private Button tutorialModeButton;
    [SerializeField] private Button easyModeButton;
    [SerializeField] private Button mediumModeButton;
    [SerializeField] private Button hardModeButton;
    [SerializeField] private Button returnToBaseFromMenuButton;
    [SerializeField] private string baseSceneName = DefaultBaseSceneName;

    [Header("Interactive Tutorial Banner")]
    [SerializeField] private GameObject tutorialBanner;
    [SerializeField] private TMP_Text tutorialBannerText;
    [SerializeField] private GameObject endPanelRoot;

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

        if (tutorialModeButton != null)
            tutorialModeButton.onClick.AddListener(StartInteractiveTutorial);
        if (easyModeButton != null)
            easyModeButton.onClick.AddListener(StartEasyShift);
        if (mediumModeButton != null)
            mediumModeButton.onClick.AddListener(StartMediumShift);
        if (hardModeButton != null)
            hardModeButton.onClick.AddListener(StartHardShift);
        if (returnToBaseFromMenuButton != null)
            returnToBaseFromMenuButton.onClick.AddListener(ReturnToBase);
    }

    private void OnDisable()
    {
        if (chairController != null)
        {
            chairController.OnNormalizedAngleChanged -= HandleNormalizedTiltChanged;
            chairController.OnChairTipped -= HandleChairTippedDuringTutorial;
        }

        if (tutorialModeButton != null)
            tutorialModeButton.onClick.RemoveListener(StartInteractiveTutorial);
        if (easyModeButton != null)
            easyModeButton.onClick.RemoveListener(StartEasyShift);
        if (mediumModeButton != null)
            mediumModeButton.onClick.RemoveListener(StartMediumShift);
        if (hardModeButton != null)
            hardModeButton.onClick.RemoveListener(StartHardShift);
        if (returnToBaseFromMenuButton != null)
            returnToBaseFromMenuButton.onClick.RemoveListener(ReturnToBase);
    }

    private void Start()
    {
        if (tutorialBanner != null) tutorialBanner.SetActive(false);

        bool isFirstTime = PlayerPrefs.GetInt(TutorialSeenPrefKey, NotSeenValue) == NotSeenValue;
        if (isFirstTime)
            StartInteractiveTutorial();
        else
            OpenDifficultyMenu();
    }

    public void OpenDifficultyMenu()
    {
        StopTutorialRoutine();
        if (chairController != null) chairController.StopBalancing();
        if (shiftTimer != null) shiftTimer.StopTimer();
        if (endPanelRoot != null) endPanelRoot.SetActive(false);
        if (tutorialBanner != null) tutorialBanner.SetActive(false);
        if (difficultyPanel != null) difficultyPanel.SetActive(true);
    }

    public void StartInteractiveTutorial()
    {
        StopTutorialRoutine();
        if (endPanelRoot != null) endPanelRoot.SetActive(false);
        if (difficultyPanel != null) difficultyPanel.SetActive(false);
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
        MarkTutorialSeen();

        SetBannerText(TutorialCompletePrompt);
        yield return new WaitForSeconds(StepFeedbackDelaySeconds);

        OpenDifficultyMenu();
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
        MarkTutorialSeen();

        if (difficultyPanel != null) difficultyPanel.SetActive(false);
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

    private void ReturnToBase()
    {
        SceneManager.LoadScene(baseSceneName);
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

    private void MarkTutorialSeen()
    {
        PlayerPrefs.SetInt(TutorialSeenPrefKey, SeenValue);
        PlayerPrefs.Save();
    }
}