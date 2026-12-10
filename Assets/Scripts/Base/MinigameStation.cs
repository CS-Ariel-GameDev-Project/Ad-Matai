using UnityEngine;

// Station-specific data. Interaction and menu behaviour are shared by all stations.
public class MinigameStation : MonoBehaviour
{
    [SerializeField] private MinigameMenuController menu;
    [SerializeField] private MinigameId game;
    [SerializeField] private string sceneName;
    [SerializeField] private string title;
    [SerializeField] private string[] introductionLines = new string[0];

    public MinigameId Game => game;
    public string SceneName => sceneName;
    public string Title => title;
    public string[] IntroductionLines => introductionLines;

    // Connected to StationInteraction's On Interact event.
    public void OpenMenu()
    {
        menu.OpenMenu(this);
    }
}
