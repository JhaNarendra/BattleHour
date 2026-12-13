using System.Collections;
using UnityEngine;
using UnityEngine.UI;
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

    private void Start()
    {
        uI_Selection.SetActive(true);
        uI_AfterSelection.SetActive(false);
        playerSelectionNumber = Mathf.Clamp(MultiplayerARSpinnerTopGame.SelectedSpinner, 0, spinnerTopModels.Length - 1);
        playerSwitcherTransform.rotation *= Quaternion.Euler(0, 90 * playerSelectionNumber, 0);
        ShowModelType();
    }

    public void NextPlayer() => SwitchSpinner(1);
    public void PreviousPlayer() => SwitchSpinner(-1);

    private void SwitchSpinner(int direction)
    {
        if (rotating)
        {
            return;
        }

        playerSelectionNumber = (playerSelectionNumber + direction + spinnerTopModels.Length) % spinnerTopModels.Length;
        ShowModelType();
        StartCoroutine(Rotate(90 * direction));
    }

    private void ShowModelType()
    {
        playerModelType_Text.text = playerSelectionNumber < 2 ? "Attack" : "Defend";
    }

    public void OnSelectButtonClicked()
    {
        if (rotating)
        {
            return;
        }
        PlayerProfiles.RememberSpinner(playerSelectionNumber);
        uI_Selection.SetActive(false);
        uI_AfterSelection.SetActive(true);
    }

    public void OnReSelectButtonClicked()
    {
        uI_Selection.SetActive(true);
        uI_AfterSelection.SetActive(false);
    }

    public void OnBattleButtonClicked() => Load("Scene_Gameplay");
    public void OnBackButtonClicked() => Load("Scene_Lobby");

    private void Load(string scene)
    {
        if (!loadingScene)
        {
            loadingScene = true;
            SceneLoader.Instance.LoadScene(scene);
        }
    }

    private IEnumerator Rotate(float angle)
    {
        rotating = true;
        next_Button.interactable = false;
        previous_Button.interactable = false;
        Quaternion initial = playerSwitcherTransform.rotation;
        Quaternion target = initial * Quaternion.Euler(0, angle, 0);
        const float duration = 1f;
        float elapsed = 0;
        while (elapsed < duration)
        {
            playerSwitcherTransform.rotation = Quaternion.Slerp(initial, target, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        playerSwitcherTransform.rotation = target;
        next_Button.interactable = true;
        previous_Button.interactable = true;
        rotating = false;
    }
}
