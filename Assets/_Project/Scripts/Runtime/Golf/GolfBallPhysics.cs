using UnityEngine;

/// <summary>
/// golf ball flight and roll model for a Rigidbody.
/// Unity units are meters, kilograms, and seconds.
/// Attach this to a ball with a SphereCollider and non-kinematic Rigidbody.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public sealed class GolfBallPhysics : MonoBehaviour
{
    [Header("Real ball dimensions")]
    [SerializeField, Min(0.001f)] private float radius = 0.021335f; // 42.67 mm diameter

    [Header("Flight")]
    [Tooltip("Dimensionless aerodynamic drag coefficient. A dimpled golf ball is roughly 0.20-0.30.")]
    [SerializeField, Range(0f, 1f)] private float dragCoefficient = 0.25f;
    [Tooltip("How strongly backspin/sidespin bends the flight. Tune after club impact feels right.")]
    [SerializeField, Range(0f, 0.001f)] private float magnusCoefficient = 0.0002f;
    [SerializeField, Min(0f)] private float maxMagnusAcceleration = 30f;

    [Header("Ground")]
    [Tooltip("Acceleration removed from a rolling ball. 0.35-0.60 feels like a normal putting green.")]
    [SerializeField, Range(0f, 3f)] private float rollingResistance = 0.45f;
    [SerializeField, Range(0f, 1f)] private float groundNormalThreshold = 0.55f;
    [SerializeField, Min(0f)] private float stopSpeed = 0.035f;

    private const float AirDensity = 1.225f; // kg/m^3 at sea level
    private Rigidbody body;  // Rigidbody component of the golf ball
    private bool isGrounded;  // Whether the ball is touching the ground or not
    private Vector3 groundNormal = Vector3.up;  // Normal vector of the ground surface

    public Rigidbody Body => body;
    public float Radius => radius;
    public bool IsGrounded => isGrounded;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.mass = 0.04593f; // Official maximum golf ball mass in kg.
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.maxAngularVelocity = 800f; // Enough headroom for a struck ball's spin.
    }

// physics update loop
    private void FixedUpdate()
    {
        ApplyFlightForces();
        ApplyRollingResistance();
        isGrounded = false; // Re-established by collision callbacks during this physics step.
    }

    /// <summary>
    /// Starts a shot. velocity is metres/second; spin is radians/second around world axes.
    /// Example: Launch(transform.forward * 45f + Vector3.up * 15f, transform.right * -320f);
    /// </summary>
    public void Launch(Vector3 velocity, Vector3 spin)
    {
        body.linearVelocity = velocity;
        body.angularVelocity = spin;
        body.WakeUp();
    }

// forces during flight
    private void ApplyFlightForces()
    {
        Vector3 velocity = body.linearVelocity;
        float speed = velocity.magnitude;
        if (speed < 0.01f)
            return;

        // Fd / m = 0.5 * rho * Cd * area * v^2 / mass.
        float area = Mathf.PI * radius * radius;
        float dragAcceleration = 0.5f * AirDensity * dragCoefficient * area * speed * speed / body.mass;
        body.AddForce(-velocity.normalized * dragAcceleration, ForceMode.Acceleration);

        // Magnus force causes backspin to lift and sidespin to curve the ball.
        Vector3 magnusAcceleration = magnusCoefficient * Vector3.Cross(body.angularVelocity, velocity);
        body.AddForce(Vector3.ClampMagnitude(magnusAcceleration, maxMagnusAcceleration), ForceMode.Acceleration);
    }


// rolling friction when the ball is on the ground
    private void ApplyRollingResistance()
    {
        if (!isGrounded)
            return;

        Vector3 planarVelocity = Vector3.ProjectOnPlane(body.linearVelocity, groundNormal);
        float speed = planarVelocity.magnitude;
        if (speed <= stopSpeed)
        {
            body.linearVelocity = Vector3.Project(body.linearVelocity, groundNormal);
            body.angularVelocity = Vector3.zero;
            return;
        }

        body.AddForce(-planarVelocity.normalized * rollingResistance, ForceMode.Acceleration);
    }

// collisions on the ground
    private void OnCollisionStay(Collision collision)
    {
        foreach (ContactPoint contact in collision.contacts)
        {
            if (contact.normal.y < groundNormalThreshold)
                continue;

            isGrounded = true;
            groundNormal = contact.normal;
            return;
        }
    }
}
