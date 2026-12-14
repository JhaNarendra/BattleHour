using System;
using System.Threading;
using System.Threading.Tasks;
using BattleHour;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SpinningTopsGameManager : MonoBehaviour
{
    private const int MaxPlayers = 2;
    private const int SearchTimeoutSeconds = 20;
    private const float LaunchCountdownSeconds = 2f;
    private const string WaitingForOpponent = "Room ready. Waiting for another player...";
    private const string PrivateLobby = "BattleHour-Friends";

    [Header("UI")]
    public GameObject uI_InformPanelGameobject;
    public TextMeshProUGUI uI_InformText;
    public GameObject searchForGamesButtonGameobject;
    [SerializeField] private SpawnManager spawnManager;

    private NetworkRunner runner;
    private FriendMatch match;
    private string activeInvite;
    private Button friendAction;
    private Text friendActionLabel;
    private CancellationTokenSource searchCancellation;
    private PlayerRef opponent;
    private PlayerSetup localSpinner;
    private bool quitting;
    private int displayedCountdown;
    private SpinnerPractice practice;

    private void Start()
    {
        if (MultiplayerARSpinnerTopGame.PracticeLoadout is SpinnerLoadout loadout)
        {
            MultiplayerARSpinnerTopGame.PracticeLoadout = null;
            searchForGamesButtonGameobject.SetActive(false);
            practice = gameObject.AddComponent<SpinnerPractice>();
            practice.Begin(spawnManager, loadout, uI_InformPanelGameobject, uI_InformText,
                (RectTransform)searchForGamesButtonGameobject.transform);
            return;
        }
        match = MultiplayerARSpinnerTopGame.Match;
        if (match.Kind == MatchKind.Quick)
        {
            ShowStatus("Search For Games to BATTLE!", true);
            return;
        }

        RectTransform reference = (RectTransform)searchForGamesButtonGameobject.transform;
        friendAction = BattleHourUi.Action(reference.parent, "Copy invite code", true, OnFriendActionClicked, out friendActionLabel);
        RectTransform target = (RectTransform)friendAction.transform;
        target.anchorMin = reference.anchorMin;
        target.anchorMax = reference.anchorMax;
        target.pivot = reference.pivot;
        target.anchoredPosition = reference.anchoredPosition;
        target.sizeDelta = reference.sizeDelta;
        JoinRandomRoom();
    }

    public async void JoinRandomRoom()
    {
        if (practice || quitting || runner || searchCancellation != null)
        {
            return;
        }

        bool isPrivate = match.Kind != MatchKind.Quick;
        bool joiningFriend = match.Kind == MatchKind.JoinPrivate;
        string roomCode = joiningFriend ? match.Code : isPrivate ? FriendMatch.GenerateRoomCode() : null;
        ShowStatus(joiningFriend ? "Joining your friend..." : isPrivate ? "Opening a private room..." : "Searching for a battle...", false);
        NetworkRunner attempt = new GameObject("BattleHour Fusion Runner").AddComponent<NetworkRunner>();
        runner = attempt;
        NetworkEvents events = attempt.gameObject.AddComponent<NetworkEvents>();
        events.OnShutdown = new NetworkEvents.ShutdownEvent();
        events.OnShutdown.AddListener(OnRunnerShutdown);
        attempt.AddCallbacks(events);
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(SearchTimeoutSeconds));
        searchCancellation = cancellation;
        string failure = null;

        try
        {
            try
            {
                StartGameResult result = await attempt.StartGame(new StartGameArgs
                {
                    GameMode = GameMode.Shared,
                    PlayerCount = MaxPlayers,
                    CustomLobbyName = isPrivate ? PrivateLobby : "BattleHour",
                    SessionName = isPrivate ? $"friend-{roomCode}" : null,
                    IsVisible = !isPrivate,
                    EnableClientSessionCreation = !joiningFriend,
                    CustomPhotonAppSettings = RegionalSettings.ForMatch(joiningFriend ? match.Region : null),
                    SceneManager = attempt.gameObject.AddComponent<NetworkSceneManagerDefault>(),
                    StartGameCancellationToken = cancellation.Token
                });

                if (this && !quitting && result.Ok && !cancellation.IsCancellationRequested)
                {
                    if (isPrivate)
                    {
                        activeInvite = FriendMatch.FormatInvite(attempt.SessionInfo.Region, roomCode);
                    }
                    ShowWaitingForOpponent();
                    return;
                }

                Debug.LogWarning($"BattleHour Fusion matchmaking ended: {result.ShutdownReason}. {result.ErrorMessage}", this);
                if (joiningFriend)
                {
                    failure = result.ShutdownReason switch
                    {
                        ShutdownReason.GameNotFound => "Room not found. Ask your friend for a current code.",
                        ShutdownReason.GameClosed => "That private room is closed.",
                        ShutdownReason.GameIsFull => "That private room is already full.",
                        ShutdownReason.InvalidRegion => "That invite has an invalid or unavailable region.",
                        _ => null
                    };
                }
            }
            catch (Exception error)
            {
                Debug.LogException(error, this);
            }

            await StopRunner(attempt);
            if (!this)
            {
                return;
            }

            ClearSession();
            if (quitting)
            {
                ReturnToLobby();
            }
            else
            {
                ShowStatus(cancellation.IsCancellationRequested
                    ? "Matchmaking timed out. Try again."
                    : failure ?? "Couldn't start a battle. Try again.", true);
            }
        }
        finally
        {
            searchCancellation = null;
        }
    }

    public async void OnQuitMatchButtonClicked()
    {
        if (practice)
        {
            practice.ExitToGarage();
            return;
        }
        if (quitting)
        {
            return;
        }

        quitting = true;
        ShowStatus("Leaving match...", false);
        if (searchCancellation != null)
        {
            searchCancellation.Cancel();
            return;
        }

        await StopRunner(runner);
        if (this)
        {
            ReturnToLobby();
        }
    }

    private void Update()
    {
        if (!quitting && searchCancellation == null && runner && runner.IsRunning)
        {
            try
            {
                UpdateBattle();
            }
            catch (Exception error)
            {
                RecoverFromBattleSetupFailure(error);
            }
        }
    }

    private void UpdateBattle()
    {
        if (!runner.LocalPlayer.IsRealPlayer)
        {
            return;
        }

        PlayerRef currentOpponent = PlayerRef.None;
        foreach (PlayerRef player in runner.ActivePlayers)
        {
            if (player != runner.LocalPlayer)
            {
                currentOpponent = player;
                break;
            }
        }

        if (opponent != currentOpponent)
        {
            if (localSpinner && localSpinner.Object.IsValid)
            {
                runner.Despawn(localSpinner.Object);
            }

            localSpinner = null;
            displayedCountdown = 0;
            opponent = currentOpponent;
            if (opponent.IsRealPlayer)
            {
                ShowStatus("Opponent found. Preparing battle...", false);
            }
            else
            {
                ShowWaitingForOpponent();
            }
        }

        if (!opponent.IsRealPlayer)
        {
            return;
        }

        bool schedulesLaunch = runner.LocalPlayer.PlayerId < opponent.PlayerId;
        if (!localSpinner)
        {
            localSpinner = spawnManager.SpawnLocalSpinner(runner, schedulesLaunch ? 0 : 1);
        }

        if (localSpinner.HasLaunched || !runner.TryGetPlayerObject(opponent, out NetworkObject opponentObject) ||
            !opponentObject || !opponentObject.IsValid)
        {
            return;
        }

        PlayerSetup opponentSpinner = opponentObject.GetComponent<PlayerSetup>();
        localSpinner.ReadyForLaunch = true;

        // The lower player ID publishes one launch tick after both peers have seen both spinners.
        if (schedulesLaunch && opponentSpinner.ReadyForLaunch && !localSpinner.LaunchTimer.IsRunning)
        {
            localSpinner.LaunchTimer = TickTimer.CreateFromSeconds(runner, LaunchCountdownSeconds);
        }

        TickTimer launchTimer = schedulesLaunch ? localSpinner.LaunchTimer : opponentSpinner.LaunchTimer;
        if (launchTimer.Expired(runner))
        {
            localSpinner.Launch();
            opponentSpinner.Launch();
            uI_InformPanelGameobject.SetActive(false);
            return;
        }

        if (launchTimer.RemainingTime(runner) is float timeLeft)
        {
            int seconds = Mathf.CeilToInt(timeLeft);
            if (seconds != displayedCountdown)
            {
                displayedCountdown = seconds;
                uI_InformText.text = $"Battle starts in {seconds}...";
            }
        }
    }

    private async void RecoverFromBattleSetupFailure(Exception error)
    {
        Debug.LogException(error, this);
        NetworkRunner failedRunner = runner;
        ClearSession();
        await StopRunner(failedRunner);
        if (this && !quitting)
        {
            ShowStatus("Couldn't prepare the battle. Search again.", true);
        }
    }

    private void ClearSession()
    {
        runner = null;
        localSpinner = null;
        opponent = PlayerRef.None;
        displayedCountdown = 0;
        activeInvite = null;
    }

    private void OnRunnerShutdown(NetworkRunner stoppedRunner, ShutdownReason reason)
    {
        if (stoppedRunner != runner || quitting || searchCancellation != null)
        {
            return;
        }

        ClearSession();
        Debug.LogWarning($"BattleHour Fusion session ended: {reason}.", this);
        ShowStatus("Connection lost. Search again to reconnect.", true);
    }

    private void ShowStatus(string message, bool canSearch)
    {
        uI_InformText.text = message;
        uI_InformPanelGameobject.SetActive(true);
        searchForGamesButtonGameobject.SetActive(canSearch && match.Kind == MatchKind.Quick);
        if (friendAction)
        {
            friendAction.gameObject.SetActive(canSearch);
            friendActionLabel.text = "Retry";
        }
    }

    private void ShowWaitingForOpponent()
    {
        if (string.IsNullOrEmpty(activeInvite))
        {
            ShowStatus(WaitingForOpponent, false);
            return;
        }

        ShowStatus($"Waiting for your friend...\nInvite code: {activeInvite}", false);
        friendActionLabel.text = "Copy invite code";
        friendAction.gameObject.SetActive(true);
    }

    private void OnFriendActionClicked()
    {
        if (runner && runner.IsRunning && !string.IsNullOrEmpty(activeInvite) && !opponent.IsRealPlayer)
        {
            GUIUtility.systemCopyBuffer = activeInvite;
            friendActionLabel.text = "Code copied";
        }
        else
        {
            JoinRandomRoom();
        }
    }

    private static async Task StopRunner(NetworkRunner activeRunner)
    {
        if (activeRunner && !activeRunner.IsShutdown)
        {
            await activeRunner.Shutdown();
        }
    }

    private void OnDestroy()
    {
        quitting = true;
        if (searchCancellation != null)
        {
            searchCancellation.Cancel();
        }
        else
        {
            _ = StopRunner(runner);
        }
    }

    private void ReturnToLobby()
    {
        SceneLoader.Instance.LoadScene("Scene_Lobby");
    }
}
