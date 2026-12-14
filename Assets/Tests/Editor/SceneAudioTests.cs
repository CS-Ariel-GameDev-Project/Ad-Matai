using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class SceneAudioTests : RuntimeGameTests
{
    [UnityTest]
    public IEnumerator BackgroundMusic_LoopsAcceptsVolumeChangesAndStopsWhenDisabled()
    {
        var root = Own(GameTestTools.Object("Scene music test", false));
        var source = root.AddComponent<AudioSource>();
        source.mute = true;
        var music = root.AddComponent<BackgroundMusic>();
        var clip = Own(AudioClip.Create("Test music", 44100 * 2, 1, 44100, false));
        GameTestTools.Set(music, "musicClip", clip);
        GameTestTools.Set(music, "volume", .25f);
        root.SetActive(true);
        yield return null;
        Assert.That(source.clip, Is.EqualTo(clip));
        Assert.That(source.isPlaying, Is.True);
        Assert.That(source.loop, Is.True);
        Assert.That(source.spatialBlend, Is.Zero);
        GameTestTools.Set(music, "volume", .1f);
        yield return null;
        Assert.That(source.volume, Is.EqualTo(.1f).Within(.001f));
        music.enabled = false;
        Assert.That(source.isPlaying, Is.False);
        music.enabled = true;
        yield return null;
        Assert.That(source.isPlaying, Is.True);
        Assert.That(root.GetComponents<AudioSource>().Length, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator ShootingRangeAudio_PlaysForEmptyShotsAndGreenHitsButNotRedHitEvents()
    {
        var soldier = Own(GameTestTools.Object("Test shooter", false));
        soldier.AddComponent<SpriteRenderer>();
        var shooter = soldier.AddComponent<ShooterController>();
        soldier.SetActive(true);
        shooter.enabled = false; // Keep physical mouse input out of this event test.
        var root = Own(GameTestTools.Object("Test shooting audio", false));
        var source = root.AddComponent<AudioSource>();
        source.mute = true;
        var sounds = root.AddComponent<ShootingRangeAudio>();
        GameTestTools.Set(sounds, "shooter", shooter);
        GameTestTools.Set(sounds, "shotClip", Own(AudioClip.Create("Test pistol", 44100, 1, 44100, false)));
        GameTestTools.Set(sounds, "greenHitClip", Own(AudioClip.Create("Test glass", 44100, 1, 44100, false)));
        root.SetActive(true);
        yield return null;
        Assert.That(source.isPlaying, Is.False);
        TargetEvents.TriggerScoreHit();
        yield return null;
        Assert.That(source.isPlaying, Is.False, "Red hits must not trigger the glass effect.");
        shooter.TriggerMuzzleFlash();
        yield return null;
        Assert.That(source.isPlaying, Is.True, "A shot should sound even without a target or flash sprite.");
        source.Stop();
        var green = Own(GameTestTools.Object("Green audio target"));
        green.AddComponent<SpriteRenderer>();
        green.AddComponent<BoxCollider2D>();
        var target = green.AddComponent<Target>();
        GameTestTools.Set(target, "isPenaltyTarget", true);
        target.OnPointerDown(new PointerEventData(EventSystem.current));
        yield return null;
        Assert.That(source.isPlaying, Is.True, "Actual green target hit must trigger glass audio.");
        source.Stop();
        sounds.enabled = false;
        shooter.TriggerMuzzleFlash();
        TargetEvents.TriggerPenaltyHit();
        yield return null;
        Assert.That(source.isPlaying, Is.False, "Disabled audio must unsubscribe from both event sources.");
    }

    [UnityTest]
    public IEnumerator SceneMusic_SwitchesWithoutHomeMusicOverlapAndResumesAtTheBase()
    {
        yield return SceneManager.LoadSceneAsync("Opening");
        yield return null;
        var home = Object.FindFirstObjectByType<BackgroundMusicManager>();
        var homeSource = home.GetComponent<AudioSource>();
        homeSource.mute = true;
        yield return Until(() => homeSource.isPlaying, "Opening music did not start.");
        BackgroundMusic[] previous = new BackgroundMusic[0];
        var scenes = new[] { "ShootingRangeMG", "KitchenMG", "GuardDutyMG", "MarchingMG" };
        var games = new[] { MinigameId.ShootingRange, MinigameId.Kitchen, MinigameId.GuardDuty, MinigameId.Marching };
        var clips = new[] { "ShootingRangeBGM", "WaltzLife", "MusicBox", "MarchingBGM" };
        for (int i = 0; i < scenes.Length; i++)
        {
            MinigameSession.Select(games[i], MinigameMode.Tutorial, Vector2.zero);
            yield return SceneManager.LoadSceneAsync(scenes[i]);
            yield return null;
            Assert.That(previous.All(item => item == null), Is.True, "Previous scene music must be destroyed on scene exit.");
            var music = Object.FindObjectsByType<BackgroundMusic>(FindObjectsSortMode.None);
            foreach (var item in music) item.GetComponent<AudioSource>().mute = true;
            Assert.That(music.Length, Is.EqualTo(i == 2 ? 2 : 1));
            Assert.That(music.Any(item => GameTestTools.Get<AudioClip>(item, "musicClip").name == clips[i]), Is.True);
            yield return Until(() => music.All(item => item.GetComponent<AudioSource>().isPlaying), "Scene music did not start in " + scenes[i]);
            Assert.That(homeSource.isPlaying, Is.False, "The home theme must not overlap minigame music.");
            Assert.That(music.All(item => item.gameObject.scene.name == scenes[i]), Is.True);
            Assert.That(Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            if (i == 2)
            {
                var box = music.Single(item => item.GetComponent<AudioSource>().clip.name == "MusicBox").GetComponent<AudioSource>();
                var snore = music.Single(item => item.GetComponent<AudioSource>().clip.name == "Snore").GetComponent<AudioSource>();
                Assert.That(box.volume, Is.GreaterThan(snore.volume));
                Assert.That(Math.Abs(box.time - snore.time), Is.LessThan(.15f));
            }
            previous = music;
        }
        MinigameSession.RequestReturn(MinigameId.Marching);
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return null;
        yield return Until(() => homeSource.isPlaying, "Home theme did not resume at the base.");
        Assert.That(Object.FindObjectsByType<BackgroundMusic>(FindObjectsSortMode.None), Is.Empty);
        Assert.That(Object.FindObjectsByType<BackgroundMusicManager>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
    }

    private static IEnumerator Until(Func<bool> condition, string message)
    {
        double deadline = Time.realtimeSinceStartupAsDouble + 8;
        while (!condition() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
        Assert.That(condition(), Is.True, message);
    }
}
