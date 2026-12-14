using UnityEngine;

// Scene-owned looping music. Use a second instance for an additional layer, such as snoring.
[RequireComponent(typeof(AudioSource))]
public class BackgroundMusic : MonoBehaviour
{
    [SerializeField] private AudioClip musicClip;
    [SerializeField, Range(0f, 1f)] private float volume = 0.35f;

    private AudioSource musicSource;

    private void Awake()
    {
        musicSource = GetComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;
        musicSource.loop = true;
    }

    private void OnEnable() => Play();
    private void OnDisable() => Stop();

    private void Update()
    {
        // Keep the Inspector volume slider useful while testing in Play Mode.
        if (musicSource.volume != volume) musicSource.volume = volume;
    }

    public void Play()
    {
        musicSource.clip = musicClip;
        musicSource.volume = volume;
        if (musicClip != null) musicSource.Play();
    }

    public void Stop()
    {
        if (musicSource != null) musicSource.Stop();
    }
}
