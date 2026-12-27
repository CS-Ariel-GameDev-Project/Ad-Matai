using Fusion;
using UnityEngine;

namespace AdMatai.OnlineShootingRange
{
    public enum OnlineRangePhase { Waiting, Countdown, Playing, Finished }

    // Scores belong to the shared round, so a client cannot award itself points.
    public struct OnlineRangePlayerState : INetworkStruct
    {
        public PlayerRef Player;
        public NetworkString<_32> Nickname;
        public NetworkBool Connected;
        public int Score;
        public int Shots;
        public TickTimer ShotCooldown;
    }

    // The room leader owns the clock, participants and hit decisions for one round.
    public class OnlineRangeRound : NetworkBehaviour
    {
        [Header("Round settings")]
        [SerializeField, Min(1f)] private float roundDuration = 30f;
        [SerializeField, Min(1f)] private float countdownDuration = 3f;
        [SerializeField] private int redTargetPoints = 10;
        [SerializeField] private int greenTargetPoints = -10;
        [SerializeField, Min(0.01f)] private float minimumShotInterval = 0.08f;
        [SerializeField] private OnlineRangeWaveSpawner waveSpawner;

        [Networked] public OnlineRangePhase Phase { get; private set; }
        [Networked] public TickTimer PhaseTimer { get; private set; }
        [Networked] public int RoundNumber { get; private set; }
        [Networked] public NetworkBool WasCancelled { get; private set; }
        [Networked, Capacity(4)] public NetworkArray<OnlineRangePlayerState> Players => default;

        private OnlineRoomRoster roster;
        private OnlineRangePhase lastPhase;
        private int lastConnectedCount = -1;
        private bool lastLeader;

        public OnlineRangeWaveSpawner WaveSpawner => waveSpawner;
        public float SecondsRemaining => PhaseTimer.RemainingTime(Runner) ?? 0f;
        public bool IsLeader => Object.HasStateAuthority;
        public bool CanStart
        {
            get
            {
                int joined = 0;
                foreach (var player in Runner.ActivePlayers) joined++;
                return Phase == OnlineRangePhase.Waiting && ConnectedCount >= 2 && ConnectedCount == joined;
            }
        }

        public int ConnectedCount
        {
            get
            {
                int count = 0;
                for (int index = 0; index < Players.Length; index++)
                    if (Players[index].Connected) count++;
                return count;
            }
        }

        public override void Spawned()
        {
            roster = Runner.GetComponent<OnlineRoomRoster>();
            roster.SetRound(this);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (roster != null && roster.Round == this) roster.SetRound(null);
        }

        public override void FixedUpdateNetwork()
        {
            if (!Object.HasStateAuthority) return;
            SynchronizePlayers();
            if (Phase != OnlineRangePhase.Countdown && Phase != OnlineRangePhase.Playing) return;

            if (ConnectedCount < 2)
            {
                FinishRound(true);
                return;
            }

            if (!PhaseTimer.Expired(Runner)) return;
            if (Phase == OnlineRangePhase.Countdown)
            {
                Phase = OnlineRangePhase.Playing;
                PhaseTimer = TickTimer.CreateFromSeconds(Runner, roundDuration);
            }
            else FinishRound(false);
        }

        public override void Render()
        {
            if (Phase == lastPhase && ConnectedCount == lastConnectedCount && IsLeader == lastLeader) return;
            lastPhase = Phase;
            lastConnectedCount = ConnectedCount;
            lastLeader = IsLeader;
            roster.Refresh();
        }

        // Slots remain stable during a round, including a participant who disconnects.
        private void SynchronizePlayers()
        {
            for (int index = 0; index < Players.Length; index++)
            {
                var state = Players[index];
                if (state.Player == PlayerRef.None) continue;
                state.Connected = IsPlayerPresent(state.Player);
                if (!state.Connected && Phase == OnlineRangePhase.Waiting) state = default;
                Players.Set(index, state);
            }

            // Also include a join already accepted just before the leader closed the room.
            if (Phase == OnlineRangePhase.Finished) return;
            foreach (var player in roster.Players)
            {
                PlayerRef reference = player.Object.StateAuthority;
                if (FindSlot(reference) >= 0) continue;
                for (int index = 0; index < Players.Length; index++)
                {
                    if (Players[index].Player != PlayerRef.None) continue;
                    Players.Set(index, new OnlineRangePlayerState
                    {
                        Player = reference, Nickname = player.Nickname, Connected = true
                    });
                    break;
                }
            }
        }

        private bool IsPlayerPresent(PlayerRef player)
        {
            foreach (var activePlayer in Runner.ActivePlayers)
                if (activePlayer == player) return true;
            return false;
        }

        public int FindSlot(PlayerRef player)
        {
            for (int index = 0; index < Players.Length; index++)
                if (Players[index].Player == player && player != PlayerRef.None) return index;
            return -1;
        }

        // Only the current leader can start. The second check also protects the RPC itself.
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_StartRound(RpcInfo info = default)
        {
            if (info.Source != Object.StateAuthority || !CanStart) return;
            SynchronizePlayers();
            if (!CanStart) return;
            for (int index = 0; index < Players.Length; index++)
            {
                var player = Players[index];
                player.Score = 0;
                player.Shots = 0;
                player.ShotCooldown = TickTimer.None;
                Players.Set(index, player);
            }
            WasCancelled = false;
            RoundNumber++;
            waveSpawner.ResetWaves();
            Runner.SessionInfo.IsOpen = false;
            Phase = OnlineRangePhase.Countdown;
            PhaseTimer = TickTimer.CreateFromSeconds(Runner, countdownDuration);
        }

        // The sender supplies a target ID, never a score or another player's identity.
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_Shoot(int targetId, int roundNumber, RpcInfo info = default)
        {
            if (Phase != OnlineRangePhase.Playing || PhaseTimer.Expired(Runner) || roundNumber != RoundNumber) return;
            int slot = FindSlot(info.Source);
            if (slot < 0) return;
            var player = Players[slot];
            if (!player.Connected || !player.ShotCooldown.ExpiredOrNotRunning(Runner)) return;

            player.Shots++;
            player.ShotCooldown = TickTimer.CreateFromSeconds(Runner, minimumShotInterval);
            if (waveSpawner.TryClaimTarget(targetId, slot, out bool green))
                player.Score += green ? greenTargetPoints : redTargetPoints;
            Players.Set(slot, player);
        }

        private void FinishRound(bool cancelled)
        {
            WasCancelled = cancelled;
            Phase = OnlineRangePhase.Finished;
            PhaseTimer = TickTimer.None;
            waveSpawner.ClearTargets();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ReturnToRoom(RpcInfo info = default)
        {
            if (info.Source != Object.StateAuthority || Phase != OnlineRangePhase.Finished) return;
            Phase = OnlineRangePhase.Waiting;
            Runner.SessionInfo.IsOpen = true;
        }
    }
}
