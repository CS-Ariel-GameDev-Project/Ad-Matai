using UnityEngine;
using UnityEngine.SceneManagement;

// Keeps one music player alive between scenes.
[RequireComponent(typeof(AudioSource))]
public class BackgroundMusicManager : MonoBehaviour
{
    private static BackgroundMusicManager instance;

    [Header("Scenes Without Background Music")]
    [SerializeField]
    private string[] excludedScenes =
    {
        "ShootingRangeMG", "KitchenMG", "GuardDutyMG", "MarchingMG"
    };

    private AudioSource musicSource;
    private bool isPaused;

    private void Awake()
    {
        // Prevent duplicate players when returning to the opening scene.
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        musicSource = GetComponent<AudioSource>();

        // Keep this root object alive when another scene loads.
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        if (instance == this)
            SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        if (instance == this)
            UpdateMusic(SceneManager.GetActiveScene().name);
    }

    private void OnDisable()
    {
        if (instance == this)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        UpdateMusic(scene.name);
    }

    private void UpdateMusic(string sceneName)
    {
        foreach (string excludedScene in excludedScenes)
        {
            if (sceneName == excludedScene)
            {
                // Pause preserves the current position in the track.
                if (musicSource.isPlaying)
                {
                    musicSource.Pause();
                    isPaused = true;
                }

                return;
            }
        }

        // Resume from the same position after leaving a minigame.
        if (isPaused)
        {
            musicSource.UnPause();
            isPaused = false;
        }

        // Start the track if it has not started yet.
        if (!musicSource.isPlaying)
            musicSource.Play();
    }
}
