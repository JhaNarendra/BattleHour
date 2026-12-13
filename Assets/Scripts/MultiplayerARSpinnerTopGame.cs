using UnityEngine;

public static class MultiplayerARSpinnerTopGame
{
    public static string PlayerName { get; set; }
    public static int SelectedSpinner { get; set; }
    public static FriendMatch Match { get; set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSelection()
    {
        PlayerName = null;
        SelectedSpinner = 0;
        Match = default;
        PlayerProfiles.ResetSession();
    }
}
