using Fusion;
using UnityEngine;

namespace AdMatai.OnlineShootingRange
{
    public struct OnlineRangeTargetState : INetworkStruct
    {
        public int Id;
        public Vector2 Position;
        public NetworkBool Green;
        public NetworkBool Active;
        public int HitSlot;
    }

    // Generates each wave once on the authority, then replicates it to every participant.
    public class OnlineRangeWaveSpawner : NetworkBehaviour
    {
        public const int MaximumTargets = 12;
        [SerializeField] private OnlineRangeRound round;
        [SerializeField, Range(2, MaximumTargets)] private int minimumTargets = 8;
        [SerializeField, Range(2, MaximumTargets)] private int maximumTargets = 12;
        [SerializeField, Range(0f, 1f)] private float greenChance = 0.25f;
        [SerializeField, Min(0.05f)] private float delayBetweenWaves = 0.2f;
        [SerializeField, Min(0.5f)] private float waveLifetime = 2.6f;
        [SerializeField] private Vector2 spawnCenter = new Vector2(0f, 100f);
        [SerializeField] private Vector2 spawnArea = new Vector2(1460f, 320f);
        [SerializeField, Min(1f)] private float minimumTargetDistance = 170f;

        [Networked, Capacity(MaximumTargets)] public NetworkArray<OnlineRangeTargetState> Targets => default;
        [Networked] public TickTimer WaveTimer { get; private set; }
        [Networked] public NetworkBool HasWave { get; private set; }
        [Networked] private int NextTargetId { get; set; }

        public override void FixedUpdateNetwork()
        {
            if (!Object.HasStateAuthority || round.Phase != OnlineRangePhase.Playing) return;
            if (!HasWave)
            {
                if (WaveTimer.ExpiredOrNotRunning(Runner)) SpawnWave();
                return;
            }
            bool redRemaining = false;
            for (int index = 0; index < Targets.Length; index++)
                if (Targets[index].Active && !Targets[index].Green) redRemaining = true;

            if (redRemaining && !WaveTimer.Expired(Runner)) return;
            ClearTargets();
            WaveTimer = TickTimer.CreateFromSeconds(Runner, delayBetweenWaves);
        }

        public void ResetWaves()
        {
            ClearTargets();
            WaveTimer = TickTimer.None;
        }

        public void ClearTargets()
        {
            for (int index = 0; index < Targets.Length; index++)
            {
                var target = Targets[index];
                if (!target.Active) continue;
                target.Active = false;
                target.HitSlot = -1;
                Targets.Set(index, target);
            }
            HasWave = false;
        }

        private void SpawnWave()
        {
            // Free positions keep each wave different; spacing prevents overlapping targets.
            Vector2[] positions = new Vector2[MaximumTargets];
            int placedCount = 0;
            int count = Random.Range(Mathf.Clamp(minimumTargets, 2, MaximumTargets),
                Mathf.Clamp(maximumTargets, minimumTargets, MaximumTargets) + 1);
            for (int index = 0; index < Targets.Length; index++)
            {
                if (index >= count || !TryFindPosition(positions, placedCount, out Vector2 position))
                {
                    Targets.Set(index, default);
                    continue;
                }
                positions[placedCount++] = position;
                Targets.Set(index, new OnlineRangeTargetState
                {
                    Id = ++NextTargetId, Position = position,
                    Green = index >= 3 && Random.value < greenChance,
                    Active = true, HitSlot = -1
                });
            }
            HasWave = true;
            WaveTimer = TickTimer.CreateFromSeconds(Runner, waveLifetime);
        }

        private bool TryFindPosition(Vector2[] positions, int count, out Vector2 position)
        {
            for (int attempt = 0; attempt < 200; attempt++)
            {
                position = spawnCenter + new Vector2(
                    Random.Range(-spawnArea.x * 0.5f, spawnArea.x * 0.5f),
                    Random.Range(-spawnArea.y * 0.5f, spawnArea.y * 0.5f));
                bool clear = true;
                for (int index = 0; index < count; index++)
                    if ((positions[index] - position).sqrMagnitude < minimumTargetDistance * minimumTargetDistance)
                    { clear = false; break; }
                if (clear) return true;
            }
            // A crowded wave may contain one fewer target, rather than overlapping sprites.
            position = default;
            return false;
        }

        // Changing Active before awarding points makes two simultaneous claims mutually exclusive.
        public bool TryClaimTarget(int targetId, int playerSlot, out bool green)
        {
            green = false;
            if (!Object.HasStateAuthority || targetId <= 0 || !HasWave || WaveTimer.Expired(Runner)) return false;
            for (int index = 0; index < Targets.Length; index++)
            {
                var target = Targets[index];
                if (target.Id != targetId || !target.Active) continue;
                green = target.Green;
                target.Active = false;
                target.HitSlot = playerSlot;
                Targets.Set(index, target);
                return true;
            }
            return false;
        }
    }
}
