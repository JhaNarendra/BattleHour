using UnityEngine;

public static class MultiplayerARSpinnerTopGame
{
    public static string PlayerName { get; set; }
    public static int SelectedSpinner { get; set; }
    public static FriendMatch Match { get; set; }
    public static bool OpeningGarage { get; set; }
    public static SpinnerLoadout? PracticeLoadout { get; set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSelection()
    {
        PlayerName = null;
        SelectedSpinner = 0;
        Match = default;
        OpeningGarage = false;
        PracticeLoadout = null;
        PlayerProfiles.ResetSession();
    }
}
