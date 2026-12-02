using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Makes the decorative balls below this object grabbable in XR.
/// Attach this to a range bay; balls retain normal Rigidbody collisions after release.
/// </summary>
public sealed class TrayBallGrabber : MonoBehaviour
{
    [SerializeField] private bool throwOnRelease;

    private void Start()
    {
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (!child.name.StartsWith("Decorative Tray Ball"))
                continue;

            ConfigureBall(child.gameObject);
        }
    }

    private void ConfigureBall(GameObject ball)
    {
        SphereCollider collider = ball.GetComponent<SphereCollider>();
        if (collider == null)
            collider = ball.AddComponent<SphereCollider>();

        collider.isTrigger = false;

        Rigidbody body = ball.GetComponent<Rigidbody>();
        if (body == null)
            body = ball.AddComponent<Rigidbody>();

        body.mass = 0.04593f;
        body.useGravity = true;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.interpolation = RigidbodyInterpolation.Interpolate;

        XRGrabInteractable grab = ball.GetComponent<XRGrabInteractable>();
        if (grab == null)
            grab = ball.AddComponent<XRGrabInteractable>();

        grab.colliders.Clear();
        grab.colliders.Add(collider);
        grab.movementType = XRBaseInteractable.MovementType.Kinematic;
        grab.throwOnDetach = throwOnRelease;
    }
}
