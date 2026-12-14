using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

public class PlayerSelectionManager : MonoBehaviour
{
    public Transform playerSwitcherTransform;
    public GameObject[] spinnerTopModels;
    public int playerSelectionNumber;

    [Header("UI")]
    public TextMeshProUGUI playerModelType_Text;
    public Button next_Button;
    public Button previous_Button;
    public GameObject uI_Selection;
    public GameObject uI_AfterSelection;

    private bool rotating;
    private bool loadingScene;
    private Quaternion carouselOrigin;
    private SpinnerTip tip;
    private Text title;
    private Text description;
    private Text details;
    private Text status;
    private Button equip;
    private Button unlock;
    private Button testDrive;
    private Button[] bodyButtons;
    private Button[] tipButtons;

    private void Start()
    {
        uI_Selection.SetActive(false);
        uI_AfterSelection.SetActive(false);
        carouselOrigin = playerSwitcherTransform.rotation;
        tip = PlayerProfiles.EquippedTip;
        playerSelectionNumber = Mathf.Clamp(MultiplayerARSpinnerTopGame.SelectedSpinner, 0, spinnerTopModels.Length - 1);
        playerSwitcherTransform.rotation = CarouselRotation();
        BuildGarage();
        ShowModelType();
    }

    public void NextPlayer() => SwitchSpinner((playerSelectionNumber + 1) % spinnerTopModels.Length);
    public void PreviousPlayer() => SwitchSpinner((playerSelectionNumber + spinnerTopModels.Length - 1) % spinnerTopModels.Length);

    private void SwitchSpinner(int index)
    {
        if (rotating || index == playerSelectionNumber)
        {
            return;
        }

        playerSelectionNumber = index;
        StartCoroutine(Rotate());
    }

    private void ShowModelType()
    {
        SpinnerBody body = SpinnerBody.Get(playerSelectionNumber);
        SpinnerLoadout preview = new(playerSelectionNumber, tip);
        playerModelType_Text.text = body.Name;
        title.text = body.Name;
        description.text = $"{body.Role}\n{body.Description}";
        details.text = $"Impact  {body.Impact:0.#}/5\nSteering  {preview.Steering:0.#}/5\n" +
                       $"Stability  {body.Stability:0.#}/5\nSpin efficiency  {preview.Efficiency:0.#}/5\n\n" +
                       SpinnerLoadout.DescribeTip(tip);
        bool owned = PlayerProfiles.IsTipUnlocked(tip);
        bool canUnlock = !owned && PlayerProfiles.PartChoices > 0;
        unlock.gameObject.SetActive(!owned);
        unlock.interactable = !rotating && canUnlock;
        equip.interactable = !rotating && owned;
        testDrive.interactable = !rotating;
        status.text = owned
            ? $"Equipped: {SpinnerBody.Get(MultiplayerARSpinnerTopGame.SelectedSpinner).Name} · {PlayerProfiles.EquippedTip}"
            : canUnlock ? "Part choice earned. Unlock or try this tip." : "Complete a practice bout to earn a part choice.";
        MarkSelection(bodyButtons, playerSelectionNumber, !rotating);
        MarkSelection(tipButtons, (int)tip, true);
    }

    public void OnSelectButtonClicked()
    {
        if (!rotating && PlayerProfiles.EquipLoadout(new SpinnerLoadout(playerSelectionNumber, tip)))
        {
            ShowModelType();
        }
    }

    public void OnReSelectButtonClicked() => ShowModelType();

    public void OnBattleButtonClicked()
    {
        if (!rotating && PlayerProfiles.EquipLoadout(new SpinnerLoadout(playerSelectionNumber, tip)))
        {
            Load("Scene_Gameplay");
        }
    }

    public void OnBackButtonClicked() => Load("Scene_Lobby");

    private void TestDrive()
    {
        if (!rotating && !loadingScene)
        {
            MultiplayerARSpinnerTopGame.PracticeLoadout = new SpinnerLoadout(playerSelectionNumber, tip);
            Load("Scene_Gameplay");
        }
    }

    private void Load(string scene)
    {
        if (!loadingScene)
        {
            loadingScene = true;
            SceneLoader.Instance.LoadScene(scene);
        }
    }

    private Quaternion CarouselRotation() => carouselOrigin * Quaternion.Euler(0, 90 * playerSelectionNumber, 0);

    private IEnumerator Rotate()
    {
        rotating = true;
        ShowModelType();
        Quaternion initial = playerSwitcherTransform.rotation;
        Quaternion target = CarouselRotation();
        const float duration = 0.35f;
        float elapsed = 0;
        while (elapsed < duration)
        {
            playerSwitcherTransform.rotation = Quaternion.Slerp(initial, target, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        playerSwitcherTransform.rotation = target;
        rotating = false;
        ShowModelType();
    }

    private void BuildGarage()
    {
        RectTransform root = BattleHourUi.Rect(transform, "BattleHour Garage");
        Canvas canvas = root.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = root.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        root.gameObject.AddComponent<GraphicRaycaster>();

        RectTransform safe = BattleHourUi.Rect(root, "Safe area");
        Rect bounds = Screen.safeArea;
        safe.anchorMin = new Vector2(bounds.xMin / Screen.width, bounds.yMin / Screen.height);
        safe.anchorMax = new Vector2(bounds.xMax / Screen.width, bounds.yMax / Screen.height);
        safe.offsetMin = Vector2.zero;
        safe.offsetMax = Vector2.zero;

        RectTransform roster = Panel(safe, "Starter tops", 0.02f, 0.29f);
        Label(roster, "GARAGE", 49, BattleHourUi.Accent, 80);
        bodyButtons = new Button[spinnerTopModels.Length];
        for (int index = 0; index < bodyButtons.Length; index++)
        {
            int choice = index;
            bodyButtons[index] = Action(roster, SpinnerBody.Get(index).Name, () => SwitchSpinner(choice));
        }
        Action(roster, "Back to lobby", OnBackButtonClicked);

        RectTransform panel = Panel(safe, "Loadout", 0.68f, 0.98f);
        title = Label(panel, "", 43, Color.white, 55);
        description = Label(panel, "", 28, BattleHourUi.Muted, 104);
        details = Label(panel, "", 27, Color.white, 220);
        RectTransform tips = BattleHourUi.Rect(panel, "Tips");
        tips.gameObject.AddComponent<LayoutElement>().preferredHeight = 56;
        HorizontalLayoutGroup row = tips.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 7;
        row.childControlWidth = true;
        row.childControlHeight = true;
        tipButtons = new Button[3];
        for (int index = 0; index < tipButtons.Length; index++)
        {
            SpinnerTip choice = (SpinnerTip)index;
            tipButtons[index] = Action(tips, choice.ToString(), () => { tip = choice; ShowModelType(); });
        }
        unlock = Action(panel, "Unlock tip", () => { PlayerProfiles.TryUnlockTip(tip); ShowModelType(); });
        testDrive = Action(panel, "Test Drive", TestDrive);
        bool garage = MultiplayerARSpinnerTopGame.OpeningGarage;
        equip = Action(panel, garage ? "Equip" : "Equip & Continue", garage ? OnSelectButtonClicked : OnBattleButtonClicked, true);
        status = Label(panel, "", 26, BattleHourUi.Accent, 81);
    }

    private static void MarkSelection(Button[] buttons, int selected, bool interactable)
    {
        for (int index = 0; index < buttons.Length; index++)
        {
            Button button = buttons[index];
            button.GetComponent<Image>().color = index == selected ? BattleHourUi.Accent : BattleHourUi.Surface;
            button.GetComponentInChildren<Text>().color = index == selected ? BattleHourUi.Ink : Color.white;
            button.interactable = interactable;
        }
    }

    private static RectTransform Panel(RectTransform root, string name, float left, float right)
    {
        RectTransform rect = BattleHourUi.Rect(root, name);
        rect.anchorMin = new Vector2(left, 0.09f);
        rect.anchorMax = new Vector2(right, 0.91f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.gameObject.AddComponent<Image>().color = BattleHourUi.Ink;
        VerticalLayoutGroup layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 9;
        layout.padding = new RectOffset(19, 19, 14, 14);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        return rect;
    }

    private static Text Label(RectTransform parent, string value, int size, Color color, int height)
    {
        Text result = BattleHourUi.Label(parent, value, size, color);
        result.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        return result;
    }

    private static Button Action(RectTransform parent, string text, UnityAction click, bool primary = false)
    {
        Button result = BattleHourUi.Action(parent, text, primary, click, out _);
        result.gameObject.AddComponent<LayoutElement>().preferredHeight = 58;
        return result;
    }
}
