using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using InputDevice = UnityEngine.XR.InputDevice;
using CommonUsages = UnityEngine.XR.CommonUsages;

/// <summary>
/// Controls the virtual golf clubs and detects hits on golf balls.
/// Right A: switch clubs, if enabled.
/// Right B: reset the assigned ball.
/// Left X/Y: adjust the club mount.
/// Keyboard C/R: switch clubs or reset for testing.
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

    [Header("Club height adjustment")]
    [SerializeField] private Transform clubMount;
    [SerializeField, Min(0f)] private float adjustmentStep = 0.02f;
    [SerializeField, Min(0f)] private float maxAdjustment = 0.30f;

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

    [Header("Multi-ball contact")]
    [SerializeField, Min(0.01f)]
    private float ballHitCooldown = 0.2f;

    private int selectedClub;

    private bool switchButtonHeld;
    private bool resetButtonHeld;
    private bool xHeld;
    private bool yHeld;
    private bool hasPreviousPosition;

    private float heightAdjustment;

    private readonly Dictionary<GolfBallPhysics, float>
        nextHitTimeByBall = new();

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

        // Right A switches clubs once per press, if enabled.
        if (allowClubSwitching &&
            switchPressed &&
            !switchButtonHeld)
        {
            SwitchClub();
        }

        switchButtonHeld = switchPressed;

        // Right B resets the assigned ball.
        if (resetPressed && !resetButtonHeld)
        {
            ResetBall();
        }

        resetButtonHeld = resetPressed;

        // Keyboard controls for testing in the Editor.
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

        AdjustClubMount();
    }

    private void AdjustClubMount()
    {
        InputDevice leftController =
            InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);

        bool xPressed = false;
        bool yPressed = false;

        if (leftController.isValid)
        {
            leftController.TryGetFeatureValue(
                CommonUsages.primaryButton,
                out xPressed
            );

            leftController.TryGetFeatureValue(
                CommonUsages.secondaryButton,
                out yPressed
            );
        }

        if (clubMount != null)
        {
            float change = 0f;

            // Left Y raises the mount.
            if (yPressed && !yHeld)
                change += adjustmentStep;

            // Left X lowers the mount.
            if (xPressed && !xHeld)
                change -= adjustmentStep;

            float newAdjustment = Mathf.Clamp(
                heightAdjustment + change,
                -maxAdjustment,
                maxAdjustment
            );

            float actualChange =
                newAdjustment - heightAdjustment;

            Vector3 shaftDirection =
                clubMount.localRotation * Vector3.down;

            clubMount.localPosition += shaftDirection * actualChange;
            heightAdjustment = newAdjustment;

            // Don't count an adjustment as a swing.
            if (actualChange != 0f)
                hasPreviousPosition = false;
        }

        xHeld = xPressed;
        yHeld = yPressed;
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

        // Don't mistake the change in face position for a swing.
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
            Time.deltaTime > 0f)
        {
            Vector3 movement =
                currentPosition - previousPosition;

            float distance = movement.magnitude;
            float speed = distance / Time.deltaTime;

            if (speed >= minimumSpeed && distance > 0.0001f)
            {
                GolfBallPhysics hitBall =
                    FindBallAlongSwing(previousPosition, movement);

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
                        // Give driver shots a configurable launch angle.
                        Vector3 downRange = Vector3.ProjectOnPlane(
                            movement,
                            Vector3.up
                        ).normalized;

                        if (downRange.sqrMagnitude > 0.0001f)
                        {
                            float angle =
                                driverLaunchAngle * Mathf.Deg2Rad;

                            launchDirection =
                                downRange * Mathf.Cos(angle) +
                                Vector3.up * Mathf.Sin(angle);

                            spin = Vector3.Cross(
                                launchDirection,
                                Vector3.up
                            ) * Mathf.Min(launchSpeed * 8f, 350f);
                        }
                    }

                    Vector3 launchVelocity =
                        launchDirection * launchSpeed;

                    hitBall.Launch(launchVelocity, spin);

                    nextHitTimeByBall[hitBall] =
                        Time.time + ballHitCooldown;

                    Hit?.Invoke();
                }
            }
        }

        previousPosition = currentPosition;
        hasPreviousPosition = true;
    }

    public void ResetBall()
    {
        BallIntoCup cup = ball.GetComponent<BallIntoCup>();

        if (cup != null)
        cup.RestoreBall();

        ball.Body.position = ballStartPosition;
        ball.Body.rotation = ballStartRotation;
        ball.Body.linearVelocity = Vector3.zero;
        ball.Body.angularVelocity = Vector3.zero;
        ball.Body.WakeUp();

        Rearm();
    }
    public void Rearm()
    {
        hasPreviousPosition = false;
        nextHitTimeByBall.Clear();
    }

    private GolfBallPhysics FindBallAlongSwing(
        Vector3 start,
        Vector3 movement)
    {
        GolfBallPhysics nearestBall = null;
        float nearestDistanceSquared = float.PositiveInfinity;

        foreach (GolfBallPhysics candidate
                 in FindObjectsByType<GolfBallPhysics>())
        {
            if (!candidate.isActiveAndEnabled)
                continue;

            if (nextHitTimeByBall.TryGetValue(
                    candidate,
                    out float nextHitTime
                ) &&
                Time.time < nextHitTime)
            {
                continue;
            }

            Vector3 toBall = candidate.transform.position - start;

            float alongPath = Mathf.Clamp01(
                Vector3.Dot(toBall, movement) / movement.sqrMagnitude
            );

            Vector3 closestPoint =
                start + movement * alongPath;

            float distanceSquared =
                (closestPoint - candidate.transform.position).sqrMagnitude;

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