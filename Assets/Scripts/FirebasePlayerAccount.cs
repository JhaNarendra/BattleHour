using System;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

public sealed class FirebasePlayerAccount
{
    private const string AuthBase = "https://identitytoolkit.googleapis.com/v1/accounts:";
    private const string TokenBase = "https://securetoken.googleapis.com/v1/token";
    private readonly string apiKey;
    private readonly string profileCollection;
    private readonly string authDomain;
    private readonly string googleWebClientId;

    private FirebasePlayerAccount(Configuration config)
    {
        string databaseId = string.IsNullOrWhiteSpace(config.databaseId) ? "(default)" : config.databaseId.Trim();
        apiKey = config.apiKey;
        profileCollection = $"https://firestore.googleapis.com/v1/projects/{config.projectId}/databases/{databaseId}/documents/players/";
        authDomain = $"https://{config.projectId}.firebaseapp.com";
        googleWebClientId = config.googleWebClientId?.Trim();
    }

    public static FirebasePlayerAccount FromResources()
    {
        TextAsset asset = Resources.Load<TextAsset>("BattleHourFirebase");
        if (!asset)
        {
            return null;
        }

        try
        {
            Configuration config = JsonUtility.FromJson<Configuration>(asset.text);
            if (config != null && Regex.IsMatch(config.projectId ?? "", "^[a-z][a-z0-9-]{4,29}$") &&
                Regex.IsMatch(config.apiKey ?? "", "^[A-Za-z0-9_-]{24,128}$") &&
                (string.IsNullOrWhiteSpace(config.databaseId) ||
                    Regex.IsMatch(config.databaseId.Trim(), @"^(\(default\)|[a-z][a-z0-9-]{2,61}[a-z0-9])$")))
            {
                return new FirebasePlayerAccount(config);
            }
        }
        catch (ArgumentException)
        {
            // A malformed configuration leaves guest play available.
        }

        Debug.LogWarning("Check the project ID, Web API key, and Firestore database ID in BattleHourFirebase.json.");
        return null;
    }

    public async Task SignUpAsync(string email, string password, string name)
    {
        AuthTokens created = await AuthenticateAsync("signUp", email, password);
        await AuthAsync<AuthTokens>("update", new AccountUpdate
        {
            idToken = created.idToken,
            displayName = name
        });
        await SendVerificationAsync(created.idToken);
    }

    public async Task<Session> SignInAsync(string email, string password)
    {
        AuthTokens tokens = await AuthenticateAsync("signInWithPassword", email, password);
        return await OpenSessionAsync(tokens);
    }

    public async Task<Session> SignInWithGoogleAsync()
    {
        if (!Regex.IsMatch(googleWebClientId ?? "", @"^[A-Za-z0-9-]+\.apps\.googleusercontent\.com$"))
        {
            throw new InvalidOperationException("Google sign-in needs the Web OAuth client ID in BattleHourFirebase.json.");
        }

        string googleToken = await AndroidGoogleSignIn.GetIdTokenAsync(googleWebClientId);
        AuthTokens tokens = await AuthAsync<AuthTokens>("signInWithIdp", new ProviderCredentials
        {
            requestUri = authDomain,
            postBody = "id_token=" + Uri.EscapeDataString(googleToken) + "&providerId=google.com"
        });
        if (tokens.needConfirmation)
        {
            throw new InvalidOperationException("That email already has an account. Sign in with your original method.");
        }

        return await OpenSessionAsync(tokens);
    }

    private async Task<Session> OpenSessionAsync(AuthTokens tokens)
    {
        if (string.IsNullOrEmpty(tokens.idToken) || string.IsNullOrEmpty(tokens.localId) || string.IsNullOrEmpty(tokens.refreshToken))
        {
            throw new InvalidOperationException("The account service returned an incomplete sign-in.");
        }

        AccountLookup lookup = await AuthAsync<AccountLookup>("lookup", new AccountIdToken { idToken = tokens.idToken });
        if (lookup.users == null || lookup.users.Length != 1 || !lookup.users[0].emailVerified)
        {
            throw new InvalidOperationException("Verify your email using the link in your inbox, then sign in.");
        }

        var session = new Session(tokens.localId, lookup.users[0].displayName);
        session.UpdateTokens(tokens.idToken, tokens.refreshToken, tokens.expiresIn);
        return session;
    }

    public async Task SendPasswordResetAsync(string email)
    {
        try
        {
            await AuthAsync<EmailResult>("sendOobCode", new PasswordReset { requestType = "PASSWORD_RESET", email = email });
        }
        catch (RequestFailure failure) when (failure.Code == "EMAIL_NOT_FOUND")
        {
            // Return the same result for addresses with and without an account.
        }
    }

    public async Task ResendVerificationAsync(string email, string password)
    {
        AuthTokens tokens = await AuthenticateAsync("signInWithPassword", email, password);
        await SendVerificationAsync(tokens.idToken);
    }

    private Task<EmailResult> SendVerificationAsync(string idToken) =>
        AuthAsync<EmailResult>("sendOobCode", new VerificationEmail { requestType = "VERIFY_EMAIL", idToken = idToken });

    public async Task<Profile> LoadProfileAsync(Session session)
    {
        string url = ProfileUrl(session);
        try
        {
            return ParseProfile(await WithSessionAsync<Document>(session, "GET", url));
        }
        catch (RequestFailure failure) when (failure.HttpStatus == 404)
        {
            string name = PlayerProfiles.TryDisplayName(session.InitialName, out string validName) ? validName : "Player";
            var initial = new Document
            {
                fields = new Fields { displayName = new StringValue { stringValue = name }, selectedSpinner = new IntegerValue { integerValue = "0" } }
            };
            try
            {
                return ParseProfile(await WithSessionAsync<Document>(session, "PATCH", url + "?currentDocument.exists=false", initial));
            }
            catch (RequestFailure conflict) when (conflict.Code == "FAILED_PRECONDITION" || conflict.Code == "ALREADY_EXISTS")
            {
                return ParseProfile(await WithSessionAsync<Document>(session, "GET", url));
            }
        }
    }

    public async Task SaveNameAsync(Session session, string name)
    {
        await WithSessionAsync<Document>(session, "PATCH", ProfileUrl(session) + "?updateMask.fieldPaths=displayName",
            new NameDocument { fields = new NameField { displayName = new StringValue { stringValue = name } } });
    }

    public async Task SaveSpinnerAsync(Session session, int spinner)
    {
        await WithSessionAsync<Document>(session, "PATCH", ProfileUrl(session) + "?updateMask.fieldPaths=selectedSpinner",
            new SpinnerDocument { fields = new SpinnerField { selectedSpinner = new IntegerValue { integerValue = spinner.ToString() } } });
    }

    private string ProfileUrl(Session session) => profileCollection + Uri.EscapeDataString(session.UserId);

    private static Profile ParseProfile(Document document)
    {
        if (!PlayerProfiles.TryDisplayName(document.fields?.displayName?.stringValue, out string name) ||
            !int.TryParse(document.fields?.selectedSpinner?.integerValue, out int spinner) || spinner < 0 || spinner > 3)
        {
            throw new InvalidOperationException("Your saved profile could not be loaded.");
        }
        return new Profile(name, spinner);
    }

    private Task<AuthTokens> AuthenticateAsync(string operation, string email, string password) =>
        AuthAsync<AuthTokens>(operation, new Credentials { email = email, password = password });

    private Task<T> AuthAsync<T>(string operation, object payload) where T : class =>
        RequestAsync<T>("POST", AuthBase + operation + "?key=" + apiKey, JsonUtility.ToJson(payload));

    private async Task<T> WithSessionAsync<T>(Session session, string method, string url, object payload = null) where T : class
    {
        // Serialize refreshes with requests so two edits cannot replace each other's tokens.
        await session.Requests.WaitAsync();
        try
        {
            if (session.RefreshAfter <= DateTimeOffset.UtcNow)
            {
                await RefreshAsync(session);
            }

            string json = payload == null ? null : JsonUtility.ToJson(payload);
            try
            {
                return await RequestAsync<T>(method, url, json, bearer: session.IdToken);
            }
            catch (RequestFailure failure) when (failure.HttpStatus == 401)
            {
                await RefreshAsync(session);
                return await RequestAsync<T>(method, url, json, bearer: session.IdToken);
            }
        }
        finally
        {
            session.Requests.Release();
        }
    }

    private async Task RefreshAsync(Session session)
    {
        string body = "grant_type=refresh_token&refresh_token=" + Uri.EscapeDataString(session.RefreshToken);
        RefreshedTokens tokens = await RequestAsync<RefreshedTokens>(
            "POST", TokenBase + "?key=" + apiKey, body, "application/x-www-form-urlencoded");
        session.UpdateTokens(tokens.id_token, tokens.refresh_token, tokens.expires_in);
    }

    private static async Task<T> RequestAsync<T>(string method, string url, string body,
        string type = "application/json", string bearer = null) where T : class
    {
        using var request = new UnityWebRequest(url, method) { timeout = 10, redirectLimit = 0 };
        request.downloadHandler = new DownloadHandlerBuffer();
        if (body != null)
        {
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            request.SetRequestHeader("Content-Type", type);
        }
        if (bearer != null)
        {
            request.SetRequestHeader("Authorization", "Bearer " + bearer);
        }

        await request.SendWebRequest();
        if (request.result != UnityWebRequest.Result.Success)
        {
            string code = null;
            try
            {
                ApiError error = JsonUtility.FromJson<ApiError>(request.downloadHandler.text);
                code = bearer == null
                    ? error?.error?.message?.Split(':')[0] ?? error?.error?.status
                    : error?.error?.status ?? error?.error?.message;
            }
            catch (ArgumentException)
            {
                // A network failure may not return a JSON response.
            }
            throw new RequestFailure(request.responseCode, code);
        }

        try
        {
            T parsed = JsonUtility.FromJson<T>(request.downloadHandler.text);
            return parsed ?? throw new InvalidOperationException("The account service returned an empty response.");
        }
        catch (ArgumentException)
        {
            throw new InvalidOperationException("The account service returned an unreadable response.");
        }
    }

    public sealed class Session
    {
        public string UserId { get; }
        public string InitialName { get; }
        internal string IdToken { get; private set; }
        internal string RefreshToken { get; private set; }
        internal DateTimeOffset RefreshAfter { get; private set; }
        internal readonly SemaphoreSlim Requests = new SemaphoreSlim(1);

        internal Session(string userId, string initialName)
        {
            UserId = userId;
            InitialName = initialName;
        }

        internal void UpdateTokens(string idToken, string refreshToken, string expiresIn)
        {
            if (string.IsNullOrEmpty(idToken) || string.IsNullOrEmpty(refreshToken))
            {
                throw new InvalidOperationException("Your session expired. Sign in again.");
            }
            IdToken = idToken;
            RefreshToken = refreshToken;
            RefreshAfter = DateTimeOffset.UtcNow.AddSeconds(int.TryParse(expiresIn, out int seconds) ? Math.Max(0, seconds - 60) : 0);
        }
    }

    public readonly struct Profile
    {
        public string Name { get; }
        public int Spinner { get; }

        public Profile(string name, int spinner)
        {
            Name = name;
            Spinner = spinner;
        }
    }

    private sealed class RequestFailure : InvalidOperationException
    {
        internal long HttpStatus { get; }
        internal string Code { get; }

        internal RequestFailure(long httpStatus, string code) : base((code, httpStatus) switch
        {
            ("INVALID_LOGIN_CREDENTIALS" or "INVALID_PASSWORD" or "EMAIL_NOT_FOUND", _) => "Check your email and password.",
            ("EMAIL_EXISTS", _) => "That email already has an account. Sign in or reset your password.",
            ("WEAK_PASSWORD", _) => "Choose a stronger password.",
            ("INVALID_EMAIL", _) => "Enter a valid email address.",
            ("TOO_MANY_ATTEMPTS_TRY_LATER", _) or (_, 429) => "Too many attempts. Try again in a moment.",
            ("TOKEN_EXPIRED" or "INVALID_REFRESH_TOKEN" or "USER_DISABLED" or "USER_NOT_FOUND", _) => "Sign in again to use your account.",
            ("OPERATION_NOT_ALLOWED", _) => "This sign-in method is unavailable right now.",
            ("FEDERATED_USER_ID_ALREADY_LINKED" or "ACCOUNT_EXISTS_WITH_DIFFERENT_CREDENTIAL", _) =>
                "That email already has an account. Sign in with your original method.",
            (_, 0) => "Could not reach the account service. Check your connection.",
            _ => "The account service could not complete that request. Try again."
        })
        {
            HttpStatus = httpStatus;
            Code = code;
        }
    }

    [Serializable] private class Configuration { public string projectId; public string apiKey; public string googleWebClientId; public string databaseId; }
    [Serializable] private class Credentials { public string email; public string password; public bool returnSecureToken = true; }
    [Serializable] private class ProviderCredentials { public string requestUri; public string postBody; public bool returnSecureToken = true; }
    [Serializable] private class AuthTokens { public string idToken; public string refreshToken; public string localId; public string expiresIn; public bool needConfirmation; }
    [Serializable] private class RefreshedTokens { public string id_token; public string refresh_token; public string expires_in; }
    [Serializable] private class AccountUpdate { public string idToken; public string displayName; }
    [Serializable] private class AccountIdToken { public string idToken; }
    [Serializable] private class AccountLookup { public AccountUser[] users; }
    [Serializable] private class AccountUser { public bool emailVerified; public string displayName; }
    [Serializable] private class VerificationEmail { public string requestType; public string idToken; }
    [Serializable] private class PasswordReset { public string requestType; public string email; }
    [Serializable] private class EmailResult { public string email; }
    [Serializable] private class Document { public Fields fields; }
    [Serializable] private class Fields { public StringValue displayName; public IntegerValue selectedSpinner; }
    [Serializable] private class NameDocument { public NameField fields; }
    [Serializable] private class NameField { public StringValue displayName; }
    [Serializable] private class SpinnerDocument { public SpinnerField fields; }
    [Serializable] private class SpinnerField { public IntegerValue selectedSpinner; }
    [Serializable] private class StringValue { public string stringValue; }
    [Serializable] private class IntegerValue { public string integerValue; }
    [Serializable] private class ApiError { public ErrorDetail error; }
    [Serializable] private class ErrorDetail { public string status; public string message; }
}
