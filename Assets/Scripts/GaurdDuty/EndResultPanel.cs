using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class EndResultPanel : MonoBehaviour
{
    private const string DefaultBaseSceneName = "MainScene";
    private const string LoseTitle = "BUSTED!";
    private const string LoseSubtitle = "The chair tipped over and woke up the commander!";
    private const string WinTitle = "SHIFT COMPLETE!";
    private const string WinSubtitle = "You survived Shin-Gimel without getting caught.";

    [Header("Dependencies")]
    [SerializeField] private ChairBalanceController chairController;
    [SerializeField] private ShiftTimer shiftTimer;

    [Header("Panel UI")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text subtitleText;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button returnToBaseButton;
    [SerializeField] private string baseSceneName = DefaultBaseSceneName;
    [SerializeField] private Color loseTitleColor = Color.red;
    [SerializeField] private Color winTitleColor = Color.green;

    private void Awake()
    {
        panelRoot.SetActive(false);
    }

    private void OnEnable()
    {
        chairController.OnChairTipped += HandleLose;
        shiftTimer.OnShiftCompleted += HandleWin;
        retryButton.onClick.AddListener(HandleRetry);
        returnToBaseButton.onClick.AddListener(HandleReturnToBase);
    }

    private void OnDisable()
    {
        chairController.OnChairTipped -= HandleLose;
        shiftTimer.OnShiftCompleted -= HandleWin;
        retryButton.onClick.RemoveListener(HandleRetry);
        returnToBaseButton.onClick.RemoveListener(HandleReturnToBase);
    }

    private void HandleLose()
    {
        shiftTimer.StopTimer();
        titleText.text = LoseTitle;
        titleText.color = loseTitleColor;
        subtitleText.text = LoseSubtitle;
        panelRoot.SetActive(true);
    }

    private void HandleWin()
    {
        chairController.StopBalancing();
        titleText.text = WinTitle;
        titleText.color = winTitleColor;
        subtitleText.text = WinSubtitle;
        panelRoot.SetActive(true);
    }

    private void HandleRetry()
    {
        panelRoot.SetActive(false);
        chairController.BeginBalancing();
        shiftTimer.StartTimer();
    }

    private void HandleReturnToBase()
    {
        SceneManager.LoadScene(baseSceneName);
    }
}