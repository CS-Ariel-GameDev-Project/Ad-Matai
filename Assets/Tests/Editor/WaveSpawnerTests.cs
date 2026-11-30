using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class WaveSpawnerTests : IsolatedGameTests
{
    private WaveSpawner spawner;
    private Random.State randomState;

    [SetUp]
    public void SetUpSpawner()
    {
        randomState = Random.state;
        Random.InitState(173);
        spawner = GameTestTools.Object("Spawner").AddComponent<WaveSpawner>();
        spawner.enabled = false;
        GameTestTools.Set(spawner, "redTargetPrefab", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/RedTarget.prefab"));
        GameTestTools.Set(spawner, "greenTargetPrefab", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/GreenTarget.prefab"));
    }

    [TearDown] public void RestoreRandom() => Random.state = randomState;

    [Test]
    public void ConfigureRound_ClampsInvalidInspectorValues()
    {
        spawner.ConfigureRound(-2, -4, 2f, -1f, 0, false);
        Assert.That(GameTestTools.Get<int>(spawner, "minTargetsPerWave"), Is.EqualTo(1));
        Assert.That(GameTestTools.Get<int>(spawner, "maxTargetsPerWave"), Is.EqualTo(1));
        Assert.That(GameTestTools.Get<float>(spawner, "greenPenaltyChance"), Is.EqualTo(1));
        Assert.That(GameTestTools.Get<float>(spawner, "delayBetweenWaves"), Is.Zero);
        Assert.That(spawner.TargetScoreToPass, Is.EqualTo(1));
        Assert.That(GameTestTools.Get<bool>(spawner, "useRemoteConfig"), Is.False);
    }

    [Test]
    public void ConfigureRound_KeepsValidValuesAndRemoteChoice()
    {
        spawner.ConfigureRound(3, 5, 0.4f, 0.15f, 450, true);
        Assert.That(GameTestTools.Get<int>(spawner, "minTargetsPerWave"), Is.EqualTo(3));
        Assert.That(GameTestTools.Get<int>(spawner, "maxTargetsPerWave"), Is.EqualTo(5));
        Assert.That(GameTestTools.Get<float>(spawner, "greenPenaltyChance"), Is.EqualTo(0.4f));
        Assert.That(GameTestTools.Get<float>(spawner, "delayBetweenWaves"), Is.EqualTo(0.15f));
        Assert.That(spawner.TargetScoreToPass, Is.EqualTo(450));
        Assert.That(GameTestTools.Get<bool>(spawner, "useRemoteConfig"), Is.True);
    }

    [Test]
    public void ConfigureRound_NegativeGreenChanceBecomesZero()
    {
        spawner.ConfigureRound(2, 1, -1f, 1f, 100, false);
        Assert.That(GameTestTools.Get<int>(spawner, "maxTargetsPerWave"), Is.EqualTo(2));
        Assert.That(GameTestTools.Get<float>(spawner, "greenPenaltyChance"), Is.Zero);
    }

    [Test] public void EmptyWave_IsAlreadyCleared() => Assert.That(spawner.AllRedTargetsCleared(), Is.True);

    [Test]
    public void TutorialWave_OnlyFinishesAfterEveryRedIsRemoved()
    {
        var first = spawner.SpawnTutorialRedTarget(new Vector2(-2, 1));
        var second = spawner.SpawnTutorialRedTarget(new Vector2(2, 1));
        var green = spawner.SpawnTutorialGreenTarget(Vector2.zero);
        Assert.That(first.IsPenaltyTarget, Is.False);
        Assert.That(green.IsPenaltyTarget, Is.True);
        Assert.That(first.transform.position, Is.EqualTo(new Vector3(-2, 1, 0)));
        Assert.That(spawner.AllRedTargetsCleared(), Is.False);
        Object.DestroyImmediate(first.gameObject);
        Assert.That(spawner.AllRedTargetsCleared(), Is.False);
        Object.DestroyImmediate(second.gameObject);
        Assert.That(spawner.AllRedTargetsCleared(), Is.True, "A green target must not block the next wave.");
    }

    [Test]
    public void RandomPositions_StayInsideConfiguredBounds()
    {
        GameTestTools.Set(spawner, "spawnCenter", new Vector2(4, -3));
        GameTestTools.Set(spawner, "spawnAreaSize", new Vector2(10, 6));
        for (int i = 0; i < 100; i++)
        {
            var position = (Vector3)GameTestTools.Call(spawner, "GetValidSpawnPosition");
            Assert.That(position.x, Is.InRange(-1f, 9f));
            Assert.That(position.y, Is.InRange(-6f, 0f));
            Assert.That(position.z, Is.Zero);
        }
    }

    [Test]
    public void RandomPositions_AvoidColliderWhenFreeSpaceExists()
    {
        var obstacle = GameTestTools.Object("Existing target").AddComponent<CircleCollider2D>();
        obstacle.radius = 1;
        Physics2D.SyncTransforms();
        for (int i = 0; i < 30; i++)
        {
            var position = (Vector3)GameTestTools.Call(spawner, "GetValidSpawnPosition");
            Assert.That(Physics2D.OverlapCircle(position, 1.5f), Is.Null);
        }
    }

    [Test]
    public void SaturatedArena_FallbackStillReturnsPositionInsideBounds()
    {
        // Current implementation has a bounded retry count, not a guarantee
        // of separation when the entire arena is blocked.
        var obstacle = GameTestTools.Object("Full arena").AddComponent<BoxCollider2D>();
        obstacle.size = new Vector2(100, 100);
        GameTestTools.Set(spawner, "maxSpawnAttempts", 2);
        Physics2D.SyncTransforms();
        var position = (Vector3)GameTestTools.Call(spawner, "GetValidSpawnPosition");
        Assert.That(position.x, Is.InRange(-7.5f, 7.5f));
        Assert.That(position.y, Is.InRange(-3f, 3f));
    }
}
