using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AdMatai.OnlineShootingRange
{
    // Connects the shared round to its HUD, targets and four independent soldier views.
    public class OnlineRangeView : MonoBehaviour
    {
        [SerializeField] private OnlineRoomConnection connection;
        [SerializeField] private GameObject playingPanel;
        [SerializeField] private GameObject resultsPanel;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text countdownText;
        [SerializeField] private TMP_Text countdownCaption;
        [SerializeField] private TMP_Text localScoreText;
        [SerializeField] private OnlineRangeShooterView[] soldiers;
        [SerializeField] private OnlineRangeTargetView[] targets;
        [SerializeField] private OnlineRangeResultsView resultsView;
        [SerializeField] private Button leaveButton;
        [SerializeField] private Button resultsLeaveButton;
        [SerializeField] private Button returnButton;
        [SerializeField] private AudioSource effectsSource;
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioClip shotClip;
        [SerializeField] private AudioClip greenHitClip;

        private float nextLocalShot;
        private int previousLocalScore;
        private int observedRound = -1;
        public OnlineRangeRound Round => connection.IsInRoom && connection.Roster != null ? connection.Roster.Round : null;

        private void Awake()
        {
            leaveButton.onClick.AddListener(LeaveRoom);
            resultsLeaveButton.onClick.AddListener(LeaveRoom);
            returnButton.onClick.AddListener(ReturnToRoom);
        }

        private void Update()
        {
            var round = Round;
            bool available = round != null && round.Object != null && round.Object.IsValid;
            bool playing = available && (round.Phase == OnlineRangePhase.Countdown || round.Phase == OnlineRangePhase.Playing);
            bool finished = available && round.Phase == OnlineRangePhase.Finished;
            playingPanel.SetActive(playing);
            resultsPanel.SetActive(finished);
            if (musicSource != null)
            {
                if (playing && !musicSource.isPlaying) musicSource.Play();
                else if (!playing && musicSource.isPlaying) musicSource.Stop();
            }
            if (finished) resultsView.Display(round);
            if (!playing) return;

            int localSlot = round.FindSlot(round.Runner.LocalPlayer);
            if (observedRound != round.RoundNumber)
            {
                observedRound = round.RoundNumber;
                previousLocalScore = 0;
                nextLocalShot = 0f;
            }
            bool countdown = round.Phase == OnlineRangePhase.Countdown;
            countdownText.gameObject.SetActive(countdown);
            countdownCaption.gameObject.SetActive(countdown);
            countdownText.text = Mathf.Max(1, Mathf.CeilToInt(round.SecondsRemaining)).ToString();
            timerText.text = countdown ? "00:30" : $"00:{Mathf.CeilToInt(round.SecondsRemaining):00}";
            int localScore = localSlot >= 0 ? round.Players[localSlot].Score : 0;
            localScoreText.text = localScore.ToString();
            if (localScore < previousLocalScore && greenHitClip != null) effectsSource.PlayOneShot(greenHitClip, 0.4f);
            previousLocalScore = localScore;
            for (int index = 0; index < soldiers.Length; index++)
                if (soldiers[index].Display(round.Players[index], index == localSlot, round.RoundNumber) && shotClip != null)
                    effectsSource.PlayOneShot(shotClip, 0.12f);
            for (int index = 0; index < targets.Length; index++)
                targets[index].Display(countdown ? default : round.WaveSpawner.Targets[index]);
        }

        public void Shoot(int targetId)
        {
            var round = Round;
            if (round == null || round.Phase != OnlineRangePhase.Playing || Time.unscaledTime < nextLocalShot) return;
            int slot = round.FindSlot(round.Runner.LocalPlayer);
            if (slot < 0) return;
            nextLocalShot = Time.unscaledTime + 0.08f;
            soldiers[slot].Fire();
            if (shotClip != null) effectsSource.PlayOneShot(shotClip, 0.5f);
            round.RPC_Shoot(targetId, round.RoundNumber);
        }

        private async void LeaveRoom() => await connection.LeaveRoomAsync();
        private void ReturnToRoom() { if (Round != null) Round.RPC_ReturnToRoom(); }

        public static bool ContainsHebrew(string text)
        {
            foreach (char character in text)
                if (character >= '\u0590' && character <= '\u05ff') return true;
            return false;
        }
    }
}
