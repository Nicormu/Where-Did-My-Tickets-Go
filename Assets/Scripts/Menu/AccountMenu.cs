using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class AccountMenu : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private MenuController controller;
    [SerializeField] private GameObject accountPanel;
    [SerializeField] private PanelFade panelFade;

    [Header("Groups")]
    [SerializeField] private GameObject signInGroup;
    [SerializeField] private GameObject registerGroup;
    [SerializeField] private GameObject usernameGroup;
    [SerializeField] private GameObject signedInGroup;

    [Header("Buttons")]
    [SerializeField] private Button openButton;
    [SerializeField] private Button googleSignInButton;
    [SerializeField] private Button googleRegisterButton;
    [SerializeField] private Button loginButton;
    [SerializeField] private Button goToRegisterButton;
    [SerializeField] private Button registerButton;
    [SerializeField] private Button goToSignInButton;
    [SerializeField] private Button claimButton;
    [SerializeField] private Button logoutButton;
    [SerializeField] private Button backButton;

    [Header("Inputs")]
    [SerializeField] private TMP_InputField loginUsernameInput;
    [SerializeField] private TMP_InputField loginPasswordInput;
    [SerializeField] private TMP_InputField registerUsernameInput;
    [SerializeField] private TMP_InputField registerPasswordInput;
    [SerializeField] private TMP_InputField claimInput;

    [Header("Texts")]
    [SerializeField] private TMP_Text statusText1;
    [SerializeField] private TMP_Text statusText2;
    [SerializeField] private TMP_Text signedInGreetingText;

    [Header("Localization keys")]
    [SerializeField] private string connectingKey = "account.connecting";
    [SerializeField] private string unavailableKey = "account.unavailable";
    [SerializeField] private string chooseUsernameKey = "account.choose_username";
    [SerializeField] private string signedInKey = "account.signed_in";
    [SerializeField] private string errorKeyPrefix = "account.error.";

    private string errorKey = "";
    private int lastActionFrame = -1;
    private bool isRegistering = false;

    private void OnValidate()
    {
        if (controller == null) controller = GetComponent<MenuController>();
        if (panelFade == null && accountPanel != null) panelFade = accountPanel.GetComponent<PanelFade>();
        if (loginUsernameInput != null) loginUsernameInput.characterLimit = AccountService.MaxLoginInput;
        if (registerUsernameInput != null) registerUsernameInput.characterLimit = AccountService.MaxUsername;
        if (claimInput != null) claimInput.characterLimit = AccountService.MaxUsername;
    }

    private void Start()
    {
        AccountService.Changed += Refresh;
        AccountService.Failed += OnFailed;
        Localization.LanguageChanged += Refresh;

        AccountService.Init();

        if (accountPanel != null) accountPanel.SetActive(false);

        BindButton(openButton, OnOpenClicked);
        BindButton(googleSignInButton, OnGoogleClicked);
        BindButton(googleRegisterButton, OnGoogleClicked);
        BindButton(loginButton, OnLoginClicked);
        BindButton(goToRegisterButton, OnGoToRegisterClicked);
        BindButton(registerButton, OnRegisterClicked);
        BindButton(goToSignInButton, OnGoToSignInClicked);
        BindButton(claimButton, OnClaimClicked);
        BindButton(logoutButton, OnLogoutClicked);
        BindButton(backButton, OnBackClicked);

        Refresh();
    }

    private void OnDestroy()
    {
        UnbindButton(openButton, OnOpenClicked);
        UnbindButton(googleSignInButton, OnGoogleClicked);
        UnbindButton(googleRegisterButton, OnGoogleClicked);
        UnbindButton(loginButton, OnLoginClicked);
        UnbindButton(goToRegisterButton, OnGoToRegisterClicked);
        UnbindButton(registerButton, OnRegisterClicked);
        UnbindButton(goToSignInButton, OnGoToSignInClicked);
        UnbindButton(claimButton, OnClaimClicked);
        UnbindButton(logoutButton, OnLogoutClicked);
        UnbindButton(backButton, OnBackClicked);

        AccountService.Changed -= Refresh;
        AccountService.Failed -= OnFailed;
        Localization.LanguageChanged -= Refresh;
    }

    private static void BindButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null) button.onClick.AddListener(action);
    }

    private static void UnbindButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null) button.onClick.RemoveListener(action);
    }

    private static void SetInteractable(Button button, bool value)
    {
        if (button != null) button.interactable = value;
    }

    private static void SetGroupActive(GameObject group, bool value)
    {
        if (group != null) group.SetActive(value);
    }

    public void Open()
    {
        AccountService.Init();
        controller.LeaveMenu(MenuController.State.Account);
        errorKey = "";
        isRegistering = false;
        if (accountPanel != null) accountPanel.SetActive(true);
        Refresh();
        RestoreSelection();
    }

    public void RestoreSelection()
    {
        if (EventSystem.current != null && backButton != null)
        {
            EventSystem.current.SetSelectedGameObject(backButton.gameObject);
        }
    }

    private bool CanAct()
    {
        if (!controller.CanClick(MenuController.State.Account)) return false;
        if (panelFade != null && panelFade.IsClosing) return false;
        if (Time.frameCount == lastActionFrame) return false;

        lastActionFrame = Time.frameCount;
        return true;
    }

    private void Refresh()
    {
        bool usable = AccountService.Available && AccountService.IsReady;
        bool signedIn = usable && AccountService.SignedIn;
        bool needsName = signedIn && AccountService.NeedsUsername;
        bool free = usable && !AccountService.Busy;

        if (signedIn) isRegistering = false;

        SetGroupActive(signInGroup, usable && !signedIn && !isRegistering);
        SetGroupActive(registerGroup, usable && !signedIn && isRegistering);
        SetGroupActive(usernameGroup, needsName);
        SetGroupActive(signedInGroup, signedIn && !needsName);

        SetInteractable(googleSignInButton, free);
        SetInteractable(googleRegisterButton, free);
        SetInteractable(loginButton, free);
        SetInteractable(goToRegisterButton, free);
        SetInteractable(registerButton, free);
        SetInteractable(goToSignInButton, free);
        SetInteractable(claimButton, free);
        SetInteractable(logoutButton, free);

        if (signedIn)
        {
            if (loginPasswordInput != null) loginPasswordInput.text = "";
            if (registerPasswordInput != null) registerPasswordInput.text = "";
            SetText(signedInGreetingText, Localization.Get(signedInKey).Replace("{name}", AccountService.Username));
        }

        string status;
        if (!AccountService.Available) status = Localization.Get(unavailableKey);
        else if (!AccountService.IsReady || AccountService.Busy) status = Localization.Get(connectingKey);
        else if (!string.IsNullOrEmpty(errorKey)) status = Localization.Get(errorKey);
        else if (needsName) status = Localization.Get(chooseUsernameKey);
        else status = "";

        SetText(statusText1, status);
        SetText(statusText2, status);
    }

    private void OnFailed(AccountService.Failure failure)
    {
        errorKey = errorKeyPrefix + Suffix(failure);
        Refresh();
    }

    private static string Suffix(AccountService.Failure failure)
    {
        switch (failure)
        {
            case AccountService.Failure.Unavailable: return "unavailable";
            case AccountService.Failure.InvalidUsername: return "invalid_username";
            case AccountService.Failure.WeakPassword: return "weak_password";
            case AccountService.Failure.UsernameTaken: return "username_taken";
            case AccountService.Failure.WrongCredentials: return "wrong_credentials";
            case AccountService.Failure.PopupBlocked: return "popup_blocked";
            case AccountService.Failure.Cancelled: return "cancelled";
            case AccountService.Failure.Network: return "network";
            default: return "unknown";
        }
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null) text.text = value;
    }

    private void OnOpenClicked()
    {
        if (!controller.CanClick(MenuController.State.Menu)) return;

        Open();
    }

    private void OnGoogleClicked()
    {
        if (!CanAct()) return;

        errorKey = "";
        AccountService.SignInWithGoogle();
        Refresh();
    }

    private void OnGoToRegisterClicked()
    {
        if (!CanAct()) return;

        errorKey = "";
        isRegistering = true;
        Refresh();
    }

    private void OnGoToSignInClicked()
    {
        if (!CanAct()) return;

        errorKey = "";
        isRegistering = false;
        Refresh();
    }

    private void OnLoginClicked()
    {
        if (!CanAct()) return;

        errorKey = "";
        string user = loginUsernameInput != null ? loginUsernameInput.text.Trim() : "";
        string pass = loginPasswordInput != null ? loginPasswordInput.text : "";
        AccountService.Login(user, pass);
        Refresh();
    }

    private void OnRegisterClicked()
    {
        if (!CanAct()) return;

        errorKey = "";
        string user = registerUsernameInput != null ? registerUsernameInput.text.Trim() : "";
        string pass = registerPasswordInput != null ? registerPasswordInput.text : "";
        AccountService.Register(user, pass);
        Refresh();
    }

    private void OnClaimClicked()
    {
        if (!CanAct()) return;

        errorKey = "";
        string claim = claimInput != null ? claimInput.text.Trim() : "";
        AccountService.ClaimUsername(claim);
        Refresh();
    }

    private void OnLogoutClicked()
    {
        if (!CanAct()) return;

        errorKey = "";
        isRegistering = false;
        AccountService.Logout();
        Refresh();
    }

    private void OnBackClicked()
    {
        if (!controller.CanClick(MenuController.State.Account)) return;

        if (panelFade == null)
        {
            if (accountPanel != null) accountPanel.SetActive(false);
            controller.ReturnToMenu();
            return;
        }

        if (panelFade.IsClosing) return;

        panelFade.FadeOut(controller.ReturnToMenu);
    }
}