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

    [SerializeField] private float common_Damage_Coefficient = 0.04f;
    [SerializeField] private bool isDefender;

    [Header("Player Type Damage Coefficients")]
    [SerializeField] private float doDamage_Coefficient_Attacker = 10f;
    [SerializeField] private float getDamaged_Coefficient_Attacker = 1.2f;
    [SerializeField] private float doDamage_Coefficient_Defender = 0.75f;
    [SerializeField] private float getDamaged_Coefficient_Defender = 0.2f;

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
        initialSpinSpeed = isDefender ? 4400f : spinnerScript.spinSpeed;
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

        TravelSpeed = body.linearVelocity.magnitude;
        if (RespawnTimer.Expired(Runner))
        {
            RespawnTimer = TickTimer.None;
            SpinSpeed = initialSpinSpeed;
            body.constraints = liveConstraints;
            body.rotation = Quaternion.identity;
            movement.enabled = true;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!Object || !Object.IsValid || !Object.HasStateAuthority || !playerSetup.HasLaunched || SpinSpeed <= 0f ||
            collision.rigidbody == null || !collision.rigidbody.TryGetComponent(out BattleScript opponent) ||
            !opponent.Object || !opponent.Object.IsValid || !opponent.playerSetup.HasLaunched || opponent.SpinSpeed <= 0f ||
            opponent.TravelSpeed <= body.linearVelocity.magnitude)
        {
            return;
        }

        float attack = opponent.isDefender ? opponent.doDamage_Coefficient_Defender : opponent.doDamage_Coefficient_Attacker;
        float defense = isDefender ? getDamaged_Coefficient_Defender : getDamaged_Coefficient_Attacker;
        float damage = opponent.TravelSpeed * 3600f * opponent.common_Damage_Coefficient * attack * defense;
        if (!isDefender && damage > 1000f)
        {
            damage = 400f;
        }

        SpinSpeed -= damage;
        if (SpinSpeed < 100f)
        {
            SpinSpeed = 0f;
            TravelSpeed = 0f;
            RespawnTimer = TickTimer.CreateFromSeconds(Runner, 8f);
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

        if (Object.HasStateAuthority)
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
