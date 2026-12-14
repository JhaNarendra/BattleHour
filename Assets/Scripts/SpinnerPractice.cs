using System;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SpinnerPractice : MonoBehaviour
{
    private const float RoundSeconds = 35f;
    private NetworkRunner runner;
    private SpawnManager spawns;
    private SpinnerLoadout loadout;
    private GameObject panel;
    private TextMeshProUGUI message;
    private Button retry;
    private Button garage;
    private Text timerLabel;
    private PlayerSetup player;
    private PlayerSetup bot;
    private BattleScript playerBattle;
    private BattleScript botBattle;
    private TickTimer countdown;
    private TickTimer roundTimer;
    private bool playing;
    private bool leaving;

    public async void Begin(SpawnManager spawnManager, SpinnerLoadout selected,
        GameObject informPanel, TextMeshProUGUI informText, RectTransform searchButton)
    {
        spawns = spawnManager;
        loadout = selected;
        panel = informPanel;
        message = informText;
        BuildControls(searchButton);
        ShowPanel("Preparing a practice bout…", false);

        runner = new GameObject("BattleHour Practice Runner").AddComponent<NetworkRunner>();
        try
        {
            StartGameResult result = await runner.StartGame(new StartGameArgs { GameMode = GameMode.Single });
            if (!this || leaving)
            {
                return;
            }
            if (!result.Ok)
            {
                throw new InvalidOperationException($"Practice runner failed: {result.ShutdownReason}");
            }
            BeginRound();
        }
        catch (Exception error)
        {
            if (this && !leaving)
            {
                Debug.LogException(error, this);
                ShowPanel("Couldn't start Practice.", true);
                retry.gameObject.SetActive(false);
            }
        }
    }

    private void BeginRound()
    {
        try
        {
            if (player)
            {
                runner.Despawn(player.Object);
            }
            if (bot)
            {
                runner.Despawn(bot.Object);
            }
            player = spawns.SpawnSpinner(runner, 0, loadout, true);
            SpinnerLoadout opponent = new(loadout.BodyIndex < 2 ? 2 : 0, SpinnerTip.Standard);
            bot = spawns.SpawnSpinner(runner, 1, opponent, true, player.transform);
            playerBattle = player.GetComponent<BattleScript>();
            botBattle = bot.GetComponent<BattleScript>();
            countdown = TickTimer.CreateFromSeconds(runner, 2f);
            ShowPanel("Practice starts in 2…", false);
        }
        catch (Exception error)
        {
            Debug.LogException(error, this);
            countdown = TickTimer.None;
            ShowPanel("Couldn't prepare the practice spinners.", true);
            retry.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (leaving || !runner || !runner.IsRunning)
        {
            return;
        }
        if (countdown.IsRunning)
        {
            if (countdown.Expired(runner))
            {
                player.Launch();
                bot.Launch();
                countdown = TickTimer.None;
                roundTimer = TickTimer.CreateFromSeconds(runner, RoundSeconds);
                panel.SetActive(false);
                timerLabel.gameObject.SetActive(true);
                playing = true;
            }
            else
            {
                message.text = $"Practice starts in {Mathf.CeilToInt(countdown.RemainingTime(runner) ?? 0f)}…";
            }
        }
        if (!playing)
        {
            return;
        }

        timerLabel.text = $"PRACTICE  ·  {Mathf.CeilToInt(roundTimer.RemainingTime(runner) ?? 0f)}s";
        if (playerBattle.SpinSpeed <= 0f || botBattle.SpinSpeed <= 0f || roundTimer.Expired(runner))
        {
            FinishRound();
        }
    }

    private void FinishRound()
    {
        playing = false;
        timerLabel.gameObject.SetActive(false);
        player.FreezePractice();
        bot.FreezePractice();

        int previousChoices = PlayerProfiles.PartChoices;
        PlayerProfiles.CompletePractice();
        float margin = playerBattle.SpinSpeed - botBattle.SpinSpeed;
        string result = Mathf.Abs(margin) < 1f ? "Draw" : margin > 0f ? "You win" : "Practice bot wins";
        string reward = PlayerProfiles.PartChoices > previousChoices ? "\nTip choice earned · Open the Garage" : "";
        ShowPanel($"{result}\nSpin left: {playerBattle.SpinSpeed:F0} vs {botBattle.SpinSpeed:F0}{reward}", true);
    }

    public async void ExitToGarage()
    {
        if (leaving)
        {
            return;
        }
        leaving = true;
        ShowPanel("Returning to the Garage…", false);
        try
        {
            if (runner && !runner.IsShutdown)
            {
                await runner.Shutdown();
            }
        }
        catch (Exception error)
        {
            Debug.LogException(error, this);
        }
        if (this)
        {
            MultiplayerARSpinnerTopGame.OpeningGarage = true;
            SceneLoader.Instance.LoadScene("Scene_PlayerSelection");
        }
    }

    private void OnDestroy()
    {
        if (!leaving && runner && !runner.IsShutdown)
        {
            _ = runner.Shutdown();
        }
        if (retry)
        {
            Destroy(retry.gameObject);
        }
        if (garage)
        {
            Destroy(garage.gameObject);
        }
    }

    private void ShowPanel(string value, bool actions)
    {
        panel.SetActive(true);
        message.text = value;
        retry.gameObject.SetActive(actions);
        garage.gameObject.SetActive(actions);
    }

    private void BuildControls(RectTransform searchButton)
    {
        retry = ResultAction(searchButton, "Rematch", -0.6f, BeginRound);
        garage = ResultAction(searchButton, "Back to Garage", 0.6f, ExitToGarage);
        RectTransform root = BattleHourUi.Rect(transform, "Practice HUD");
        Canvas canvas = root.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;
        CanvasScaler scaler = root.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        timerLabel = BattleHourUi.Label(root, "", 38, Color.white);
        timerLabel.alignment = TextAnchor.MiddleCenter;
        timerLabel.rectTransform.anchorMin = new Vector2(0.25f, 0.87f);
        timerLabel.rectTransform.anchorMax = new Vector2(0.75f, 0.96f);
        timerLabel.rectTransform.offsetMin = Vector2.zero;
        timerLabel.rectTransform.offsetMax = Vector2.zero;
        timerLabel.gameObject.SetActive(false);
    }

    private static Button ResultAction(RectTransform reference, string title, float offset, UnityEngine.Events.UnityAction action)
    {
        Button button = BattleHourUi.Action(reference.parent, title, offset < 0f, action, out _);
        RectTransform rect = (RectTransform)button.transform;
        rect.anchorMin = reference.anchorMin;
        rect.anchorMax = reference.anchorMax;
        rect.pivot = reference.pivot;
        rect.anchoredPosition = reference.anchoredPosition + Vector2.right * reference.rect.width * offset;
        rect.sizeDelta = reference.sizeDelta;
        return button;
    }
}
