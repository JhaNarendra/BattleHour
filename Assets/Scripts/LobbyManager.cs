using UnityEngine;
using System;
using System.Threading.Tasks;
using UnityEngine.Events;
using UnityEngine.UI;

public class LobbyManager : MonoBehaviour
{
    public InputField playerNameInputField;
    public GameObject uI_LoginGameobject;
    public GameObject uI_LobbyGameobject;
    public GameObject uI_3DGameobject;
    public GameObject uI_ConnectionStatusGameobject;
    [SerializeField] private Font titleFont;

    private RectTransform safeArea;
    private RectTransform menu;
    private CanvasGroup page;
    private Text feedback;
    private Rect previousSafeArea;
    private bool busy;
    private bool loadingScene;

    private void Start()
    {
        uI_LoginGameobject.SetActive(false);
        uI_LobbyGameobject.SetActive(false);
        uI_ConnectionStatusGameobject.SetActive(false);
        uI_3DGameobject.SetActive(true);
        BuildLayout();

        if (string.IsNullOrEmpty(MultiplayerARSpinnerTopGame.PlayerName))
        {
            ShowWelcome();
        }
        else
        {
            ShowHome();
        }
    }

    private void Update()
    {
        if (safeArea && Screen.safeArea != previousSafeArea)
        {
            ApplySafeArea();
        }
    }

    public void OnEnterGameButtonClicked() => ContinueGuest(playerNameInputField.text);
    public void OnQuickMatchButtonClicked() => ChooseSpinner(default);

    private void BuildLayout()
    {
        RectTransform screen = BattleHourUi.Rect(transform, "BattleHour Lobby Canvas");
        Canvas canvas = screen.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = screen.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 1f;
        screen.gameObject.AddComponent<GraphicRaycaster>();

        Image dim = BattleHourUi.Rect(screen, "Arena tint").gameObject.AddComponent<Image>();
        dim.color = new Color32(8, 15, 28, 64);
        dim.raycastTarget = false;
        BattleHourUi.Stretch(dim.rectTransform);

        safeArea = BattleHourUi.Rect(screen, "Safe area");
        menu = BattleHourUi.Rect(safeArea, "Lobby panel");
        menu.gameObject.AddComponent<Image>().color = BattleHourUi.Ink;
        VerticalLayoutGroup layout = Stack(menu, 15);
        layout.padding = new RectOffset(55, 55, 47, 30);

        Text brand = BattleHourUi.Label(menu, "BATTLEHOUR", 54, BattleHourUi.Accent);
        brand.font = titleFont ? titleFont : BattleHourUi.BodyFont;
        brand.resizeTextForBestFit = true;
        brand.resizeTextMinSize = 35;
        brand.resizeTextMaxSize = 54;
        Height(brand.gameObject, 90);

        Image divider = BattleHourUi.Rect(menu, "Divider").gameObject.AddComponent<Image>();
        divider.color = BattleHourUi.Surface;
        Height(divider.gameObject, 3);
        ApplySafeArea();
    }

    private void ApplySafeArea()
    {
        previousSafeArea = Screen.safeArea;
        Rect bounds = previousSafeArea.width > 0 && previousSafeArea.height > 0
            ? previousSafeArea
            : new Rect(0, 0, Screen.width, Screen.height);
        safeArea.anchorMin = new Vector2(bounds.xMin / Screen.width, bounds.yMin / Screen.height);
        safeArea.anchorMax = new Vector2(bounds.xMax / Screen.width, bounds.yMax / Screen.height);
        safeArea.offsetMin = Vector2.zero;
        safeArea.offsetMax = Vector2.zero;
        menu.anchorMin = Vector2.zero;
        menu.anchorMax = new Vector2(Mathf.Min(0.59f, 940f / (bounds.width / bounds.height * 1080f)), 1);
        menu.offsetMin = Vector2.zero;
        menu.offsetMax = Vector2.zero;
    }

    private void ShowWelcome()
    {
        OpenPage("Enter the arena");
        InputField name = Field("Player name", InputField.ContentType.Standard, 24, PlayerProfiles.SavedGuestName);
        ActionButton("Play as guest", true, () => ContinueGuest(name.text));
        GoogleButton();
        ActionButton("Sign in", false, () => ShowAccountForm(false));
        ActionButton("Create account", false, () => ShowAccountForm(true));
        Copy("Guest profiles save on this device.");
        FeedbackLine();
    }

    private void ContinueGuest(string name)
    {
        if (PlayerProfiles.EnterGuest(name))
        {
            ShowHome();
        }
        else
        {
            SetFeedback("Enter a player name of up to 24 characters.");
        }
    }

    private void ShowHome()
    {
        OpenPage(MultiplayerARSpinnerTopGame.PlayerName);
        Copy(PlayerProfiles.SignedIn ? "Cloud profile" : "Guest profile", 52);
        ActionButton("Quick Match", true, OnQuickMatchButtonClicked);
        ActionButton("Invite a Friend", false, () => ChooseSpinner(FriendMatch.CreatePrivate()));
        ActionButton("Enter Invite Code", false, ShowJoinForm);
        ActionButton("Garage", false, () => ChooseSpinner(default, true), 65);
        ActionButton("Player Profile", false, ShowProfile, 65);
        if (!PlayerProfiles.SignedIn)
        {
            ActionButton("Sign in", false, () => ShowAccountForm(false, ShowHome), 60);
        }
    }

    private void ShowJoinForm()
    {
        OpenPage("Join a friend");
        Copy("Enter the full invite code your friend shared.");
        InputField code = Field("IN-7X3G9K2P", InputField.ContentType.Standard, 18);
        ActionButton("Choose Spinner", true, () =>
        {
            if (FriendMatch.TryJoin(code.text, out FriendMatch match))
            {
                ChooseSpinner(match);
            }
            else
            {
                SetFeedback("Enter the region prefix and all eight code characters.");
            }
        });
        BackTo(ShowHome);
        FeedbackLine();
    }

    private void ChooseSpinner(FriendMatch match, bool openingGarage = false)
    {
        if (busy || loadingScene || string.IsNullOrEmpty(MultiplayerARSpinnerTopGame.PlayerName))
        {
            return;
        }
        loadingScene = true;
        MultiplayerARSpinnerTopGame.Match = match;
        MultiplayerARSpinnerTopGame.OpeningGarage = openingGarage;
        SceneLoader.Instance.LoadScene("Scene_PlayerSelection");
    }

    private void ShowProfile()
    {
        OpenPage("Player Profile");
        Copy(PlayerProfiles.SignedIn ? "Saved to your account." : "Saved on this device.", 52);
        InputField name = Field("Player name", InputField.ContentType.Standard, 24, MultiplayerARSpinnerTopGame.PlayerName);
        int spinner = MultiplayerARSpinnerTopGame.SelectedSpinner;
        Copy($"Equipped  /  {SpinnerBody.Get(spinner).Name} · {PlayerProfiles.EquippedTip}", 55);
        ActionButton("Save Profile", true, () => RunAccountAction(async () =>
        {
            await PlayerProfiles.RenameAsync(name.text);
            if (name)
            {
                name.text = MultiplayerARSpinnerTopGame.PlayerName;
                SetFeedback("Profile saved.");
            }
        }));
        BackTo(ShowHome);
        if (PlayerProfiles.SignedIn)
        {
            ActionButton("Sign out", false, () =>
            {
                PlayerProfiles.SignOut();
                ShowWelcome();
            }, 56);
        }
        FeedbackLine();
    }

    private void ShowAccountForm(bool creating, UnityAction back = null)
    {
        back ??= ShowWelcome;
        OpenPage(creating ? "Create account" : "Sign in");
        if (!PlayerProfiles.CloudConfigured)
        {
            Copy("Account sign-in needs a connected BattleHour project. Guest profiles are available on this device.", 125);
            BackTo(back);
            return;
        }

        InputField email = Field("Email", InputField.ContentType.EmailAddress, 254);
        InputField password = Field(creating ? "Password (8+ characters)" : "Password", InputField.ContentType.Password, 128);
        InputField name = creating ? Field("Player name", InputField.ContentType.Standard, 24) : null;
        ActionButton(creating ? "Create account" : "Sign in", true, () => SubmitAccount(creating, email, password, name));
        ActionButton(creating ? "Go to sign in" : "Create an account", false, () => ShowAccountForm(!creating, back), 60);
        if (!creating)
        {
            GoogleButton();
            ActionButton("Forgot password", false, () => AccountEmailAction(email, null), 52);
            ActionButton("Resend verification", false, () => AccountEmailAction(email, password), 52);
        }
        BackTo(back);
        FeedbackLine();
    }

    private void SubmitAccount(bool creating, InputField email, InputField password, InputField name)
    {
        string address = email.text.Trim();
        string secret = password.text;
        if (!address.Contains("@") || string.IsNullOrEmpty(secret))
        {
            SetFeedback("Enter your email and password.");
            return;
        }

        string displayName = null;
        if (creating && (secret.Length < 8 || !PlayerProfiles.TryDisplayName(name.text, out displayName)))
        {
            SetFeedback("Enter a player name and at least eight password characters.");
            return;
        }

        RunAccountAction(async () =>
        {
            if (creating)
            {
                await PlayerProfiles.SignUpAsync(address, secret, displayName);
                if (password) password.text = "";
                SetFeedback("Check your email for a verification link, then sign in.");
            }
            else
            {
                await PlayerProfiles.SignInAsync(address, secret);
                if (this) ShowHome();
            }
        });
    }

    private void AccountEmailAction(InputField email, InputField password)
    {
        string address = email.text.Trim();
        string secret = password ? password.text : null;
        if (!address.Contains("@") || (password && string.IsNullOrEmpty(secret)))
        {
            SetFeedback(password ? "Enter your email and password first." : "Enter your email first.");
            return;
        }

        RunAccountAction(async () =>
        {
            if (password)
            {
                await PlayerProfiles.ResendVerificationAsync(address, secret);
                SetFeedback("Verification email sent.");
            }
            else
            {
                await PlayerProfiles.SendPasswordResetAsync(address);
                SetFeedback("If that email has an account, a reset link will arrive shortly.");
            }
        });
    }

    private async void RunAccountAction(Func<Task> action)
    {
        if (busy) return;
        busy = true;
        page.interactable = false;
        SetFeedback("Please wait...");
        try
        {
            await action();
        }
        catch (InvalidOperationException error)
        {
            SetFeedback(error.Message);
        }
        finally
        {
            busy = false;
            if (page) page.interactable = true;
        }
    }

    private void OpenPage(string heading)
    {
        if (page)
        {
            page.gameObject.SetActive(false);
            Destroy(page.gameObject);
        }

        RectTransform content = BattleHourUi.Rect(menu, "Page");
        page = content.gameObject.AddComponent<CanvasGroup>();
        Stack(content, 13);
        content.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
        Text title = BattleHourUi.Label(content, heading, 53, Color.white);
        title.fontStyle = FontStyle.Bold;
        title.resizeTextForBestFit = true;
        title.resizeTextMinSize = 35;
        title.resizeTextMaxSize = 53;
        Height(title.gameObject, 86);
        feedback = null;
    }

    private void Copy(string value, int height = 76) =>
        Height(BattleHourUi.Label(page.transform, value, 28, BattleHourUi.Muted).gameObject, height);

    private void ActionButton(string title, bool primary, UnityAction click, int height = 80) =>
        Height(BattleHourUi.Action(page.transform, title, primary, click, out _).gameObject, height);

    private void GoogleButton()
    {
        const string caption = "Sign in with Google";
        UnityAction onClick = () => RunAccountAction(async () =>
        {
            if (Application.platform != RuntimePlatform.Android)
            {
                throw new InvalidOperationException("Google sign-in opens the Android account picker. Try it on your phone.");
            }
            await PlayerProfiles.SignInWithGoogleAsync();
            if (this) ShowHome();
        });

        Texture2D artwork = Resources.Load<Texture2D>("GoogleSignInButton");
        if (!artwork)
        {
            ActionButton(caption, false, onClick);
            return;
        }

        RectTransform row = BattleHourUi.Rect(page.transform, caption);
        Height(row.gameObject, 80);
        RawImage image = BattleHourUi.Rect(row, caption).gameObject.AddComponent<RawImage>();
        image.texture = artwork;
        var fit = image.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = (float)artwork.width / artwork.height;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);
    }

    private void BackTo(UnityAction back) => ActionButton("Back", false, back, 58);

    private InputField Field(string hint, InputField.ContentType type, int limit, string initial = "")
    {
        RectTransform rect = BattleHourUi.Rect(page.transform, hint);
        Image fill = rect.gameObject.AddComponent<Image>();
        fill.color = BattleHourUi.Surface;
        InputField input = rect.gameObject.AddComponent<InputField>();
        input.targetGraphic = fill;
        input.contentType = type;
        input.characterLimit = limit;
        Text text = BattleHourUi.Label(rect, "", 32, Color.white);
        Text placeholder = BattleHourUi.Label(rect, hint, 30, BattleHourUi.Muted);
        BattleHourUi.Stretch(text.rectTransform, 17);
        BattleHourUi.Stretch(placeholder.rectTransform, 17);
        input.textComponent = text;
        input.placeholder = placeholder;
        input.text = initial;
        Height(rect.gameObject, 75);
        return input;
    }

    private void FeedbackLine()
    {
        feedback = BattleHourUi.Label(page.transform, "", 27, BattleHourUi.Accent);
        Height(feedback.gameObject, 80);
    }

    private void SetFeedback(string message)
    {
        if (feedback) feedback.text = message;
    }

    private static VerticalLayoutGroup Stack(RectTransform rect, float gap)
    {
        VerticalLayoutGroup group = rect.gameObject.AddComponent<VerticalLayoutGroup>();
        group.spacing = gap;
        group.childControlWidth = true;
        group.childControlHeight = true;
        group.childForceExpandWidth = true;
        group.childForceExpandHeight = false;
        return group;
    }

    private static void Height(GameObject item, int height)
    {
        LayoutElement layout = item.AddComponent<LayoutElement>();
        layout.preferredHeight = height;
        layout.minHeight = height;
    }
}
