using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using InputDevice = UnityEngine.XR.InputDevice;
using CommonUsages = UnityEngine.XR.CommonUsages;

/// <summary>
/// Controls the virtual golf clubs and detects hits on the ball.
/// A switches clubs when enabled. B resets the ball.
/// C and R provide keyboard controls for testing.
/// </summary>
public sealed class VirtualGolfClub : MonoBehaviour
{
    [Header("Golf ball")]
    [SerializeField] private GolfBallPhysics ball;

    [Header("Club objects")]
    [SerializeField] private GameObject putter;
    [SerializeField] private Transform putterFace;

    [SerializeField] private GameObject driver;
    [SerializeField] private Transform driverFace;

    [Header("Scene settings")]
    [SerializeField] private bool allowClubSwitching = true;
    [SerializeField] private bool startWithDriver;

    [Header("Contact")]
    [SerializeField, Min(0.001f)]
    private float contactRadius = 0.035f;

    [SerializeField, Min(0f)]
    private float minimumSpeed = 0.5f;

    [SerializeField, Min(0f)]
    private float putterSpeedMultiplier = 1f;

    [SerializeField, Min(0f)]
    private float driverSpeedMultiplier = 1.2f;

    [SerializeField, Range(0f, 45f)]
    private float driverLaunchAngle = 16f;

    [SerializeField, Min(0f)]
    private float maximumSpeed = 60f;

    [Header("Next shot")]
    [SerializeField, Min(0f)]
    private float stoppedSpeed = 0.08f;

    [SerializeField, Min(0f)]
    private float stoppedTimeRequired = 0.5f;

    private int selectedClub;
    private bool switchButtonHeld;
    private bool resetButtonHeld;
    private bool hasPreviousPosition;
    private bool hasHitBall;

    private float stoppedTimer;
    private GolfBallPhysics shotBall;

    private Vector3 previousPosition;
    private Vector3 ballStartPosition;
    private Quaternion ballStartRotation;

    public event System.Action Hit;
    public bool CanHit = true;

    private Transform CurrentFace =>
        selectedClub == 0 ? putterFace : driverFace;

    private void Start()
    {
        if (ball == null ||
            putter == null || putterFace == null ||
            driver == null || driverFace == null)
        {
            Debug.LogError(
                "VirtualGolfClub: assign the ball, both clubs, " +
                "and both clubface points in the Inspector.",
                this
            );

            enabled = false;
            return;
        }

        ballStartPosition = ball.transform.position;
        ballStartRotation = ball.transform.rotation;

        SelectClub(startWithDriver ? 1 : 0);
    }

    private void Update()
    {
        InputDevice rightController =
            InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        bool switchPressed = false;
        bool resetPressed = false;

        if (rightController.isValid)
        {
            rightController.TryGetFeatureValue(
                CommonUsages.primaryButton,
                out switchPressed
            );

            rightController.TryGetFeatureValue(
                CommonUsages.secondaryButton,
                out resetPressed
            );
        }

        // A switches clubs once per press, if this scene allows it.
        if (allowClubSwitching &&
            switchPressed &&
            !switchButtonHeld)
        {
            SwitchClub();
        }

        switchButtonHeld = switchPressed;

        // B returns the ball to its starting position.
        if (resetPressed && !resetButtonHeld)
        {
            ResetBall();
        }

        resetButtonHeld = resetPressed;

        // Keyboard controls for testing in Unity.
        if (Keyboard.current != null)
        {
            if (allowClubSwitching &&
                Keyboard.current.cKey.wasPressedThisFrame)
            {
                SwitchClub();
            }

            if (Keyboard.current.rKey.wasPressedThisFrame)
            {
                ResetBall();
            }
        }

        // Allow another shot after the ball has stopped.
        if (hasHitBall)
        {
            if (shotBall == null || shotBall.Body.linearVelocity.magnitude <= stoppedSpeed)
            {
                stoppedTimer += Time.deltaTime;

                if (stoppedTimer >= stoppedTimeRequired)
                {
                    Rearm();
                }
            }
            else
            {
                stoppedTimer = 0f;
            }
        }
    }

    private void SwitchClub()
    {
        SelectClub(selectedClub == 0 ? 1 : 0);
    }

    private void SelectClub(int clubIndex)
    {
        selectedClub = clubIndex;

        putter.SetActive(selectedClub == 0);
        driver.SetActive(selectedClub == 1);

        // Don't mistake switching between face points for a swing.
        hasPreviousPosition = false;

        Debug.Log(
            selectedClub == 0
                ? "Putter selected"
                : "Driver selected"
        );
    }

    private void LateUpdate()
    {
        Vector3 currentPosition = CurrentFace.position;

        if (hasPreviousPosition &&
            CanHit &&
            !hasHitBall &&
            Time.deltaTime > 0f)
        {
            Vector3 movement =
                currentPosition - previousPosition;

            float distance = movement.magnitude;
            float speed = distance / Time.deltaTime;

            if (speed >= minimumSpeed && distance > 0.0001f)
            {
                GolfBallPhysics hitBall = FindBallAlongSwing(previousPosition, movement);

                if (hitBall != null)
                {
                    float multiplier = selectedClub == 0
                        ? putterSpeedMultiplier
                        : driverSpeedMultiplier;

                    float launchSpeed = Mathf.Min(
                        speed * multiplier,
                        maximumSpeed
                    );

                    Vector3 launchDirection = movement.normalized;
                    Vector3 spin = Vector3.zero;

                    if (selectedClub == 1)
                    {
                        // A driver turns the mostly horizontal controller swing into
                        // a lofted shot instead of a ground-level push.
                        Vector3 downRange = Vector3.ProjectOnPlane(movement, Vector3.up).normalized;
                        if (downRange.sqrMagnitude > 0.0001f)
                        {
                            float angle = driverLaunchAngle * Mathf.Deg2Rad;
                            launchDirection =
                                downRange * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle);
                            spin = Vector3.Cross(launchDirection, Vector3.up) *
                                Mathf.Min(launchSpeed * 8f, 350f);
                        }
                    }

                    Vector3 launchVelocity = launchDirection * launchSpeed;

                    hitBall.Launch(launchVelocity, spin);

                    hasHitBall = true;
                    shotBall = hitBall;
                    stoppedTimer = 0f;

                    Hit?.Invoke();
                }
            }
        }

        previousPosition = currentPosition;
        hasPreviousPosition = true;
    }

    public void ResetBall()
    {
        ball.Body.position = ballStartPosition;
        ball.Body.rotation = ballStartRotation;
        ball.Body.linearVelocity = Vector3.zero;
        ball.Body.angularVelocity = Vector3.zero;
        ball.Body.WakeUp();

        Rearm();
    }

    public void Rearm()
    {
        hasHitBall = false;
        hasPreviousPosition = false;
        stoppedTimer = 0f;
        shotBall = null;
    }

    private GolfBallPhysics FindBallAlongSwing(Vector3 start, Vector3 movement)
    {
        GolfBallPhysics nearestBall = null;
        float nearestDistanceSquared = float.PositiveInfinity;

        foreach (GolfBallPhysics candidate in
            FindObjectsByType<GolfBallPhysics>(FindObjectsSortMode.None))
        {
            if (!candidate.isActiveAndEnabled)
                continue;

            Vector3 toBall = candidate.transform.position - start;
            float alongPath = Mathf.Clamp01(Vector3.Dot(toBall, movement) / movement.sqrMagnitude);
            Vector3 closestPoint = start + movement * alongPath;
            float distanceSquared = (closestPoint - candidate.transform.position).sqrMagnitude;
            float combinedRadius = contactRadius + candidate.Radius;

            if (distanceSquared <= combinedRadius * combinedRadius &&
                distanceSquared < nearestDistanceSquared)
            {
                nearestBall = candidate;
                nearestDistanceSquared = distanceSquared;
            }
        }

        return nearestBall;
    }
}
