using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

// Controls the title screen, intro video, and transition to the base.
public class OpeningController : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private GameObject videoDisplay;
    [SerializeField] private Button playButton;
    [SerializeField] private Button newGameButton;
    [SerializeField] private ScreenFade screenFade;

    [Header("Next Scene")]
    [SerializeField] private string nextSceneName = "MainScene";

    private bool hasStarted;
    private bool isTransitioning;
    public bool HasStarted => hasStarted;

    private void Awake()
    {
        // Show the title screen until the player clicks Play.
        videoDisplay.SetActive(false);
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = false;

        // Use the video's original audio and preserve its proportions.
        videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
        videoPlayer.aspectRatio = VideoAspectRatio.FitInside;
        videoPlayer.waitForFirstFrame = true;

#if UNITY_WEBGL && !UNITY_EDITOR
        // Web builds load the video from StreamingAssets using a URL.
        videoPlayer.source = VideoSource.Url;
        videoPlayer.url = Application.streamingAssetsPath + "/intro.mp4";
#endif
    }

    private void OnEnable()
    {
        videoPlayer.prepareCompleted += OnVideoPrepared;
        videoPlayer.loopPointReached += OnVideoFinished;
        videoPlayer.errorReceived += OnVideoError;
    }

    private void OnDisable()
    {
        // Remove event listeners when leaving the scene.
        videoPlayer.prepareCompleted -= OnVideoPrepared;
        videoPlayer.loopPointReached -= OnVideoFinished;
        videoPlayer.errorReceived -= OnVideoError;
    }

    // Called by the Play button's On Click event.
    public void BeginIntro()
    {
        if (hasStarted)
            return;

        hasStarted = true;
        SetMenuInteractable(false);

        // Load the video before displaying it.
        videoPlayer.Prepare();
    }

    private void OnVideoPrepared(VideoPlayer player)
    {
        videoDisplay.SetActive(true);
        player.Play();
    }

    private void OnVideoFinished(VideoPlayer player)
    {
        // Start the scene transition only once.
        if (isTransitioning)
            return;

        isTransitioning = true;
        StartCoroutine(TransitionToBase());
    }

    private IEnumerator TransitionToBase()
    {
        // Keep the final video frame visible while fading to black.
        yield return screenFade.FadeToBlack();

        // Load the base only after the screen is completely black.
        yield return SceneManager.LoadSceneAsync(nextSceneName);
    }

    private void OnVideoError(VideoPlayer player, string message)
    {
        // Do not interrupt a scene transition already in progress.
        if (isTransitioning)
            return;

        player.Stop();
        videoDisplay.SetActive(false);
        hasStarted = false;
        SetMenuInteractable(true);

        Debug.LogError($"Intro video failed: {message}", this);
    }

    internal void SetMenuInteractable(bool interactable)
    {
        playButton.interactable = interactable;
        if (newGameButton != null) newGameButton.interactable = interactable;
    }
}
