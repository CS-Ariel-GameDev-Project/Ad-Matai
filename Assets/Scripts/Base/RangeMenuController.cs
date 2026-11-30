using UnityEngine;
using UnityEngine.SceneManagement;

// Opens the appropriate range menu based on tutorial progress.
public class RangeMenuController : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private PlayerMovement player;
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private GameObject difficultyPanel;

    [Header("Shooting Range Scene")]
    [SerializeField] private string rangeSceneName = "ShootingRangeMG";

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

    // Connect this method to StationInteraction's On Interact event.
    public void OpenMenu()
    {
        if (isOpen)
            return;

        // Completing the tutorial unlocks the difficulty menu.
        GameObject selectedPanel =
            GameProgress.HasCompletedRangeTutorial
                ? difficultyPanel
                : tutorialPanel;

        // The difficulty panel will be connected when we build it.
        if (selectedPanel == null)
            return;

        currentPanel = selectedPanel;
        isOpen = true;

        // Prevent movement while a menu is displayed.
        player.enabled = false;
        currentPanel.SetActive(true);
    }

    // Close the window without completing or skipping the tutorial.
    public void CloseMenu()
    {
        if (!isOpen)
            return;

        currentPanel.SetActive(false);
        currentPanel = null;
        isOpen = false;

        player.enabled = true;
    }

    // These methods are connected to the menu buttons in the Inspector.
    public void StartTutorial() => StartRange(RangeMode.Tutorial);
    public void StartEasy() => StartRange(RangeMode.Easy);
    public void StartMedium() => StartRange(RangeMode.Medium);
    public void StartHard() => StartRange(RangeMode.Hard);

    private void StartRange(RangeMode mode)
    {
        if (isLoading)
            return;

        // Regular rounds unlock only after the guided tutorial is complete.
        if (mode != RangeMode.Tutorial && !GameProgress.HasCompletedRangeTutorial)
            return;

        isLoading = true;
        RangeSession.Mode = mode;
        RangeSession.RememberBasePosition(player.transform.position);
        SceneManager.LoadSceneAsync(rangeSceneName);
    }
}
