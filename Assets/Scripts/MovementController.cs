using UnityEngine;

public class MovementController : MonoBehaviour
{
    public Joystick joystick;
    public float speed = 2f;
    public float maxVelocityChange = 4f;
    public float tiltAmount = 10f;

    private Rigidbody body;
    private SpinnerLoadout loadout;
    private Transform practiceTarget;
    public float SteeringEffort { get; private set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        Vector2 input = practiceTarget ? PracticeInput() : new Vector2(joystick.Horizontal, joystick.Vertical);
        SteeringEffort = Mathf.Clamp01(input.magnitude);
        body.MoveRotation(Quaternion.Euler(input.y * speed * tiltAmount, 0, -input.x * speed * tiltAmount));

        if (SteeringEffort < 0.03f)
        {
            return;
        }

        Vector3 direction = new(input.x, 0f, input.y);
        Vector3 velocityChange = direction * speed - body.linearVelocity;
        velocityChange.y = 0f;
        float acceleration = Mathf.Lerp(0.55f, 1.8f, loadout.Steering / 5f);
        body.AddForce(Vector3.ClampMagnitude(velocityChange * acceleration, maxVelocityChange), ForceMode.Acceleration);
    }

    public void Configure(SpinnerLoadout spinnerLoadout, Transform botTarget)
    {
        loadout = spinnerLoadout;
        practiceTarget = botTarget;
    }

    private Vector2 PracticeInput()
    {
        Vector3 offset = practiceTarget.position - transform.position;
        Vector2 toward = new(offset.x, offset.z);
        float sweep = Mathf.SmoothStep(0f, 0.65f, Mathf.PingPong(Time.time / 1.8f, 1f));
        Vector2 tangent = new(-toward.y, toward.x);
        return (toward.normalized + tangent.normalized * sweep).normalized * 0.8f;
    }
}
