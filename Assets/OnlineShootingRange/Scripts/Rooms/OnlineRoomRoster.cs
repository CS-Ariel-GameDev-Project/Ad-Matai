using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace AdMatai.OnlineShootingRange
{
    // Keeps the room's current participants together, without handling menus or connections.
    public class OnlineRoomRoster : MonoBehaviour
    {
        private readonly List<OnlineRoomPlayer> players = new List<OnlineRoomPlayer>();

        public IReadOnlyList<OnlineRoomPlayer> Players => players;
        public OnlineRangeRound Round { get; private set; }
        public event Action Changed;

        public void SetRound(OnlineRangeRound round)
        {
            Round = round;
            Refresh();
        }

        public void Register(OnlineRoomPlayer player)
        {
            if (players.Contains(player)) return;
            players.Add(player);
            players.Sort((first, second) => first.Object.StateAuthority.PlayerId.CompareTo(second.Object.StateAuthority.PlayerId));
            Refresh();
        }

        public void Unregister(OnlineRoomPlayer player)
        {
            if (players.Remove(player)) Refresh();
        }

        // Remove a disconnected participant immediately, even before its object despawns.
        public void Remove(PlayerRef player)
        {
            players.RemoveAll(entry => entry == null || entry.Object.StateAuthority == player);
            Refresh();
        }

        public void Refresh() => Changed?.Invoke();
    }
}
