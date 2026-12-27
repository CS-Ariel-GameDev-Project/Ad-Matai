using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Fusion;
using Fusion.Photon.Realtime;
using UnityEngine;

namespace AdMatai.OnlineShootingRange
{
    // Owns one Fusion connection. The original game's login and progress are not involved.
    public class OnlineRoomConnection : MonoBehaviour
    {
        public const int MaximumPlayers = 4;
        public const int CodeLength = 6;
        private const string CodeCharacters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        [Header("Room settings")]
        [SerializeField] private NetworkObject playerPrefab;
        [SerializeField] private NetworkObject roundPrefab;
        [Tooltip("All players must use the same region to find a room by code.")]
        [SerializeField] private string region = "eu";
        [SerializeField] private string appVersion = "shooting-range-online-v1";

        private NetworkRunner runner;
        private CancellationTokenSource connectionTimeout;

        public NetworkRunner Runner => runner;
        public OnlineRoomRoster Roster { get; private set; }
        public bool IsBusy { get; private set; }
        public bool IsInRoom { get; private set; }
        public string RoomCode { get; private set; } = "";
        public string StatusMessage { get; private set; } = "";
        public bool HasError { get; private set; }
        public event Action Changed;

        public Task<bool> CreateRoomAsync(string nickname) => ConnectAsync(nickname, GenerateCode(), true);
        public Task<bool> JoinRoomAsync(string nickname, string code) => ConnectAsync(nickname, code, false);

        public static string NormalizeCode(string code) => (code ?? "").Trim().ToUpperInvariant();

        public static bool IsValidCode(string code)
        {
            string normalized = NormalizeCode(code);
            return normalized.Length == CodeLength && normalized.All(character => CodeCharacters.Contains(character));
        }

        public static bool IsValidNickname(string nickname)
        {
            string trimmed = (nickname ?? "").Trim();
            return trimmed.Length >= 2 && trimmed.Length <= 16 && trimmed.All(character =>
                char.IsLetterOrDigit(character) || character == ' ' || character == '_' || character == '-' || character == '.');
        }

        private static string GenerateCode()
        {
            return new string(Enumerable.Range(0, CodeLength)
                .Select(_ => CodeCharacters[UnityEngine.Random.Range(0, CodeCharacters.Length)]).ToArray());
        }

        // Joining never creates a room: a mistyped code must report an error instead.
        private async Task<bool> ConnectAsync(string nickname, string code, bool createRoom)
        {
            if (IsBusy || IsInRoom) return false;
            if (!IsValidNickname(nickname)) return Fail("בחרו שם של 2–16 תווים: אותיות, מספרים, רווח או ._- בלבד.");
            if (!IsValidCode(code)) return Fail("קוד החדר צריך להכיל 6 אותיות או ספרות.");
            if (playerPrefab == null) return Fail("חסר חיבור לרכיב השחקן של החדר.");

            var settings = PhotonAppSettings.Global.AppSettings.GetCopy();
            if (string.IsNullOrWhiteSpace(settings.AppIdFusion))
                return Fail("חיבור האונליין עדיין לא הוגדר. חסר מזהה אפליקציית Photon.");

            IsBusy = true;
            SetStatus(createRoom ? "יוצרים חדר..." : "מצטרפים לחדר...");
            try
            {
                // A stopped runner cannot be reused; each attempt receives a fresh instance.
                var session = new GameObject("OnlineRoomSession");
                Roster = session.AddComponent<OnlineRoomRoster>();
                Roster.Changed += NotifyChanged;
                var events = session.AddComponent<NetworkEvents>();
                events.PlayerLeft = new NetworkEvents.PlayerEvent();
                events.OnShutdown = new NetworkEvents.ShutdownEvent();
                events.PlayerLeft.AddListener(OnPlayerLeft);
                events.OnShutdown.AddListener(OnShutdown);
                runner = session.AddComponent<NetworkRunner>();
                runner.ProvideInput = false;
                runner.AddCallbacks(events);

                settings.FixedRegion = region;
                settings.AppVersion = appVersion;
                connectionTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(25));
                var result = await runner.StartGame(new StartGameArgs
                {
                    GameMode = GameMode.Shared,
                    SessionName = NormalizeCode(code),
                    PlayerCount = MaximumPlayers,
                    IsOpen = true,
                    IsVisible = false,
                    EnableClientSessionCreation = createRoom,
                    CustomPhotonAppSettings = settings,
                    StartGameCancellationToken = connectionTimeout.Token
                });

                if (!result.Ok)
                {
                    await CloseSessionAsync();
                    return Fail(MessageFor(result.ShutdownReason));
                }

                var localPlayer = await runner.SpawnAsync(playerPrefab, inputAuthority: runner.LocalPlayer,
                    onBeforeSpawned: (_, player) => player.GetComponent<OnlineRoomPlayer>().Nickname = nickname.Trim());
                // Shared mode allows each client to register only its own player object.
                runner.SetPlayerObject(runner.LocalPlayer, localPlayer);
                if (runner.IsSharedModeMasterClient && roundPrefab != null)
                    await runner.SpawnAsync(roundPrefab);
                RoomCode = runner.SessionInfo.Name;
                IsInRoom = true;
                SetStatus("החדר פתוח. שתפו את הקוד עם החברים.");
                return true;
            }
            catch (Exception exception)
            {
                await CloseSessionAsync();
                Debug.LogWarning($"Online room connection failed: {exception}", this);
                return Fail("לא הצלחנו להתחבר. בדקו את החיבור ונסו שוב.");
            }
            finally
            {
                connectionTimeout?.Dispose();
                connectionTimeout = null;
                IsBusy = false;
                NotifyChanged();
            }
        }

        public async Task LeaveRoomAsync()
        {
            if (IsBusy || !IsInRoom) return;
            IsBusy = true;
            SetStatus("יוצאים מהחדר...");
            try
            {
                await CloseSessionAsync();
                SetStatus("יצאתם מהחדר.");
            }
            finally
            {
                IsBusy = false;
                NotifyChanged();
            }
        }

        private async Task CloseSessionAsync()
        {
            var previousRunner = runner;
            runner = null;
            IsInRoom = false;
            RoomCode = "";
            if (Roster != null) Roster.Changed -= NotifyChanged;
            Roster = null;
            if (previousRunner != null)
            {
                await previousRunner.Shutdown(destroyGameObject: false);
                if (previousRunner != null) Destroy(previousRunner.gameObject);
            }
        }

        private void OnPlayerLeft(NetworkRunner session, PlayerRef player)
        {
            if (session == runner && Roster != null) Roster.Remove(player);
        }

        private void OnShutdown(NetworkRunner session, ShutdownReason reason)
        {
            if (session != runner || IsBusy) return;
            IsInRoom = false;
            RoomCode = "";
            if (Roster != null) Roster.Changed -= NotifyChanged;
            Roster = null;
            runner = null;
            Fail("החיבור לחדר נותק. אפשר להצטרף מחדש עם אותו קוד.");
        }

        private bool Fail(string message)
        {
            SetStatus(message, true);
            return false;
        }

        private void SetStatus(string message, bool error = false)
        {
            StatusMessage = message;
            HasError = error;
            NotifyChanged();
        }

        private static string MessageFor(ShutdownReason reason)
        {
            switch (reason)
            {
                case ShutdownReason.GameNotFound: return "לא נמצא חדר עם הקוד הזה. בדקו את הקוד ונסו שוב.";
                case ShutdownReason.GameIsFull: return "החדר מלא. יכולים להצטרף אליו עד ארבעה שחקנים.";
                case ShutdownReason.GameClosed: return "החדר סגור כרגע להצטרפות.";
                case ShutdownReason.InvalidAuthentication: return "הגדרות החיבור ל־Photon אינן תקינות.";
                default: return "לא הצלחנו להתחבר לחדר. בדקו את החיבור ונסו שוב.";
            }
        }

        private void NotifyChanged() => Changed?.Invoke();

        private void OnDestroy()
        {
            connectionTimeout?.Cancel();
            if (Roster != null) Roster.Changed -= NotifyChanged;
            if (runner != null) _ = runner.Shutdown();
        }
    }
}
