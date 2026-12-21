using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using UnityEngine;

// Loads one player's checkpoints into the existing local progress readers.
// All writes to that player run in order, including an explicit new-game reset.
public static class CloudProgress
{
    private const string SaveKey = "ad_matai_progress_v1";
    private const string UsernameKey = "username";
    private const string RankKey = "rank";
    private const string ExperienceKey = "xp";
    private const string TutorialsKey = "tutorials_completed";
    private static readonly SemaphoreSlim WriteGate = new SemaphoreSlim(1);
    private static string playerId;
    private static string writeLock;

    [Serializable]
    private class Checkpoint
    {
        public int rank;
        public int experience;
        public int weeks;
        public bool introductionSeen;
        public bool released;
        public int tutorials;

        public static Checkpoint Capture()
        {
            var checkpoint = new Checkpoint
            {
                rank = (int)PlayerProgressStore.Rank,
                experience = PlayerProgressStore.Experience,
                weeks = PlayerProgressStore.CompletedWeeks,
                introductionSeen = PlayerProgressStore.HasSeenIntroduction,
                released = PlayerProgressStore.IsReleased
            };

            foreach (MinigameId game in Enum.GetValues(typeof(MinigameId)))
                if (GameProgress.HasCompletedTutorial(game))
                    checkpoint.tutorials |= 1 << (int)game;
            return checkpoint;
        }

        public void Apply()
        {
            PlayerPrefs.SetInt(PlayerProgressStore.RankKey, Mathf.Clamp(rank, 0, 3));
            PlayerPrefs.SetInt(PlayerProgressStore.ExperienceKey, Mathf.Max(0, experience));
            PlayerPrefs.SetInt(PlayerProgressStore.CompletedWeeksKey, Mathf.Max(0, weeks));
            PlayerPrefs.SetInt(PlayerProgressStore.IntroductionSeenKey, introductionSeen ? 1 : 0);
            PlayerPrefs.SetInt(PlayerProgressStore.ReleasedKey, released ? 1 : 0);
            foreach (MinigameId game in Enum.GetValues(typeof(MinigameId)))
                PlayerPrefs.SetInt(GameProgress.TutorialKey(game), (tutorials >> (int)game) & 1);
            PlayerPrefs.Save();
        }

        // The dashboard shows a readable summary alongside the full checkpoint.
        public Dictionary<string, object> DashboardStats()
        {
            string rankName = (SoldierRank)rank switch
            {
                SoldierRank.RavTurai => "רב״ט",
                SoldierRank.Samal => "סמל",
                SoldierRank.SamalRishon => "סמ״ר",
                _ => "טוראי"
            };

            var completed = new List<string>();
            if (Completed(MinigameId.ShootingRange)) completed.Add("מטווח");
            if (Completed(MinigameId.Kitchen)) completed.Add("מטבח");
            if (Completed(MinigameId.GuardDuty)) completed.Add("ש״ג");
            if (Completed(MinigameId.Marching)) completed.Add("רחבת מסדרים");

            return new Dictionary<string, object>
            {
                { RankKey, rankName },
                { ExperienceKey, Mathf.Max(0, experience) },
                { TutorialsKey, completed.Count == 0 ? "טרם הושלמו הדרכות" : string.Join(", ", completed) }
            };
        }

        private bool Completed(MinigameId game) => (tutorials & (1 << (int)game)) != 0;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        playerId = null;
        writeLock = null;
    }

    public static async Task UnbindAsync()
    {
        await WriteGate.WaitAsync();
        try { ResetSession(); }
        finally { WriteGate.Release(); }
    }

    public static async Task LoadAsync(string username)
    {
        var authentication = AuthenticationService.Instance;
        string requestedPlayer = authentication.PlayerId;
        var records = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string>
            { SaveKey, UsernameKey, RankKey, ExperienceKey, TutorialsKey });
        if (!authentication.IsSignedIn || authentication.PlayerId != requestedPlayer)
            throw new InvalidOperationException("The account changed while loading progress.");

        bool exists = records.TryGetValue(SaveKey, out Item item);
        Checkpoint checkpoint = exists
            ? JsonUtility.FromJson<Checkpoint>(item.Value.GetAs<string>())
            : new Checkpoint();
        if (checkpoint == null)
            throw new InvalidOperationException("Saved progress could not be read.");

        checkpoint.Apply();
        playerId = requestedPlayer;
        writeLock = exists ? item.WriteLock : null;

        // Fill summary fields on the next login for accounts created before they existed.
        var summary = checkpoint.DashboardStats();
        summary.Add(UsernameKey, username);
        var missing = new Dictionary<string, object>();
        foreach (var field in summary)
            if (!records.ContainsKey(field.Key))
                missing.Add(field.Key, field.Value);
        if (missing.Count == 0) return;

        try { await CloudSaveService.Instance.Data.Player.SaveAsync(missing); }
        catch (Exception error) { Debug.LogWarning($"Cloud summary could not initialize: {error.Message}"); }
    }

    // Called after tutorial completion, a finished week, or a promotion.
    public static async void SaveCheckpoint()
    {
        if (playerId == null) return;
        try { await WriteAsync(Checkpoint.Capture()); }
        catch (Exception error) { Debug.LogWarning($"Cloud checkpoint was not saved: {error.Message}"); }
    }

    public static Task ResetAsync()
    {
        return playerId == null ? Task.CompletedTask : WriteAsync(new Checkpoint());
    }

    private static async Task WriteAsync(Checkpoint checkpoint)
    {
        string targetPlayer = playerId;
        await WriteGate.WaitAsync();
        try
        {
            var authentication = AuthenticationService.Instance;
            if (targetPlayer != playerId || !authentication.IsSignedIn || authentication.PlayerId != targetPlayer)
                throw new InvalidOperationException("The account changed before progress could be saved.");

            var values = new Dictionary<string, SaveItem>
            {
                { SaveKey, new SaveItem(JsonUtility.ToJson(checkpoint), writeLock) }
            };
            foreach (var stat in checkpoint.DashboardStats())
                values.Add(stat.Key, new SaveItem(stat.Value, null));
            var locks = await CloudSaveService.Instance.Data.Player.SaveAsync(values);
            writeLock = locks[SaveKey];
        }
        finally
        {
            WriteGate.Release();
        }
    }
}
