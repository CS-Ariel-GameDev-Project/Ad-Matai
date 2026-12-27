using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AdMatai.OnlineShootingRange
{
    // Orders the final scores and draws the result bars, including ties and negative scores.
    public class OnlineRangeResultsView : MonoBehaviour
    {
        [SerializeField] private TMP_Text winnerTitle;
        [SerializeField] private TMP_Text winnerNames;
        [SerializeField] private TMP_Text hintText;
        [SerializeField] private GameObject[] rows;
        [SerializeField] private TMP_Text[] names;
        [SerializeField] private TMP_Text[] scores;
        [SerializeField] private TMP_Text[] places;
        [SerializeField] private Image[] bars;
        [SerializeField] private GameObject[] zeroLines;
        [SerializeField] private Color[] playerColors;
        [SerializeField] private Button returnButton;
        private readonly int[] order = new int[4];

        public void Display(OnlineRangeRound round)
        {
            for (int index = 0; index < order.Length; index++) order[index] = index;
            System.Array.Sort(order, (first, second) => round.Players[second].Score.CompareTo(round.Players[first].Score));
            int best = int.MinValue;
            int scale = 10;
            bool hasNegativeScore = false;
            for (int index = 0; index < order.Length; index++)
            {
                var player = round.Players[index];
                if (player.Player == PlayerRef.None) continue;
                scale = Mathf.Max(scale, Mathf.Abs(player.Score));
                if (player.Score < 0) hasNegativeScore = true;
                if (player.Connected) best = Mathf.Max(best, player.Score);
            }
            string winners = "";
            int winnerCount = 0;
            int displayed = 0;
            for (int index = 0; index < order.Length; index++)
            {
                int slot = order[index];
                var player = round.Players[slot];
                if (player.Player == PlayerRef.None) continue;
                int row = displayed++;
                string nickname = player.Nickname.ToString();
                rows[row].SetActive(true);
                names[row].isRightToLeftText = OnlineRangeView.ContainsHebrew(nickname);
                names[row].text = nickname;
                scores[row].text = player.Score.ToString();
                places[row].text = (row + 1).ToString("00");
                // With penalties, a center line separates negative and positive scores.
                var bar = bars[row].rectTransform;
                bar.anchorMin = bar.anchorMax = new Vector2(hasNegativeScore ? 0.5f : 0f, 0.5f);
                bar.pivot = new Vector2(player.Score < 0 ? 1f : 0f, 0.5f);
                bar.localScale = new Vector3(Mathf.Abs(player.Score) / (float)scale * (hasNegativeScore ? 0.5f : 1f), 1f, 1f);
                zeroLines[row].SetActive(hasNegativeScore);
                bars[row].color = playerColors[slot];
                if (player.Connected && player.Score == best)
                {
                    if (winnerCount++ > 0) winners += "  /  ";
                    winners += nickname;
                }
            }
            for (int row = displayed; row < rows.Length; row++) rows[row].SetActive(false);
            winnerTitle.text = round.WasCancelled ? "הסיבוב הופסק" : winnerCount > 1 ? "יש לנו תיקו!" : "המנצח במטווח";
            winnerNames.isRightToLeftText = OnlineRangeView.ContainsHebrew(winners);
            winnerNames.text = round.WasCancelled ? "" : winners;
            returnButton.interactable = round.IsLeader;
            hintText.text = round.WasCancelled ? "צריך לפחות שני משתתפים כדי להמשיך." : round.IsLeader ? "אפשר לחזור לחדר ולפתוח סיבוב נוסף." : "ממתינים למוביל החדר לפני הסיבוב הבא.";
        }
    }
}
