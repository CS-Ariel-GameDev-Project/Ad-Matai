using UnityEngine;

// Collects an earned rank at the commander's office, or discharge at personnel.
// Reuses the base conversation panel instead of creating another scene.
public class PromotionOffice : MonoBehaviour
{
    [SerializeField] private bool isPersonnelOffice;
    [SerializeField] private PlayerMovement player;
    [SerializeField] private PlayerExperience experience;
    [SerializeField] private CommanderDialogue dialogue;
    [SerializeField] private BaseCutscenePlayer promotionVideo;
    [SerializeField] private DischargeSequence dischargeSequence;

    public void Interact()
    {
        if (!player.isActiveAndEnabled) return;
        if (isPersonnelOffice)
        {
            if (PlayerProgressStore.HasPendingPromotion && PlayerProgressStore.Rank == SoldierRank.SamalRishon)
                dialogue.BeginDialogue(new[] { "כל המשימות הושלמו. הגיע הזמן להשתחרר.", "תודה על השירות. אתה משוחרר!" }, CollectDischarge);
            else
                dialogue.BeginDialogue(new[] { PlayerProgressStore.IsReleased ? "סיימת את השירות. בהצלחה באזרחות!" : "עוד לא הגיע הזמן לשחרור, חייל." });
            return;
        }
        if (!PlayerProgressStore.HasPendingPromotion || PlayerProgressStore.Rank == SoldierRank.SamalRishon)
        {
            dialogue.BeginDialogue(new[] { "תמשיך לצבור ניסיון במשימות השבוע.", "כשיגיע הזמן לדרגה חדשה, אקרא לך." });
            return;
        }
        dialogue.BeginDialogue(new[] { "יפה, חייל. הרווחת את הדרגה הזאת.", "תמשיך ככה. עכשיו אתה מוכן לאתגר הבא." }, CollectRank);
    }

    private void CollectRank()
    {
        // Keep the old rank visible until the ceremony finishes.
        if (promotionVideo != null) promotionVideo.Play(CollectRankAfterVideo);
        else CollectRankAfterVideo();
    }

    private void CollectRankAfterVideo()
    {
        if (PlayerProgressStore.CollectPromotion()) RefreshExperience();
    }

    private void CollectDischarge()
    {
        dischargeSequence.Begin();
    }

    private void RefreshExperience()
    {
        experience.SetProgress(PlayerProgressStore.Rank, PlayerProgressStore.Experience);
    }
}
