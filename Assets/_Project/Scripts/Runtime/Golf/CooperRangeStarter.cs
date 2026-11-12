using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.InputSystem;

// Adds a simple range prototype at runtime. Keep the team's GolfBallPhysics script.
public class CooperRangeStarter : MonoBehaviour
{
    public GolfBallPhysics ball;
    [Tooltip("Rotate this object's Y axis to choose the direction down the range.")]
    public bool createTargetsAndGround = true;
    [Range(1f, 3f)] public float powerMultiplier = 1.6f;
    [Range(5f, 40f)] public float launchAngle = 18f;
    public float maximumBallSpeed = 65f;
    public float minimumSwingSpeed = 0.6f;

    private XRGrabInteractable grab;
    private Transform head;
    private Rigidbody clubBody;
    private GameObject generated;
    private Vector3 tee, previousHead, clubHome;
    private Quaternion clubRotation;
    private float armedAt, nextHit;
    private bool wasHeld, resetHeld;
    private readonly List<Material> materials = new List<Material>();

    void Start()
    {
        if (ball == null)
        {
            Debug.LogError("CooperRangeStarter: drag your GolfBall from the Hierarchy into Ball.", this);
            enabled = false;
            return;
        }
        tee = ball.transform.position;
        generated = new GameObject("Cooper Generated Range (Play Mode)");
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.1f) forward = Vector3.forward;
        generated.transform.SetPositionAndRotation(tee, Quaternion.LookRotation(forward));
        Material grass = MakeMaterial(new Color(0.16f, 0.36f, 0.12f));
        Material green = MakeMaterial(new Color(0.3f, 0.65f, 0.22f));
        Material steel = MakeMaterial(new Color(0.65f, 0.68f, 0.72f));
        Material black = MakeMaterial(new Color(0.07f, 0.07f, 0.08f));
        Material flag = MakeMaterial(new Color(1f, 0.65f, 0.05f));
        float surfaceY = -ball.Radius;

        if (createTargetsAndGround)
        {
            // Extension begins four metres downrange to reduce overlap at the existing tee.
            Part("Range extension", PrimitiveType.Cube, generated.transform,
                new Vector3(0, surfaceY - 0.105f, 124), new Vector3(70, 0.2f, 240), grass, true);
            for (int i = 0; i < 3; i++)
            {
                float distance = 50 + i * 50;
                float x = i == 1 ? -10 : (i == 2 ? 10 : 0);
                Part("Target green " + distance + "m", PrimitiveType.Cylinder, generated.transform,
                    new Vector3(x, surfaceY + 0.005f, distance), new Vector3(14, 0.01f, 14), green, true);
                Part("Flag pole", PrimitiveType.Cylinder, generated.transform,
                    new Vector3(x, surfaceY + 1.2f, distance), new Vector3(0.04f, 1.2f, 0.04f), steel, false);
                Part("Flag", PrimitiveType.Cube, generated.transform,
                    new Vector3(x + 0.3f, surfaceY + 2.15f, distance), new Vector3(0.6f, 0.35f, 0.02f), flag, false);
            }
        }

        var club = new GameObject("Cooper Club");
        club.transform.SetParent(generated.transform);
        club.transform.localPosition = new Vector3(-0.45f, 0.95f, 0);
        Part("Shaft", PrimitiveType.Cylinder, club.transform,
            new Vector3(0, -0.45f, 0), new Vector3(0.014f, 0.45f, 0.014f), steel, false);
        var grip = Part("Grip", PrimitiveType.Cylinder, club.transform,
            new Vector3(0, -0.08f, 0), new Vector3(0.035f, 0.12f, 0.035f), black, true);
        head = Part("Club head", PrimitiveType.Cube, club.transform,
            new Vector3(0.045f, -0.9f, 0), new Vector3(0.11f, 0.05f, 0.065f), steel, false).transform;
        // Only the grip has a collider. The sweep below handles ball contact without double impulses.
        grip.GetComponent<Collider>().isTrigger = true;
        clubBody = club.AddComponent<Rigidbody>();
        clubBody.useGravity = false;
        clubBody.isKinematic = true;
        grab = club.AddComponent<XRGrabInteractable>();
        grab.colliders.Clear();
        grab.colliders.Add(grip.GetComponent<Collider>());
        grab.movementType = XRBaseInteractable.MovementType.Kinematic;
        grab.throwOnDetach = false;
        grab.useDynamicAttach = false;
        var attach = new GameObject("Grip Attach");
        attach.transform.SetParent(club.transform, false);
        grab.attachTransform = attach.transform;
        clubHome = club.transform.position;
        clubRotation = club.transform.rotation;
        previousHead = head.position;
        Debug.Log("Cooper range ready. Grab the grip and swing. Right A or keyboard R resets the ball.", this);
    }

    void Update()
    {
        var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        bool pressed = right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool down) && down;
        bool keyboardReset = Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
        if ((pressed && !resetHeld) || keyboardReset || ball.transform.position.y < tee.y - 10f)
            ResetBall();
        resetHeld = pressed;
    }

    void LateUpdate()
    {
        Vector3 current = head.position;
        bool held = grab.isSelected;
        if (held && !wasHeld) armedAt = Time.time + 0.35f;
        Vector3 movement = current - previousHead;
        float length = movement.magnitude;
        float speed = length / Mathf.Max(Time.deltaTime, 0.0001f);
        // Ignore grab snaps, teleports, and large discontinuities in tracking.
        if (held && wasHeld && Time.time >= armedAt && Time.time >= nextHit &&
            length > 0.0001f && length < 0.75f && speed >= minimumSwingSpeed && speed < 40f)
        {
            Vector3 ballPosition = ball.transform.position;
            float t = Mathf.Clamp01(Vector3.Dot(ballPosition - previousHead, movement) / movement.sqrMagnitude);
            Vector3 nearest = previousHead + movement * t;
            // Forgiving head-centre sweep for a first playable prototype.
            if (Vector3.Distance(nearest, ballPosition) <= ball.Radius + 0.045f &&
                ball.Body.linearVelocity.magnitude < 0.5f)
            {
                Vector3 direction = Vector3.ProjectOnPlane(movement, Vector3.up).normalized;
                if (direction.sqrMagnitude > 0.5f)
                {
                    float angle = launchAngle * Mathf.Deg2Rad;
                    float launchSpeed = Mathf.Min(speed * powerMultiplier, maximumBallSpeed);
                    Vector3 velocity = (direction * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle)) * launchSpeed;
                    Vector3 backspin = Vector3.Cross(direction, Vector3.up) * Mathf.Min(launchSpeed * 7, 450);
                    ball.Launch(velocity, backspin);
                    nextHit = Time.time + 1f;
                }
            }
        }
        previousHead = current;
        wasHeld = held;
    }

    public void ResetBall()
    {
        if (ball == null || ball.Body == null) return;
        ball.Body.linearVelocity = Vector3.zero;
        ball.Body.angularVelocity = Vector3.zero;
        ball.Body.position = tee;
        ball.Body.rotation = Quaternion.identity;
        ball.Body.WakeUp();
        nextHit = Time.time + 0.5f;
        if (grab != null && !grab.isSelected)
        {
            clubBody.position = clubHome;
            clubBody.rotation = clubRotation;
        }
        if (head != null) previousHead = head.position;
    }

    Material MakeMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        material.color = color;
        materials.Add(material);
        return material;
    }

    GameObject Part(string label, PrimitiveType type, Transform parent,
        Vector3 position, Vector3 scale, Material material, bool collider)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = label;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider)
        {
            part.GetComponent<Collider>().enabled = false;
            Destroy(part.GetComponent<Collider>());
        }
        return part;
    }

    void OnDestroy()
    {
        if (generated != null) Destroy(generated);
        foreach (var material in materials) if (material != null) Destroy(material);
    }
}
