using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AdMatai.OnlineShootingRange
{
    // Presents the connection state. Fusion and room ownership stay in the room components.
    public class OnlineRoomView : MonoBehaviour
    {
        [SerializeField] private OnlineRoomConnection connection;
        [SerializeField] private GameObject entryPanel;
        [SerializeField] private GameObject waitingPanel;
        [SerializeField] private TMP_InputField nicknameInput;
        [SerializeField] private TMP_InputField codeInput;
        [SerializeField] private Button createButton;
        [SerializeField] private Button joinButton;
        [SerializeField] private Button leaveButton;
        [SerializeField] private Button copyButton;
        [SerializeField] private Button startButton;
        [SerializeField] private GameObject[] lobbyDecorations;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text roomCodeText;
        [SerializeField] private TMP_Text playerCountText;
        [SerializeField] private TMP_Text waitingHintText;
        [SerializeField] private TMP_Text[] playerNames;
        [SerializeField] private TMP_Text[] playerBadges;
        [SerializeField] private Image[] playerRows;

        private void Awake()
        {
            createButton.onClick.AddListener(CreateRoom);
            joinButton.onClick.AddListener(JoinRoom);
            leaveButton.onClick.AddListener(LeaveRoom);
            copyButton.onClick.AddListener(CopyCode);
            startButton.onClick.AddListener(StartRound);
            nicknameInput.onValueChanged.AddListener(OnInputChanged);
            codeInput.onValueChanged.AddListener(OnInputChanged);
        }

        private void OnEnable()
        {
            connection.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => connection.Changed -= Refresh;

        private async void CreateRoom() => await connection.CreateRoomAsync(nicknameInput.text);
        private async void JoinRoom() => await connection.JoinRoomAsync(nicknameInput.text, codeInput.text);
        private async void LeaveRoom() => await connection.LeaveRoomAsync();
        private void OnInputChanged(string value) => Refresh();
        private void StartRound()
        {
            if (connection.Roster != null && connection.Roster.Round != null)
                connection.Roster.Round.RPC_StartRound();
        }

        private void CopyCode()
        {
            GUIUtility.systemCopyBuffer = connection.RoomCode;
            statusText.text = "קוד החדר הועתק.";
        }

        public void Refresh()
        {
            bool inRoom = connection.IsInRoom;
            bool busy = connection.IsBusy;
            var round = connection.Roster != null ? connection.Roster.Round : null;
            bool lobby = round == null || round.Phase == OnlineRangePhase.Waiting;
            entryPanel.SetActive(!inRoom);
            waitingPanel.SetActive(inRoom && lobby);
            foreach (var decoration in lobbyDecorations) decoration.SetActive(!inRoom || lobby);
            nicknameInput.interactable = !busy;
            codeInput.interactable = !busy;
            bool validNickname = OnlineRoomConnection.IsValidNickname(nicknameInput.text);
            createButton.interactable = !busy && validNickname;
            joinButton.interactable = !busy && validNickname && OnlineRoomConnection.IsValidCode(codeInput.text);
            leaveButton.interactable = !busy;
            copyButton.interactable = !busy && inRoom;
            startButton.interactable = !busy && round != null && round.IsLeader && round.CanStart;
            statusText.text = connection.StatusMessage;
            statusText.color = connection.HasError ? new Color32(255, 172, 142, 255) : new Color32(242, 229, 184, 255);
            if (!inRoom) return;

            roomCodeText.text = connection.RoomCode;
            var players = connection.Roster.Players;
            playerCountText.text = $"{players.Count} / {OnlineRoomConnection.MaximumPlayers}";
            waitingHintText.text = players.Count < 2 ? "מחכים לחבר נוסף במטווח..." : round != null && round.IsLeader ? "כולם כאן? אפשר להתחיל את המטווח!" : "ממתינים למוביל החדר שיתחיל את המשחק.";
            for (int index = 0; index < playerNames.Length; index++)
            {
                bool occupied = index < players.Count;
                string nickname = occupied ? players[index].Nickname.ToString() : "מקום פנוי";
                playerNames[index].isRightToLeftText = !occupied || ContainsHebrew(nickname);
                playerNames[index].text = nickname;
                bool localPlayer = occupied && players[index].Object.StateAuthority == connection.Runner.LocalPlayer;
                playerBadges[index].text = !occupied ? "" : localPlayer ? "אתם" : "מחובר";
                playerRows[index].color = occupied ? new Color32(73, 83, 49, 255) : new Color32(37, 44, 31, 230);
            }
        }

        private static bool ContainsHebrew(string text)
        {
            foreach (char character in text)
                if (character >= '\u0590' && character <= '\u05ff') return true;
            return false;
        }
    }
}
