using System.Collections;
using UnityEngine;

// Detects a ball near an existing pin and makes it sink into the cup.
[RequireComponent(typeof(GolfBallPhysics))]
public class BallIntoCup : MonoBehaviour
{
    [SerializeField] private float captureRadius = 0.12f;
    [SerializeField] private float maximumCaptureSpeed = 1.5f;
    [SerializeField] private float sinkDepth = 0.12f;
    [SerializeField] private float sinkDuration = 0.4f;

    private Rigidbody body;
    private Collider ballCollider;
    private bool inCup;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        ballCollider = GetComponent<SphereCollider>();
    }

    private void Update()
    {
        // Only capture a ball that is moving slowly enough.
        if (inCup || body.linearVelocity.magnitude > maximumCaptureSpeed)
            return;

        // Check the positions of all three existing pins.
        for (int i = 1; i <= 3; i++)
        {
            GameObject pin = GameObject.Find("Pin " + i);

            if (pin == null)
                continue;

            Vector3 difference =
                transform.position - pin.transform.position;

            Vector2 horizontal =
                new Vector2(difference.x, difference.z);

            if (horizontal.magnitude <= captureRadius &&
                Mathf.Abs(difference.y) < 0.12f)
            {
                StartCoroutine(SinkIntoCup(pin.transform));
                break;
            }
        }
    }

    private IEnumerator SinkIntoCup(Transform pin)
    {
        inCup = true;

        // Stop the ball and let it pass through the solid green.
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.isKinematic = true;

        if (ballCollider != null)
            ballCollider.enabled = false;

        Vector3 start = transform.position;

        Vector3 end = new Vector3(
            pin.position.x,
            start.y - sinkDepth,
            pin.position.z
        );

        float elapsed = 0f;

        // Move the ball down into the visible cup.
        while (elapsed < sinkDuration)
        {
            elapsed += Time.deltaTime;

            float progress =
                Mathf.Clamp01(elapsed / sinkDuration);

            body.position = Vector3.Lerp(start, end, progress);

            yield return null;
        }

        body.position = end;
        Debug.Log("Ball in cup!");
    }

    // Restore the ball's physics before resetting its position.
    public void RestoreBall()
    {
        StopAllCoroutines();
        inCup = false;

        if (ballCollider != null)
            ballCollider.enabled = true;

        body.isKinematic = false;
    }
}