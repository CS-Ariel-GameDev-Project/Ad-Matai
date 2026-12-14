using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class ProgressInspectorTests : RuntimeGameTests
{
    [UnityTest]
    public IEnumerator InspectorChanges_UpdateTheSaveHudAndPersonnelEligibility()
    {
        PlayerProgressStore.SaveProgress(SoldierRank.RavTurai, 0);
        MinigameSession.Select(MinigameId.Kitchen, MinigameMode.Easy, new Vector2(0, -6.78f));
        MinigameSession.RequestReturn(MinigameId.Kitchen);
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return null;
        var progress = Object.FindFirstObjectByType<PlayerExperience>();
        var inspector = new SerializedObject(progress);
        inspector.FindProperty("rank").enumValueIndex = (int)SoldierRank.SamalRishon;
        inspector.FindProperty("experience").intValue = 400;
        inspector.ApplyModifiedPropertiesWithoutUndo();

        // Reproduce the reported mismatch before applying the Inspector's values.
        Assert.That(progress.Rank, Is.EqualTo(SoldierRank.SamalRishon));
        Assert.That(PlayerProgressStore.Rank, Is.EqualTo(SoldierRank.RavTurai));
        PlayerExperienceEditor.ApplyInspectorValues(progress);
        Assert.That(PlayerProgressStore.Rank, Is.EqualTo(SoldierRank.SamalRishon));
        Assert.That(PlayerProgressStore.Experience, Is.EqualTo(400));
        Assert.That(PlayerProgressStore.HasPendingPromotion, Is.True);

        var personnel = Object.FindObjectsByType<PromotionOffice>(FindObjectsSortMode.None)
            .Single(office => GameTestTools.Get<bool>(office, "isPersonnelOffice"));
        personnel.Interact();
        var dialogue = Object.FindFirstObjectByType<CommanderDialogue>();
        Assert.That(GameTestTools.Get<TMP_Text>(dialogue, "dialogueText").text,
            Is.EqualTo("כל המשימות הושלמו. הגיע הזמן להשתחרר."));
        dialogue.NextLine();
        // Leave the ending unstarted; this regression test must not finish the service record.
        Assert.That(PlayerProgressStore.Experience, Is.EqualTo(400));
    }
}
