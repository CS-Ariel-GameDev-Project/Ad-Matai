using System;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Reveals the existing title buttons after the account's progress is ready.
public class OpeningLoginController : MonoBehaviour
{
    [SerializeField] private GameObject loginPanel;
    [SerializeField] private TMP_InputField usernameInput;
    [SerializeField] private Button connectButton;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text panelHeading;
    [SerializeField] private TMP_Text connectLabel;
    [SerializeField] private Button registrationBackButton;
    [SerializeField] private TMP_Text menuStatus;
    [SerializeField] private Button playButton;
    [SerializeField] private Button newGameButton;

    private bool registering;
    private bool isSubmitting;
    private bool menuUnlocked;

    private void Awake()
    {
        loginPanel.SetActive(true);
        playButton.gameObject.SetActive(false);
        newGameButton.gameObject.SetActive(false);
        ShowSignIn();
        ShowMenuStatus("");
    }

    private void OnEnable()
    {
        connectButton.onClick.AddListener(Submit);
        usernameInput.onSubmit.AddListener(SubmitFromInput);
        registrationBackButton.onClick.AddListener(ShowSignIn);
    }

    private void OnDisable()
    {
        connectButton.onClick.RemoveListener(Submit);
        usernameInput.onSubmit.RemoveListener(SubmitFromInput);
        registrationBackButton.onClick.RemoveListener(ShowSignIn);
    }

    internal void ShowMenuStatus(string message)
    {
        menuStatus.text = message;
    }

    private void ShowSignIn()
    {
        registering = false;
        panelHeading.text = "שם משתמש";
        connectLabel.text = "התחבר";
        registrationBackButton.gameObject.SetActive(false);
        statusText.text = "";
    }

    // Keep the proposed username when switching to the registration form.
    private void ShowRegistration()
    {
        registering = true;
        panelHeading.text = "הרשמה";
        connectLabel.text = "הירשם";
        registrationBackButton.gameObject.SetActive(true);
        statusText.text = "המשתמש לא קיים. אפשר להירשם כאן";
    }

    private void SubmitFromInput(string _) => Submit();

    private async void Submit()
    {
        if (isSubmitting || menuUnlocked) return;

        string username = usernameInput.text.Trim();
        if (!Regex.IsMatch(username, @"\A[A-Za-z0-9.@_\-]{3,20}\z"))
        {
            statusText.text = "הזינו שם באנגלית באורך שלושה עד עשרים תווים";
            return;
        }

        isSubmitting = true;
        connectButton.interactable = false;
        usernameInput.interactable = false;
        registrationBackButton.interactable = false;
        statusText.text = registering ? "יוצר חשבון..." : "מתחבר וטוען שמירה...";

        try
        {
            var result = await OpeningAccountService.ConnectAsync(username, registering);
            if (this == null) return;

            switch (result)
            {
                case OpeningAccountResult.NameNotFound:
                    ShowRegistration();
                    break;
                case OpeningAccountResult.NameTaken:
                    statusText.text = "השם כבר תפוס. נסו שם אחר או חזרו להתחברות";
                    break;
                case OpeningAccountResult.ProviderUnavailable:
                    statusText.text = "כניסה עם שם משתמש עדיין לא מופעלת בענן";
                    break;
                case OpeningAccountResult.Ready:
                    menuUnlocked = true;
                    loginPanel.SetActive(false);
                    playButton.gameObject.SetActive(true);
                    newGameButton.gameObject.SetActive(true);
                    break;
            }
        }
        catch (Exception error)
        {
            if (this != null)
            {
                statusText.text = "לא הצלחנו להתחבר ולטעון את השמירה. נסו שוב";
                Debug.LogWarning($"Opening account request failed: {error.Message}");
            }
        }
        finally
        {
            if (this != null)
            {
                isSubmitting = false;
                connectButton.interactable = true;
                usernameInput.interactable = true;
                registrationBackButton.interactable = true;
            }
        }
    }
}
