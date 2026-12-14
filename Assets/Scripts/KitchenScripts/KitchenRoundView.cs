using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Displays the round clock, served-customer count and final summary.
public class KitchenRoundView : MonoBehaviour
{
    [Header("Round References")]
    [SerializeField] private KitchenRound round;
    [SerializeField] private KitchenRoundTimer roundTimer;

    [Header("UI References")]
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text servedCountText;
    [SerializeField] private GameObject endPanel;
    [SerializeField] private TMP_Text finalCountText;
    [SerializeField] private TMP_Text resultTitle;

    private Color normalTimerColor;

    private void Awake()
    {
        normalTimerColor = timerText.color;
        endPanel.SetActive(false);
    }

    private void OnEnable()
    {
        roundTimer.TimeChanged += UpdateTime;
        round.ScoreChanged += UpdateCount;
        round.Ended += ShowResult;
    }

    private void Start()
    {
        // All difficulty Awake methods have run before the initial HUD is displayed.
        UpdateTime(roundTimer.TimeRemaining);
        UpdateCount(round.CustomersServed);
    }

    private void OnDisable()
    {
        roundTimer.TimeChanged -= UpdateTime;
        round.ScoreChanged -= UpdateCount;
        round.Ended -= ShowResult;
    }

    private void UpdateTime(float secondsRemaining)
    {
        // Round up so the player does not see 00:00 while time remains.
        int seconds = Mathf.CeilToInt(secondsRemaining);
        timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
        timerText.color = secondsRemaining <= 5 ? new Color(0.85f, 0.15f, 0.1f) : normalTimerColor;
    }

    private void Update()
    {
        bool isUrgent = roundTimer.IsRunning && roundTimer.TimeRemaining <= 5;
        float scale = isUrgent ? 1f + Mathf.Sin(Time.time * 8f) * 0.05f : 1f;
        timerText.rectTransform.localScale = Vector3.one * scale;
    }

    private void UpdateCount(int servedCustomers)
    {
        servedCountText.text = $"{servedCustomers} / {round.RequiredCustomers}";
    }

    private void ShowResult()
    {
        // Guided lessons show their own completion message, not a scored result.
        if (!round.IsTimed)
            return;

        if (WeeklyGameSequence.TryCompleteRound(MinigameId.Kitchen, round.HasReachedGoal)) return;

        finalCountText.text = $"{round.CustomersServed} / {round.RequiredCustomers}";
        resultTitle.text = round.HasReachedGoal ? "השלב הושלם!" : "לא הגעת ליעד";
        endPanel.SetActive(true);
    }

    // Reloading resets customers, orders, timer and score together.
    public void PlayAgain()
    {
        SceneManager.LoadScene(gameObject.scene.path);
    }
}
