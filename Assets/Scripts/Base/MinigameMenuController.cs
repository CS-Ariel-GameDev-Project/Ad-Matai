using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Shows the same tutorial gate and difficulty menu for the station being visited.
public class MinigameMenuController : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private PlayerMovement player;
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private GameObject difficultyPanel;

    [Header("Shared Menu Text")]
    [SerializeField] private TMP_Text tutorialTitle;
    [SerializeField] private TMP_Text[] tutorialLines = new TMP_Text[0];
    [SerializeField] private TMP_Text difficultyTitle;

    private MinigameStation currentStation;
    private GameObject currentPanel;
    private bool isOpen;
    private bool isLoading;

    private void Awake()
    {
        // Both menus remain hidden until the player interacts.
        tutorialPanel.SetActive(false);

        if (difficultyPanel != null)
            difficultyPanel.SetActive(false);
    }

    public void OpenMenu(MinigameStation station)
    {
        if (isOpen || isLoading || station == null || !player.isActiveAndEnabled)
            return;

        // Completing the tutorial unlocks the difficulty menu.
        GameObject selectedPanel =
            GameProgress.HasCompletedTutorial(station.Game)
                ? difficultyPanel
                : tutorialPanel;

        if (selectedPanel == null)
            return;

        currentStation = station;
        if (tutorialTitle != null) tutorialTitle.text = "הדרכת " + station.Title;
        if (difficultyTitle != null) difficultyTitle.text = "בחר רמה ב" + station.Title;
        for (int i = 0; i < tutorialLines.Length; i++)
        {
            tutorialLines[i].isRightToLeftText = true;
            tutorialLines[i].text = i < station.IntroductionLines.Length ? station.IntroductionLines[i] : "";
        }
        currentPanel = selectedPanel;
        isOpen = true;

        // Prevent movement while a menu is displayed.
        player.enabled = false;
        currentPanel.SetActive(true);
    }

    // Close the window without completing or skipping the tutorial.
    public void CloseMenu()
    {
        if (!isOpen || isLoading)
            return;

        currentPanel.SetActive(false);
        currentPanel = null;
        currentStation = null;
        isOpen = false;

        player.enabled = true;
    }

    // These methods are connected to the menu buttons in the Inspector.
    public void StartTutorial() => StartMinigame(MinigameMode.Tutorial);
    public void StartEasy() => StartMinigame(MinigameMode.Easy);
    public void StartMedium() => StartMinigame(MinigameMode.Medium);
    public void StartHard() => StartMinigame(MinigameMode.Hard);

    private void StartMinigame(MinigameMode mode)
    {
        if (isLoading || !isOpen || currentStation == null)
            return;

        // Regular rounds unlock only after the guided tutorial is complete.
        if (mode != MinigameMode.Tutorial && !GameProgress.HasCompletedTutorial(currentStation.Game))
            return;

        isLoading = true;
        // Physics is authoritative; an interpolated Transform can still show an older position.
        var playerBody = player.GetComponent<Rigidbody2D>();
        Vector2 returnPosition = playerBody != null ? playerBody.position : (Vector2)player.transform.position;
        MinigameSession.Select(currentStation.Game, mode, returnPosition);
        SceneManager.LoadSceneAsync(currentStation.SceneName);
    }
}
