using System.Collections;
using UnityEngine;

// Attach this script to the Canvas.
// Starts on scene entry, or through the optional standalone start panel.
public class ShootingRangeStart : MonoBehaviour
{
    [SerializeField] private GameObject startPanel;
    [SerializeField] private ShootingRangeTimer timer;
    [SerializeField] private WaveSpawner spawner;
    [SerializeField] private ShooterController shooter;
    [SerializeField] private GameObject scoreText;
    [SerializeField] private GameObject timerText;

    [Header("Tutorial")]
    [SerializeField] private ShootingRangeTutorial tutorial;

    [Header("Scene Entry")]
    [SerializeField] private bool startAutomatically = true;

    private bool hasStarted;

    private void Start()
    {
        // Keep the old start panel available for standalone testing.
        startPanel.SetActive(!startAutomatically);

        if (startAutomatically)
            BeginRound();
    }

    // Called by the full-screen start panel when the player taps or clicks.
    public void BeginRound()
    {
        // Ignore repeated taps once the round has started.
        if (hasStarted)
            return;

        hasStarted = true;
        startPanel.SetActive(false);
        StartCoroutine(EnableRoundNextFrame());
    }

    private IEnumerator EnableRoundNextFrame()
    {
        // Let the entry click finish before accepting gameplay input.
        yield return null;

        // Use the same entry flow for the guided lesson and normal rounds.
        if (MinigameSession.Mode == MinigameMode.Tutorial && tutorial != null)
        {
            tutorial.BeginTutorial();
            yield break;
        }

        // Reveal the HUD before enabling the components that update it.
        scoreText.SetActive(true);
        timerText.SetActive(true);
        timer.enabled = true;
        spawner.enabled = true;
        shooter.enabled = true;
    }
}
