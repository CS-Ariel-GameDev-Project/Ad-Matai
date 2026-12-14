using NUnit.Framework;
using UnityEngine;

public class PlayerProgressStoreTests : IsolatedGameTests
{
    [Test]
    public void Rewards_KeepOverflowAndRequireCollectingTheRank()
    {
        PlayerProgressStore.SaveProgress(SoldierRank.Turai, 90);
        PlayerProgressStore.AddExperience(50);
        Assert.That(PlayerProgressStore.Rank, Is.EqualTo(SoldierRank.Turai));
        Assert.That(PlayerProgressStore.Experience, Is.EqualTo(140));
        Assert.That(PlayerProgressStore.HasPendingPromotion, Is.True);
        Assert.That(PlayerProgressStore.CollectPromotion(), Is.True);
        Assert.That(PlayerProgressStore.Rank, Is.EqualTo(SoldierRank.RavTurai));
        Assert.That(PlayerProgressStore.Experience, Is.EqualTo(40));
        Assert.That(PlayerProgressStore.CollectPromotion(), Is.False);
    }

    [Test]
    public void OneThousandExperience_CoversAllRanksAndDischargeAtPersonnel()
    {
        PlayerProgressStore.AddExperience(100);
        Assert.That(PlayerProgressStore.CollectPromotion(), Is.True);
        PlayerProgressStore.AddExperience(200);
        Assert.That(PlayerProgressStore.CollectPromotion(), Is.True);
        PlayerProgressStore.AddExperience(300);
        Assert.That(PlayerProgressStore.CollectPromotion(), Is.True);
        Assert.That(PlayerProgressStore.Rank, Is.EqualTo(SoldierRank.SamalRishon));
        PlayerProgressStore.AddExperience(400);
        Assert.That(PlayerProgressStore.CollectPromotion(), Is.False);
        Assert.That(PlayerProgressStore.CollectDischarge(), Is.True);
        Assert.That(PlayerProgressStore.IsReleased, Is.True);
        Assert.That(PlayerProgressStore.HasPendingPromotion, Is.False);
        Assert.That(PlayerProgressStore.CollectDischarge(), Is.False);
    }

    [Test]
    public void BaseData_LoadsSavedProgressAndSavesExplicitChanges()
    {
        PlayerProgressStore.SaveProgress(SoldierRank.Samal, 125);
        var root = new GameObject("ProgressPersistenceTest");
        try
        {
            var model = root.AddComponent<PlayerExperience>();
            var persistence = root.AddComponent<PlayerExperiencePersistence>();
            // Edit mode does not call ordinary MonoBehaviour lifecycle methods.
            GameTestTools.Call(persistence, "Awake");
            GameTestTools.Call(persistence, "OnEnable");
            Assert.That(model.Rank, Is.EqualTo(SoldierRank.Samal));
            Assert.That(model.Experience, Is.EqualTo(125));
            model.AddExperience(10);
            Assert.That(PlayerProgressStore.Experience, Is.EqualTo(135));
        }
        finally { Object.DestroyImmediate(root); }
    }
}
