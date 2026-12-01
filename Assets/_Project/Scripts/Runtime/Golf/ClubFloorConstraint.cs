using UnityEngine;

/// <summary>
/// Keeps a controller-driven club head above a floor without attempting to stop the
/// tracked controller itself. Attach to the visual club root and assign its head collider.
/// </summary>
[DefaultExecutionOrder(1000)]
public sealed class ClubFloorConstraint : MonoBehaviour
{
    [SerializeField] private Collider clubHead;
    [SerializeField] private float floorHeight = 0.04f;
    [SerializeField, Min(0f)] private float clearance = 0.004f;

    private Vector3 homeLocalPosition;
    private Quaternion homeLocalRotation;

    private void Awake()
    {
        homeLocalPosition = transform.localPosition;
        homeLocalRotation = transform.localRotation;
    }

    private void LateUpdate()
    {
        if (clubHead == null || transform.parent == null)
            return;

        // Begin at the controller's intended pose, then lift only the rendered club.
        transform.localPosition = homeLocalPosition;
        transform.localRotation = homeLocalRotation;

        float correction = floorHeight + clearance - clubHead.bounds.min.y;
        if (correction > 0f)
            transform.position += Vector3.up * correction;
    }
}
