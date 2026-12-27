using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AdMatai.OnlineShootingRange
{
    // One visual slot, with its own firing pose and score feedback.
    public class OnlineRangeShooterView : MonoBehaviour
    {
        [SerializeField] private Image soldier;
        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite firingSprite;
        [SerializeField] private TMP_Text nicknameText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text feedbackText;
        [SerializeField] private GameObject localPlayerBadge;
        [SerializeField] private Image nameplate;
        [SerializeField] private float flashDuration = 0.08f;

        private PlayerRef player;
        private int lastShots;
        private int lastScore;
        private int lastRound;
        private float flashUntil;
        private float feedbackUntil;
        private Vector2 feedbackPosition;

        private void Awake() => feedbackPosition = feedbackText.rectTransform.anchoredPosition;

        // Returns true only for a newly observed remote shot, so the sound plays once.
        public bool Display(OnlineRangePlayerState state, bool local, int roundNumber)
        {
            bool occupied = state.Player != PlayerRef.None;
            gameObject.SetActive(occupied);
            if (!occupied) return false;
            bool reset = state.Player != player || roundNumber != lastRound;
            if (reset)
            {
                player = state.Player;
                lastRound = roundNumber;
                lastShots = state.Shots;
                lastScore = state.Score;
                flashUntil = feedbackUntil = 0f;
            }
            bool remoteShot = !local && state.Shots > lastShots;
            if (remoteShot) Fire();
            if (!reset && state.Score != lastScore) ShowScoreChange(state.Score - lastScore);
            lastShots = state.Shots;
            lastScore = state.Score;
            string nickname = state.Nickname.ToString();
            nicknameText.isRightToLeftText = OnlineRangeView.ContainsHebrew(nickname);
            nicknameText.text = nickname;
            nicknameText.rectTransform.anchoredPosition = new Vector2(local ? 45f : 0f, 0f);
            nicknameText.rectTransform.sizeDelta = new Vector2(local ? 270f : 335f, 48f);
            scoreText.text = state.Score.ToString();
            localPlayerBadge.SetActive(local);
            nameplate.color = local ? new Color32(116, 95, 36, 245) : new Color32(36, 44, 28, 235);
            soldier.color = state.Connected ? Color.white : new Color(0.6f, 0.6f, 0.6f, 0.7f);
            soldier.sprite = Time.unscaledTime < flashUntil ? firingSprite : idleSprite;
            float remaining = feedbackUntil - Time.unscaledTime;
            feedbackText.gameObject.SetActive(remaining > 0f);
            if (remaining > 0f)
            {
                Color color = feedbackText.color;
                color.a = Mathf.Clamp01(remaining / 0.35f);
                feedbackText.color = color;
                feedbackText.rectTransform.anchoredPosition = feedbackPosition + Vector2.up * (0.65f - remaining) * 55f;
            }
            return remoteShot;
        }

        public void Fire() => flashUntil = Time.unscaledTime + flashDuration;

        private void ShowScoreChange(int amount)
        {
            feedbackUntil = Time.unscaledTime + 0.65f;
            feedbackText.text = amount > 0 ? $"+{amount}" : amount.ToString();
            feedbackText.color = amount > 0 ? new Color32(153, 255, 98, 255) : new Color32(255, 99, 79, 255);
        }
    }
}
