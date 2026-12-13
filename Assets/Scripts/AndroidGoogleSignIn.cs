using System;
using System.Threading.Tasks;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.Scripting;
#endif

internal static class AndroidGoogleSignIn
{
#if UNITY_ANDROID && !UNITY_EDITOR
    public static async Task<string> GetIdTokenAsync(string webClientId)
    {
        var callback = new SignInCallback();
        try
        {
            using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
            using var signIn = new AndroidJavaClass("com.battlehour.auth.BattleHourGoogleSignIn");
            signIn.CallStatic("signIn", activity, webClientId, callback);
        }
        catch (AndroidJavaException)
        {
            throw new InvalidOperationException("Could not open the Google account picker.");
        }

        try
        {
            return await callback.Result.Task;
        }
        finally
        {
            GC.KeepAlive(callback);
        }
    }

    private sealed class SignInCallback : AndroidJavaProxy
    {
        internal readonly TaskCompletionSource<string> Result = new(TaskCreationOptions.RunContinuationsAsynchronously);

        internal SignInCallback() : base("com.battlehour.auth.BattleHourGoogleSignIn$Callback") { }

        [Preserve]
        public void onSuccess(string token) => Result.TrySetResult(token);

        [Preserve]
        public void onFailure(string message) => Result.TrySetException(new InvalidOperationException(message));
    }
#else
    public static Task<string> GetIdTokenAsync(string webClientId) =>
        Task.FromException<string>(new InvalidOperationException("Google sign-in is available in the Android build."));
#endif
}
