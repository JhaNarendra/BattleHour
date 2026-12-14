using Fusion;
using TMPro;
using UnityEngine;

public class PlayerSetup : NetworkBehaviour
{
    public TextMeshProUGUI playerNameText;

    [Networked]
    public NetworkString<_32> PlayerName { get; set; }

    [Networked] public NetworkBool ReadyForLaunch { get; set; }
    [Networked] public TickTimer LaunchTimer { get; set; }
    public bool HasLaunched { get; private set; }
    public bool IsPractice { get; private set; }
    public bool IsPracticeBot { get; private set; }
    public SpinnerTip Tip { get; private set; }

    private bool isLocalSpinner;
    private MovementController movement;
    private Rigidbody body;
    private RigidbodyConstraints launchConstraints;
    private Spinner spinner;

    public override void Spawned()
    {
        isLocalSpinner = Object.HasStateAuthority;
        movement = GetComponent<MovementController>();
        spinner = GetComponent<Spinner>();
        movement.enabled = false;
        movement.joystick.gameObject.SetActive(false);
        spinner.enabled = false;

        if (isLocalSpinner)
        {
            body = GetComponent<Rigidbody>();
            launchConstraints = body.constraints;
            body.constraints = RigidbodyConstraints.FreezeAll;
        }

        if (playerNameText)
        {
            playerNameText.richText = false;
            if (isLocalSpinner && !IsPracticeBot)
            {
                playerNameText.text = "YOU";
                playerNameText.color = Color.red;
            }
        }
    }

    public void Launch()
    {
        HasLaunched = true;
        spinner.enabled = true;
        if (isLocalSpinner)
        {
            body.constraints = launchConstraints;
            movement.enabled = true;
            movement.joystick.gameObject.SetActive(!IsPracticeBot);
        }
    }

    public void Configure(SpinnerLoadout loadout, bool practice, Transform botTarget)
    {
        Tip = loadout.Tip;
        IsPractice = practice;
        IsPracticeBot = botTarget != null;
        GetComponent<MovementController>().Configure(loadout, botTarget);
    }

    public void FreezePractice()
    {
        HasLaunched = false;
        movement.enabled = false;
        movement.joystick.gameObject.SetActive(false);
        spinner.enabled = false;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.constraints = RigidbodyConstraints.FreezeAll;
    }

    public override void Render()
    {
        if (playerNameText && (!isLocalSpinner || IsPracticeBot))
        {
            playerNameText.text = PlayerName.ToString();
        }
    }
}
