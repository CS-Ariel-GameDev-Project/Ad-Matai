using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Video;

// Plays a full-screen video in the base and returns control when it finishes.
// The caller decides what the ceremony awards; this component only handles playback.
public class BaseCutscenePlayer : MonoBehaviour
{
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private GameObject videoPanel;
    [SerializeField] private PlayerMovement player;
    [SerializeField] private string webVideoFile = "promotion.mp4";
    [SerializeField, Min(1f)] private float prepareTimeout = 15f;

    public bool IsPlaying { get; private set; }
    private bool restoreMovement;
    private bool keepLastFrame;
    private Action onCompleted;
    private Action onFailed;

    private void Awake()
    {
        videoPanel.SetActive(false);
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = false;
        videoPlayer.waitForFirstFrame = true;
        videoPlayer.skipOnDrop = true;
        videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        videoPlayer.aspectRatio = VideoAspectRatio.FitInside;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
#if UNITY_WEBGL || UNITY_EDITOR
        // The original MP4 also works in the Editor while Web is the active profile;
        // imported VideoClip assets for that profile do not contain playable video data.
        videoPlayer.source = VideoSource.Url;
#if UNITY_EDITOR
        videoPlayer.url = new Uri(Application.streamingAssetsPath + "/" + webVideoFile).AbsoluteUri;
#else
        videoPlayer.url = Application.streamingAssetsPath + "/" + webVideoFile;
#endif
#endif
    }

    private void OnEnable()
    {
        videoPlayer.prepareCompleted += OnPrepared;
        videoPlayer.loopPointReached += OnFinished;
        videoPlayer.errorReceived += OnVideoError;
    }

    private void OnDisable()
    {
        videoPlayer.prepareCompleted -= OnPrepared;
        videoPlayer.loopPointReached -= OnFinished;
        videoPlayer.errorReceived -= OnVideoError;
        if (IsPlaying) EndPlayback(false);
    }

    public void Play(Action completed, Action failed = null, bool keepLastFrame = false)
    {
        if (IsPlaying) return;
        IsPlaying = true;
        onCompleted = completed;
        onFailed = failed;
        this.keepLastFrame = keepLastFrame;
        restoreMovement = player.enabled;
        player.enabled = false;
        player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        // A later promotion must not briefly show the previous video's final frame.
        if (videoPlayer.targetTexture != null)
        {
            var previous = RenderTexture.active;
            RenderTexture.active = videoPlayer.targetTexture;
            GL.Clear(true, true, Color.black);
            RenderTexture.active = previous;
        }
        videoPanel.SetActive(true);
        videoPlayer.Prepare();
        StartCoroutine(MonitorPlayback());
    }

    private IEnumerator MonitorPlayback()
    {
        float deadline = Time.realtimeSinceStartup + prepareTimeout;
        while (IsPlaying && !videoPlayer.isPrepared && Time.realtimeSinceStartup < deadline)
            yield return null;
        if (IsPlaying && !videoPlayer.isPrepared)
            OnVideoError(videoPlayer, "Video preparation timed out.");
        else if (IsPlaying && !videoPlayer.isPlaying)
            // A cached preparation can already be ready without a new callback.
            videoPlayer.Play();

        // Some native decoders hold the last frame without sending loopPointReached.
        // Finish from the actual final frame as well, after displaying it for one frame.
        while (IsPlaying)
        {
            if (videoPlayer.frameCount > 0 && videoPlayer.frame >= (long)videoPlayer.frameCount - 1)
            {
                yield return new WaitForSecondsRealtime(1f / Mathf.Max(1f, videoPlayer.frameRate));
                EndPlayback(true);
                yield break;
            }
            yield return null;
        }
    }

    private void OnPrepared(VideoPlayer source)
    {
        if (IsPlaying) source.Play();
    }

    private void OnFinished(VideoPlayer source) => EndPlayback(true);

    private void OnVideoError(VideoPlayer source, string message)
    {
        if (!IsPlaying) return;
        Debug.LogWarning("Base cutscene could not play: " + message, this);
        // Promotions can still be collected on an error. Endings supply a failure
        // callback so a video error never erases the player's progress.
        var failure = onFailed;
        EndPlayback(failure == null);
        failure?.Invoke();
    }

    private void EndPlayback(bool complete)
    {
        if (!IsPlaying) return;
        IsPlaying = false;
        StopAllCoroutines();
        if (complete && keepLastFrame)
        {
            // Keep covering the base while the completion callback loads the title.
            // Pause preserves the render texture; Stop would discard the final frame.
            videoPlayer.Pause();
        }
        else
        {
            videoPlayer.Stop();
            videoPanel.SetActive(false);
            if (player != null) player.enabled = restoreMovement;
        }
        var completion = onCompleted;
        onCompleted = null;
        onFailed = null;
        if (complete) completion?.Invoke();
    }
}
