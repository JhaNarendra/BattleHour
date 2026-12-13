using UnityEngine;

public class MovementController : MonoBehaviour
{
    public Joystick joystick;
    public float speed = 2f;
    public float maxVelocityChange = 4f;
    public float tiltAmount = 10f;

    private Rigidbody body;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        float horizontal = joystick.Horizontal;
        float vertical = joystick.Vertical;
        body.MoveRotation(Quaternion.Euler(vertical * speed * tiltAmount, 0, -horizontal * speed * tiltAmount));

        Vector3 direction = transform.right * horizontal + transform.forward * vertical;
        if (direction == Vector3.zero)
        {
            return;
        }

        Vector3 velocityChange = direction.normalized * speed - body.linearVelocity;
        velocityChange.x = Mathf.Clamp(velocityChange.x, -maxVelocityChange, maxVelocityChange);
        velocityChange.y = 0f;
        velocityChange.z = Mathf.Clamp(velocityChange.z, -maxVelocityChange, maxVelocityChange);
        body.AddForce(velocityChange, ForceMode.Acceleration);
    }
}
