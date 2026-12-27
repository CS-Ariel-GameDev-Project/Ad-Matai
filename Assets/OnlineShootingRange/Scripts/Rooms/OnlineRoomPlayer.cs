using Fusion;

namespace AdMatai.OnlineShootingRange
{
    // One small network object per participant. Names also reach players who join later.
    public class OnlineRoomPlayer : NetworkBehaviour
    {
        [Networked] public NetworkString<_32> Nickname { get; set; }

        private OnlineRoomRoster roster;
        private string lastNickname;

        public override void Spawned()
        {
            roster = Runner.GetComponent<OnlineRoomRoster>();
            lastNickname = Nickname.ToString();
            roster.Register(this);
        }

        public override void Render()
        {
            string currentNickname = Nickname.ToString();
            if (lastNickname == currentNickname) return;

            lastNickname = currentNickname;
            roster.Refresh();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (roster != null) roster.Unregister(this);
        }
    }
}
