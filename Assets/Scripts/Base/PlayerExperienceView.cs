using TMPro;
using UnityEngine;

// Displays rank and XP on the base map. It never awards XP or grants promotions.
public class PlayerExperienceView : MonoBehaviour
{
    [Header("Player Data")]
    [SerializeField] private PlayerExperience playerExperience;

    [Header("UI References")]
    [SerializeField] private UnityEngine.UI.Image rankImage;
    [SerializeField] private TMP_Text rankText;
    [SerializeField] private TMP_Text experienceText;
    [SerializeField] private UnityEngine.UI.Image experienceFill;

    [Header("Rank Icons")]
    [SerializeField] private Sprite turaiIcon;
    [SerializeField] private Sprite ravTuraiIcon;
    [SerializeField] private Sprite samalIcon;
    [SerializeField] private Sprite samalRishonIcon;

    private SoldierRank displayedRank;
    private int displayedExperience = -1;

    private void OnEnable()
    {
        Refresh();
    }

    private void Update()
    {
        // Also catches changes made in the Inspector while testing the HUD.
        if (playerExperience != null &&
            (displayedRank != playerExperience.Rank || displayedExperience != playerExperience.Experience))
            Refresh();
    }

    public void Refresh()
    {
        if (playerExperience == null) return;

        displayedRank = playerExperience.Rank;
        displayedExperience = playerExperience.Experience;
        experienceText.text = displayedExperience + " / " + playerExperience.RequiredExperience + " XP";
        experienceFill.fillAmount = playerExperience.Progress;

        switch (displayedRank)
        {
            case SoldierRank.RavTurai:
                ShowRank("רב״ט", ravTuraiIcon);
                break;
            case SoldierRank.Samal:
                ShowRank("סמל", samalIcon);
                break;
            case SoldierRank.SamalRishon:
                ShowRank("סמ״ר", samalRishonIcon);
                break;
            default:
                ShowRank("טוראי", turaiIcon);
                break;
        }
    }

    private void ShowRank(string rankName, Sprite icon)
    {
        rankText.text = rankName;
        rankImage.sprite = icon;
    }
}
