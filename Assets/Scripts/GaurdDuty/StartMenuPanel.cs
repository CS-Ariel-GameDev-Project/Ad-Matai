using UnityEngine;
using UnityEngine.UI;

public class StartMenuPanel : MonoBehaviour
{
    [SerializeField] private Button startButton;
    [SerializeField] private ChairBalanceController chairController;
    [SerializeField] private ShiftTimer shiftTimer;

    private void OnEnable()
    {
        startButton.onClick.AddListener(HandleStartClicked);
    }

    private void OnDisable()
    {
        startButton.onClick.RemoveListener(HandleStartClicked);
    }

    private void HandleStartClicked()
    {
        gameObject.SetActive(false);
        chairController.BeginBalancing();
        shiftTimer.StartTimer();
    }
}