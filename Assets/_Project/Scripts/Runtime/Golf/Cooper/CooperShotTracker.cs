
using UnityEngine;

public class CooperShotTracker : MonoBehaviour
{
    public GolfBallPhysics ball;
    public VirtualGolfClub club;

    private Vector3 startPosition;
    private bool tracking;
    private bool airborne;
    private bool landed;
    private float stillTime;

    public float carryYards;
    public float totalYards;
    public float ballSpeedMPH;
    public float launchAngle;
    public float spinRPM;
    public float bestShot;
    public int shotsTaken;

    void OnEnable()
    {
        if (club != null)
            club.Hit += StartShot;
    }

    void OnDisable()
    {
        if (club != null)
            club.Hit -= StartShot;
    }

    void StartShot()
    {
        if (ball == null || ball.Body == null)
            return;

        if (tracking)
            return;

        Vector3 velocity = ball.Body.linearVelocity;

        if (velocity.magnitude < 0.5f)
            return;

        startPosition = ball.Body.position;

        ballSpeedMPH = velocity.magnitude * 2.23694f;

        float horizontalSpeed =
            new Vector2(velocity.x, velocity.z).magnitude;

        launchAngle = Mathf.Atan2(
            velocity.y, horizontalSpeed) * Mathf.Rad2Deg;

        spinRPM = ball.Body.angularVelocity.magnitude
            * 60f / (2f * Mathf.PI);

        carryYards = 0f;
        totalYards = 0f;
        stillTime = 0f;

        airborne = false;
        landed = false;
        tracking = true;
        shotsTaken++;
    }

    void Update()
    {
        if (!tracking || ball == null)
            return;

        Vector3 displacement =
            ball.Body.position - startPosition;

        displacement.y = 0f;

        totalYards = displacement.magnitude * 1.09361f;

        if (!ball.IsGrounded && displacement.magnitude > 0.1f)
            airborne = true;

        if (airborne && !landed)
        {
            carryYards = totalYards;

            if (ball.IsGrounded)
                landed = true;
        }

        if (ball.Body.linearVelocity.magnitude < 0.1f)
            stillTime += Time.deltaTime;
        else
            stillTime = 0f;

        if (stillTime > 1f)
        {
            tracking = false;
            bestShot = Mathf.Max(bestShot, totalYards);

            Debug.Log(
                "Shot " + shotsTaken +
                " | Carry: " + carryYards.ToString("F1") +
                " yds | Total: " + totalYards.ToString("F1") +
                " yds | Speed: " + ballSpeedMPH.ToString("F1") +
                " mph"
            );
        }
    }
}
