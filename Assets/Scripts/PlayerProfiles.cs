using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public static class PlayerProfiles
{
    private const string GuestNameKey = "battlehour.guest.name";
    private const string GuestSpinnerKey = "battlehour.guest.spinner";
    private const string PendingSpinnerPrefix = "battlehour.cloud.pending-spinner.";
    private static readonly SemaphoreSlim SpinnerSync = new SemaphoreSlim(1);
    private static FirebasePlayerAccount cloud;
    private static FirebasePlayerAccount.Session session;
    private static bool checkedConfiguration;

    public static string SavedGuestName => PlayerPrefs.GetString(GuestNameKey);
    public static bool SignedIn => session != null;
    public static bool CloudConfigured => Cloud != null;

    private static FirebasePlayerAccount Cloud
    {
        get
        {
            if (!checkedConfiguration)
            {
                cloud = FirebasePlayerAccount.FromResources();
                checkedConfiguration = true;
            }
            return cloud;
        }
    }

    public static void ResetSession()
    {
        session = null;
        cloud = null;
        checkedConfiguration = false;
    }

    public static bool TryDisplayName(string input, out string name)
    {
        name = input?.Trim() ?? "";
        if (name.Length == 0 || name.Length > 24)
        {
            return false;
        }

        foreach (char character in name)
        {
            if (char.IsControl(character))
            {
                return false;
            }
        }
        return true;
    }

    public static bool EnterGuest(string input)
    {
        if (!TryDisplayName(input, out string name))
        {
            return false;
        }

        session = null;
        MultiplayerARSpinnerTopGame.PlayerName = name;
        MultiplayerARSpinnerTopGame.SelectedSpinner = Mathf.Clamp(PlayerPrefs.GetInt(GuestSpinnerKey), 0, 3);
        PlayerPrefs.SetString(GuestNameKey, name);
        PlayerPrefs.Save();
        return true;
    }

    public static async Task SignInAsync(string email, string password)
    {
        FirebasePlayerAccount service = GetCloud();
        FirebasePlayerAccount.Session account = await service.SignInAsync(email, password);
        await UseSessionAsync(service, account);
    }

    public static async Task SignInWithGoogleAsync()
    {
        FirebasePlayerAccount service = GetCloud();
        FirebasePlayerAccount.Session account = await service.SignInWithGoogleAsync();
        await UseSessionAsync(service, account);
    }

    private static async Task UseSessionAsync(FirebasePlayerAccount service, FirebasePlayerAccount.Session account)
    {
        FirebasePlayerAccount.Profile profile = await service.LoadProfileAsync(account);
        session = account;
        MultiplayerARSpinnerTopGame.PlayerName = profile.Name;
        string pending = PendingSpinnerPrefix + account.UserId;
        MultiplayerARSpinnerTopGame.SelectedSpinner = Mathf.Clamp(PlayerPrefs.GetInt(pending, profile.Spinner), 0, 3);
        _ = SyncPendingSpinnerAsync(service, account);
    }

    public static Task SignUpAsync(string email, string password, string name) =>
        GetCloud().SignUpAsync(email, password, name);

    public static Task SendPasswordResetAsync(string email) => GetCloud().SendPasswordResetAsync(email);

    public static Task ResendVerificationAsync(string email, string password) =>
        GetCloud().ResendVerificationAsync(email, password);

    public static async Task RenameAsync(string input)
    {
        if (!TryDisplayName(input, out string name))
        {
            throw new InvalidOperationException("Enter a player name of up to 24 characters.");
        }

        if (session != null)
        {
            await GetCloud().SaveNameAsync(session, name);
        }
        else
        {
            PlayerPrefs.SetString(GuestNameKey, name);
            PlayerPrefs.Save();
        }

        MultiplayerARSpinnerTopGame.PlayerName = name;
    }

    public static void RememberSpinner(int selected)
    {
        int spinner = Mathf.Clamp(selected, 0, 3);
        if (MultiplayerARSpinnerTopGame.SelectedSpinner == spinner)
        {
            return;
        }

        MultiplayerARSpinnerTopGame.SelectedSpinner = spinner;
        FirebasePlayerAccount.Session account = session;
        PlayerPrefs.SetInt(account == null ? GuestSpinnerKey : PendingSpinnerPrefix + account.UserId, spinner);
        PlayerPrefs.Save();
        if (account != null)
        {
            _ = SyncPendingSpinnerAsync(GetCloud(), account);
        }
    }

    public static void SignOut()
    {
        session = null;
        MultiplayerARSpinnerTopGame.PlayerName = null;
        MultiplayerARSpinnerTopGame.SelectedSpinner = 0;
    }

    private static FirebasePlayerAccount GetCloud() =>
        Cloud ?? throw new InvalidOperationException("Account service is not configured. You can still play as a guest.");

    private static async Task SyncPendingSpinnerAsync(FirebasePlayerAccount service, FirebasePlayerAccount.Session account)
    {
        await SpinnerSync.WaitAsync();
        try
        {
            string key = PendingSpinnerPrefix + account.UserId;
            if (!ReferenceEquals(session, account) || !PlayerPrefs.HasKey(key))
            {
                return;
            }

            int spinner = PlayerPrefs.GetInt(key);
            await service.SaveSpinnerAsync(account, spinner);
            if (PlayerPrefs.GetInt(key) == spinner)
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }
        catch (InvalidOperationException error)
        {
            Debug.LogWarning("Spinner saved on this device. Cloud sync will retry on sign-in. " + error.Message);
        }
        finally
        {
            SpinnerSync.Release();
        }
    }
}
