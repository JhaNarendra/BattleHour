using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BattleScript : NetworkBehaviour
{
    [SerializeField] private Spinner spinnerScript;
    [SerializeField] private GameObject uI_3D_Gameobject;
    [SerializeField] private GameObject deathPanelUIPrefab;
    [SerializeField] private Image spinSpeedBar_Image;
    [SerializeField] private TextMeshProUGUI spinSpeedRatio_Text;

    [SerializeField] private int bodyIndex;

    [Networked] public float SpinSpeed { get; private set; }
    [Networked] public float TravelSpeed { get; private set; }
    [Networked] private TickTimer RespawnTimer { get; set; }

    private Rigidbody body;
    private RigidbodyConstraints liveConstraints;
    private MovementController movement;
    private PlayerSetup playerSetup;
    private float initialSpinSpeed;
    private float displayedSpinSpeed = -1f;
    private GameObject deathPanel;
    private Text respawnTimeText;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        liveConstraints = body.constraints;
        movement = GetComponent<MovementController>();
        playerSetup = GetComponent<PlayerSetup>();
        initialSpinSpeed = spinnerScript.spinSpeed;
    }

    public override void Spawned()
    {
        if (Object.HasStateAuthority)
        {
            SpinSpeed = initialSpinSpeed;
        }

        Render();
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority || !playerSetup.HasLaunched)
        {
            return;
        }

        if (RespawnTimer.Expired(Runner))
        {
            RespawnTimer = TickTimer.None;
            SpinSpeed = initialSpinSpeed;
            body.constraints = liveConstraints;
            body.rotation = Quaternion.identity;
            movement.enabled = true;
        }

        if (SpinSpeed > 0f)
        {
            TravelSpeed = PlanarSpeed(body.linearVelocity);
            SpinnerLoadout loadout = new(bodyIndex, playerSetup.Tip);
            float friction = Mathf.Lerp(115f, 43f, loadout.Efficiency / 5f);
            float steeringDrain = playerSetup.Tip == SpinnerTip.Grip ? 24f : 12f;
            LoseSpin((friction + steeringDrain * movement.SteeringEffort) * Runner.DeltaTime);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!Object || !Object.IsValid || !Object.HasStateAuthority || !playerSetup.HasLaunched || SpinSpeed <= 0f ||
            collision.rigidbody == null || !collision.rigidbody.TryGetComponent(out BattleScript opponent) ||
            !opponent.Object || !opponent.Object.IsValid || !opponent.playerSetup.HasLaunched || opponent.SpinSpeed <= 0f)
        {
            return;
        }

        float closingSpeed = PlanarSpeed(collision.relativeVelocity);
        if (closingSpeed < 0.3f || opponent.TravelSpeed < 0.25f)
        {
            return;
        }
        float impact = Mathf.Lerp(0.7f, 1.5f, SpinnerBody.Get(opponent.bodyIndex).Impact / 5f);
        float received = Mathf.Lerp(1.2f, 0.65f, SpinnerBody.Get(bodyIndex).Stability / 5f);
        LoseSpin(Mathf.Min(560f, closingSpeed * 135f * impact * received));
    }

    private static float PlanarSpeed(Vector3 velocity) => new Vector2(velocity.x, velocity.z).magnitude;

    private void LoseSpin(float damage)
    {
        SpinSpeed = Mathf.Max(0f, SpinSpeed - damage);
        if (SpinSpeed <= 0f)
        {
            TravelSpeed = 0f;
            if (!playerSetup.IsPractice)
            {
                RespawnTimer = TickTimer.CreateFromSeconds(Runner, 8f);
            }
            movement.enabled = false;
            body.constraints = RigidbodyConstraints.None;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
    }

    public override void Render()
    {
        bool isAlive = SpinSpeed > 0f;
        if (displayedSpinSpeed != SpinSpeed)
        {
            displayedSpinSpeed = SpinSpeed;
            spinnerScript.spinSpeed = SpinSpeed;
            spinSpeedBar_Image.fillAmount = SpinSpeed / initialSpinSpeed;
            spinSpeedRatio_Text.text = $"{SpinSpeed:F0}/{initialSpinSpeed:F0}";
            uI_3D_Gameobject.SetActive(isAlive);
        }

        if (Object.HasStateAuthority && !playerSetup.IsPractice)
        {
            RenderRespawnPanel(isAlive);
        }
    }

    private void RenderRespawnPanel(bool isAlive)
    {
        if (isAlive)
        {
            if (deathPanel && deathPanel.activeSelf)
            {
                deathPanel.SetActive(false);
            }

            return;
        }

        if (!deathPanel)
        {
            GameObject canvas = GameObject.Find("Canvas");
            if (!canvas)
            {
                return;
            }

            deathPanel = Instantiate(deathPanelUIPrefab, canvas.transform);
            respawnTimeText = deathPanel.transform.Find("RespawnTimeText").GetComponent<Text>();
        }

        if (!deathPanel.activeSelf)
        {
            deathPanel.SetActive(true);
        }

        respawnTimeText.text = (RespawnTimer.RemainingTime(Runner) ?? 0f).ToString("0.00");
    }

    private void OnDestroy()
    {
        if (deathPanel)
        {
            Destroy(deathPanel);
        }
    }
}
