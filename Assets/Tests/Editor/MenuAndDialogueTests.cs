using NUnit.Framework;
using UnityEngine;

public class MenuAndDialogueTests : IsolatedGameTests
{
    private PlayerMovement player;
    private GameObject panel;
    private GameObject difficulties;
    private MinigameMenuController menu;
    private MinigameStation station;

    [SetUp]
    public void CreateMenus()
    {
        player = GameTestTools.Player();
        GameTestTools.Call(player, "Awake");
        panel = GameTestTools.Object("Tutorial menu");
        difficulties = GameTestTools.Object("Difficulty menu");
        menu = GameTestTools.Object("Menus").AddComponent<MinigameMenuController>();
        GameTestTools.Set(menu, "player", player);
        GameTestTools.Set(menu, "tutorialPanel", panel);
        GameTestTools.Set(menu, "difficultyPanel", difficulties);
        GameTestTools.Call(menu, "Awake");
        station = GameTestTools.Object("Range station").AddComponent<MinigameStation>();
        GameTestTools.Set(station, "menu", menu);
        GameTestTools.Set(station, "game", MinigameId.ShootingRange);
        GameTestTools.Set(station, "title", "מטווח");
        GameTestTools.Set(station, "sceneName", "ShootingRangeMG");
        GameProgress.ResetTutorial(MinigameId.ShootingRange);
    }

    [Test]
    public void FirstVisit_ShowsOnlyTutorialAndLocksMovement()
    {
        Assert.That(panel.activeSelf || difficulties.activeSelf, Is.False);
        menu.OpenMenu(station);
        Assert.That(panel.activeSelf, Is.True);
        Assert.That(difficulties.activeSelf, Is.False);
        Assert.That(player.enabled, Is.False);
    }

    [Test]
    public void CompletedTutorial_UnlocksDifficultyMenu()
    {
        GameProgress.CompleteTutorial(MinigameId.ShootingRange);
        menu.OpenMenu(station);
        Assert.That(difficulties.activeSelf, Is.True);
        Assert.That(panel.activeSelf, Is.False);
    }

    [Test]
    public void CloseMenu_RestoresMovementAndCanBeCalledTwice()
    {
        menu.OpenMenu(station);
        menu.OpenMenu(station);
        menu.CloseMenu();
        menu.CloseMenu();
        Assert.That(player.enabled, Is.True);
        Assert.That(panel.activeSelf || difficulties.activeSelf, Is.False);
        Assert.That(GameProgress.HasCompletedTutorial(MinigameId.ShootingRange), Is.False);
    }

    [Test]
    public void MissingDifficultyPanel_DoesNotLockPlayer()
    {
        GameProgress.CompleteTutorial(MinigameId.ShootingRange);
        GameTestTools.Set(menu, "difficultyPanel", null);
        menu.OpenMenu(station);
        Assert.That(player.enabled, Is.True);
    }

    [Test]
    public void LockedDifficulties_DoNotStartSceneLoad()
    {
        menu.OpenMenu(station);
        menu.StartEasy();
        menu.StartMedium();
        menu.StartHard();
        Assert.That(GameTestTools.Get<bool>(menu, "isLoading"), Is.False);
    }

    [Test]
    public void CompletingRangeTutorial_DoesNotUnlockKitchenMenu()
    {
        GameProgress.CompleteTutorial(MinigameId.ShootingRange);
        GameProgress.ResetTutorial(MinigameId.Kitchen);
        GameTestTools.Set(station, "game", MinigameId.Kitchen);
        menu.OpenMenu(station);
        Assert.That(panel.activeSelf, Is.True);
        menu.StartHard();
        Assert.That(GameTestTools.Get<bool>(menu, "isLoading"), Is.False);
        menu.CloseMenu();
        GameProgress.CompleteTutorial(MinigameId.Kitchen);
        menu.OpenMenu(station);
        Assert.That(difficulties.activeSelf, Is.True);
    }

    private CommanderDialogue CreateDialogue(string[] lines)
    {
        var dialogue = GameTestTools.Object("Commander dialogue").AddComponent<CommanderDialogue>();
        GameTestTools.Set(dialogue, "dialoguePanel", panel);
        GameTestTools.Set(dialogue, "dialogueText", GameTestTools.Text("Dialogue text"));
        GameTestTools.Set(dialogue, "player", player);
        GameTestTools.Set(dialogue, "lines", lines);
        GameTestTools.Call(dialogue, "Awake");
        return dialogue;
    }

    [Test]
    public void Dialogue_ShowsLinesInOrderThenReleasesPlayer()
    {
        var dialogue = CreateDialogue(new[] { "ברוך הבא", "לך למטווח" });
        var text = GameTestTools.Get<TMPro.TMP_Text>(dialogue, "dialogueText");
        dialogue.BeginDialogue();
        Assert.That(player.enabled, Is.False);
        Assert.That(text.text, Is.EqualTo("ברוך הבא"));
        Assert.That(text.isRightToLeftText, Is.True);
        dialogue.BeginDialogue(); // Repeated trigger must not restart the conversation.
        dialogue.NextLine();
        Assert.That(text.text, Is.EqualTo("לך למטווח"));
        dialogue.NextLine();
        Assert.That(panel.activeSelf, Is.False);
        Assert.That(player.enabled, Is.True);
        dialogue.NextLine();
        Assert.That(player.enabled, Is.True);
    }

    [Test]
    public void EmptyDialogue_DoesNotOpenOrLockPlayer()
    {
        var dialogue = CreateDialogue(new string[0]);
        dialogue.BeginDialogue();
        Assert.That(panel.activeSelf, Is.False);
        Assert.That(player.enabled, Is.True);
    }

    [Test]
    public void NearbyConversationAndStationMenu_CannotInterruptEachOther()
    {
        var dialogue = CreateDialogue(new[] { "שלום" });
        menu.OpenMenu(station);
        Assert.That(dialogue.TryBeginNearbyDialogue(new[] { "שיחה" }, null), Is.False);
        menu.CloseMenu();

        Assert.That(dialogue.TryBeginNearbyDialogue(new[] { "שיחה" }, null), Is.True);
        menu.OpenMenu(station);
        Assert.That(GameTestTools.Get<bool>(menu, "isOpen"), Is.False);

        dialogue.NextLine();
        menu.OpenMenu(station);
        Assert.That(GameTestTools.Get<bool>(menu, "isOpen"), Is.True);
    }
}
