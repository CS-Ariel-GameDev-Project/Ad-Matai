using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public enum KitchenTutorialStep
{
    NotStarted,
    SingleFood,
    WrongFood,
    MultipleFoods,
    Completed
}

// Guides three short lessons using the existing kitchen orders and customer flow.
// Continue waits for the player, so explanations never disappear before they are read.
public class KitchenTutorial : MonoBehaviour
{
    [Header("Gameplay References")]
    [SerializeField] private KitchenOrder order;
    [SerializeField] private KitchenCustomerFlow customers;
    [SerializeField] private KitchenRound round;

    [Header("UI References")]
    [SerializeField] private GameObject roundHud;
    [SerializeField] private GameObject instructionPanel;
    [SerializeField] private TMP_Text instructionTitle;
    [SerializeField] private TMP_Text stepText;
    [SerializeField] private TMP_Text[] instructionLines;
    [SerializeField] private UnityEngine.UI.Button continueButton;

    [Header("Lesson Foods")]
    [SerializeField] private KitchenFood firstFood = KitchenFood.Rice;
    [SerializeField] private KitchenFood wrongOrderFood = KitchenFood.Schnitzel;
    [SerializeField] private KitchenFood wrongSelection = KitchenFood.Salad;
    [SerializeField] private KitchenFood[] multipleFoods = { KitchenFood.Rice, KitchenFood.Schnitzel };

    // Use up to three short lines. Separate UI rows preserve Hebrew line order.
    [Header("Single Food Lesson")]
    [SerializeField, TextArea(3, 3)]
    private string singleInstruction =
        "החייל מבקש אורז.\nלחץ על האורז כדי להגיש לו.\nמגישים רק את מה שמופיע בבועה.";
    [SerializeField, TextArea(3, 3)]
    private string singleFeedback =
        "מצוין! ההזמנה הושלמה.\nכל חייל שקיבל את כל מה שביקש\nמוסיף נקודה אחת.";

    [Header("Wrong Food Lesson")]
    [SerializeField, TextArea(3, 3)]
    private string wrongInstruction =
        "החייל מבקש שניצל.\nלהדגמה בלבד, לחץ על הסלט.\nנראה מה קורה כשמגישים מאכל שגוי.";
    [SerializeField, TextArea(3, 3)]
    private string wrongFeedback =
        "החייל לא קיבל את מה שביקש.\nמאכל שגוי מסיים את ההזמנה\nבלי להוסיף נקודה.";

    [Header("Multiple Foods Lesson")]
    [SerializeField, TextArea(3, 3)]
    private string multipleInstruction =
        "לפעמים מבקשים כמה מאכלים.\nהגש אורז ושניצל, בכל סדר שתרצה.\nההזמנה מסתיימת רק אחרי שניהם.";
    [SerializeField, TextArea(3, 3)]
    private string partialInstruction =
        "מעולה, מאכל אחד כבר במגש.\nעכשיו הגש גם את המאכל השני.\nצריך להשלים את כל ההזמנה.";
    [SerializeField, TextArea(3, 3)]
    private string multipleFeedback =
        "יפה! הגשת את כל ההזמנה.\nגם הזמנה של כמה מאכלים\nמוסיפה נקודה אחת.";

    [Header("Completion")]
    [SerializeField, TextArea(3, 3)]
    private string completionInstruction =
        "עכשיו אתה מוכן לשלבים הרגילים.\nיש חצי דקה להגיע ליעד החיילים.\nבהצלחה במטבח!";
    [SerializeField] private UnityEvent onTutorialCompleted = new UnityEvent();

    private bool hasStarted;
    private bool lessonFinished;
    private bool continueRequested;

    public KitchenTutorialStep Step { get; private set; }
    public bool TutorialCompleted { get; private set; }

    private void Awake()
    {
        instructionPanel.SetActive(false);
    }

    public void BeginTutorial()
    {
        if (hasStarted)
            return;

        hasStarted = true;
        roundHud.SetActive(false);
        instructionPanel.SetActive(true);
        continueButton.gameObject.SetActive(false);
        order.Finished += OnOrderFinished;
        order.Changed += OnOrderChanged;
        round.Ended += OnRoundEnded;
        StartCoroutine(RunLessons());
    }

    private IEnumerator RunLessons()
    {
        Step = KitchenTutorialStep.SingleFood;
        stepText.text = "1 / 3";
        ShowInstruction(singleInstruction);
        lessonFinished = false;
        yield return customers.PresentCustomer(new[] { firstFood }, new[] { firstFood });
        yield return new WaitUntil(() => lessonFinished);
        ShowInstruction(singleFeedback);
        yield return WaitForContinue();
        yield return customers.DismissCustomer();

        Step = KitchenTutorialStep.WrongFood;
        stepText.text = "2 / 3";
        ShowInstruction(wrongInstruction);
        lessonFinished = false;
        yield return customers.PresentCustomer(new[] { wrongOrderFood }, new[] { wrongSelection });
        yield return new WaitUntil(() => lessonFinished);
        ShowInstruction(wrongFeedback);
        yield return WaitForContinue();
        yield return customers.DismissCustomer();

        Step = KitchenTutorialStep.MultipleFoods;
        stepText.text = "3 / 3";
        ShowInstruction(multipleInstruction);
        lessonFinished = false;
        yield return customers.PresentCustomer(multipleFoods, multipleFoods);
        yield return new WaitUntil(() => lessonFinished);
        ShowInstruction(multipleFeedback);
        yield return WaitForContinue();
        yield return customers.DismissCustomer();

        // End with a tutorial message. A future base transition can listen to this event.
        TutorialCompleted = true;
        Step = KitchenTutorialStep.Completed;
        round.EndRound();
        instructionTitle.text = "ההדרכה הושלמה!";
        stepText.text = "";
        ShowInstruction(completionInstruction);
        onTutorialCompleted.Invoke();
    }

    private void OnOrderFinished(bool wasSuccessful)
    {
        lessonFinished = true;
    }

    private void OnOrderChanged()
    {
        if (Step == KitchenTutorialStep.MultipleFoods && order.IsAcceptingOrders
            && order.ServedFoodCount == 1)
            ShowInstruction(partialInstruction);
    }

    private IEnumerator WaitForContinue()
    {
        continueRequested = false;
        continueButton.gameObject.SetActive(true);
        yield return new WaitUntil(() => continueRequested);
        continueButton.gameObject.SetActive(false);
    }

    // Connected to the instruction panel's Continue button.
    public void Continue()
    {
        if (continueButton.gameObject.activeSelf)
            continueRequested = true;
    }

    private void ShowInstruction(string message)
    {
        var lines = message.Split('\n');
        for (int i = 0; i < instructionLines.Length; i++)
        {
            instructionLines[i].isRightToLeftText = true;
            instructionLines[i].text = i < lines.Length ? lines[i].TrimEnd('\r') : "";
        }
    }

    private void OnDisable()
    {
        if (order != null)
        {
            order.Finished -= OnOrderFinished;
            order.Changed -= OnOrderChanged;
        }
        if (round != null) round.Ended -= OnRoundEnded;
        StopAllCoroutines();
    }

    private void OnRoundEnded()
    {
        if (TutorialCompleted) return;
        StopAllCoroutines();
        instructionPanel.SetActive(false);
    }
}
