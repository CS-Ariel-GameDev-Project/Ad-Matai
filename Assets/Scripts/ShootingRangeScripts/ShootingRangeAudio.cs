using UnityEngine;

// Plays a shot on every firing action, and glass only when a green target is actually hit.
// One-shots can overlap, so the glass sound does not cut off the pistol sound.
[RequireComponent(typeof(AudioSource))]
public class ShootingRangeAudio : MonoBehaviour
{
    [SerializeField] private ShooterController shooter;
    [SerializeField] private AudioClip shotClip;
    [SerializeField] private AudioClip greenHitClip;
    [SerializeField, Range(0f, 1f)] private float shotVolume = 0.6f;
    [SerializeField, Range(0f, 1f)] private float greenHitVolume = 0.4f;

    private AudioSource effectsSource;

    private void Awake()
    {
        effectsSource = GetComponent<AudioSource>();
        effectsSource.playOnAwake = false;
        effectsSource.loop = false;
        effectsSource.spatialBlend = 0f;
    }

    private void OnEnable()
    {
        if (shooter != null) shooter.ShotFired += PlayShot;
        TargetEvents.OnPenaltyTargetHit += PlayGreenHit;
    }

    private void OnDisable()
    {
        if (shooter != null) shooter.ShotFired -= PlayShot;
        TargetEvents.OnPenaltyTargetHit -= PlayGreenHit;
    }

    private void PlayShot()
    {
        if (shotClip != null) effectsSource.PlayOneShot(shotClip, shotVolume);
    }

    private void PlayGreenHit()
    {
        if (greenHitClip != null) effectsSource.PlayOneShot(greenHitClip, greenHitVolume);
    }
}
