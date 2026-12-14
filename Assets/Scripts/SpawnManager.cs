using Fusion;
using UnityEngine;

public class SpawnManager : MonoBehaviour
{
    public GameObject[] playerPrefabs;
    public Transform[] spawnPositions;

    public PlayerSetup SpawnLocalSpinner(NetworkRunner runner, int spawnIndex)
    {
        SpinnerLoadout loadout = new(MultiplayerARSpinnerTopGame.SelectedSpinner, PlayerProfiles.EquippedTip);
        PlayerSetup spinner = SpawnSpinner(runner, spawnIndex, loadout, false);
        runner.SetPlayerObject(runner.LocalPlayer, spinner.Object);
        return spinner;
    }

    public PlayerSetup SpawnSpinner(NetworkRunner runner, int spawnIndex, SpinnerLoadout loadout, bool practice, Transform botTarget = null)
    {
        Transform spawnPoint = spawnPositions[spawnIndex];
        string playerName = botTarget ? "PRACTICE BOT" : MultiplayerARSpinnerTopGame.PlayerName ?? "Player";

        NetworkObject spinner = runner.Spawn(
            playerPrefabs[loadout.BodyIndex],
            spawnPoint.position,
            spawnPoint.rotation,
            runner.LocalPlayer,
            (_, spawnedSpinner) =>
            {
                PlayerSetup setup = spawnedSpinner.GetComponent<PlayerSetup>();
                setup.PlayerName = playerName;
                setup.Configure(loadout, practice, botTarget);
            });

        if (!spinner)
        {
            throw new System.InvalidOperationException("Fusion could not spawn the selected spinner.");
        }

        return spinner.GetComponent<PlayerSetup>();
    }
}
