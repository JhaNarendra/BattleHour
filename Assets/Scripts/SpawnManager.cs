using Fusion;
using UnityEngine;

public class SpawnManager : MonoBehaviour
{
    public GameObject[] playerPrefabs;
    public Transform[] spawnPositions;

    public PlayerSetup SpawnLocalSpinner(NetworkRunner runner, int spawnIndex)
    {
        int selectedSpinner = Mathf.Clamp(MultiplayerARSpinnerTopGame.SelectedSpinner, 0, playerPrefabs.Length - 1);
        Transform spawnPoint = spawnPositions[spawnIndex];
        string playerName = MultiplayerARSpinnerTopGame.PlayerName ?? "Player";

        NetworkObject spinner = runner.Spawn(
            playerPrefabs[selectedSpinner],
            spawnPoint.position,
            spawnPoint.rotation,
            runner.LocalPlayer,
            (_, spawnedSpinner) => spawnedSpinner.GetComponent<PlayerSetup>().PlayerName = playerName);

        if (!spinner)
        {
            throw new System.InvalidOperationException("Fusion could not spawn the selected spinner.");
        }

        runner.SetPlayerObject(runner.LocalPlayer, spinner);
        return spinner.GetComponent<PlayerSetup>();
    }
}
