using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class EndResultPanel : MonoBehaviour
{
    private const string DefaultBaseSceneName = "MainScene";
    private const string LoseTitle = "התעוררת ונתפסת!";
    private const string LoseSubtitle = "הכיסא התהפך התעוררת והמפקד תפס אותך.";
    private const string WinTitle = "המשמרת הושלמה!";
    private const string WinSubtitle = "שרדת את השמירה בש״ג בלי להיתפס או להתעורר.";

    [Header("Dependencies")]
    [SerializeField] private ChairBalanceController chairController;
    [SerializeField] private ShiftTimer shiftTimer;
    [SerializeField] private GuardDutyModeFlow modeFlow;

    [Header("Panel UI")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text subtitleText;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button changeDifficultyButton;
    [SerializeField] private Button returnToBaseButton;
    [SerializeField] private string baseSceneName = DefaultBaseSceneName;
    [SerializeField] private Color loseTitleColor = new Color(0.95f, 0.32f, 0.28f, 1f);
    [SerializeField] private Color winTitleColor = new Color(0.95f, 0.83f, 0.29f, 1f);

    private bool isSuppressed;

    private void Awake()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    private void OnEnable()
    {
        if (chairController != null)
            chairController.OnChairTipped += HandleLose;
        if (shiftTimer != null)
            shiftTimer.OnShiftCompleted += HandleWin;
        if (retryButton != null)
            retryButton.onClick.AddListener(HandleRetry);
        if (changeDifficultyButton != null)
            changeDifficultyButton.onClick.AddListener(HandleChangeDifficulty);
        if (returnToBaseButton != null)
            returnToBaseButton.onClick.AddListener(HandleReturnToBase);
    }

    private void OnDisable()
    {
        if (chairController != null)
            chairController.OnChairTipped -= HandleLose;
        if (shiftTimer != null)
            shiftTimer.OnShiftCompleted -= HandleWin;
        if (retryButton != null)
            retryButton.onClick.RemoveListener(HandleRetry);
        if (changeDifficultyButton != null)
            changeDifficultyButton.onClick.RemoveListener(HandleChangeDifficulty);
        if (returnToBaseButton != null)
            returnToBaseButton.onClick.RemoveListener(HandleReturnToBase);
    }

    public void SetSuppressed(bool suppressed)
    {
        isSuppressed = suppressed;
        if (suppressed && panelRoot != null)
            panelRoot.SetActive(false);
    }

    private void HandleLose()
    {
        if (isSuppressed) return;

        if (shiftTimer != null)
            shiftTimer.StopTimer();

        if (titleText != null)
        {
            titleText.text = LoseTitle;
            titleText.color = loseTitleColor;
        }

        if (subtitleText != null)
            subtitleText.text = LoseSubtitle;

        if (panelRoot != null)
            panelRoot.SetActive(true);
    }

    private void HandleWin()
    {
        if (isSuppressed) return;

        if (chairController != null)
            chairController.StopBalancing();

        if (titleText != null)
        {
            titleText.text = WinTitle;
            titleText.color = winTitleColor;
        }

        if (subtitleText != null)
            subtitleText.text = WinSubtitle;

        if (panelRoot != null)
            panelRoot.SetActive(true);
    }

    private void HandleRetry()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);

        if (chairController != null)
            chairController.BeginBalancing();

        if (shiftTimer != null)
            shiftTimer.StartTimer();
    }

    private void HandleChangeDifficulty()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);

        if (modeFlow != null)
            modeFlow.OpenDifficultyMenu();
    }

    private void HandleReturnToBase()
    {
        SceneManager.LoadScene(baseSceneName);
    }
}