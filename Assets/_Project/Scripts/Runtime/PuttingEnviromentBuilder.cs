using UnityEngine;

[ExecuteAlways]
public class PuttingEnvironmentBuilder : MonoBehaviour
{
    [Header("Ground")]
    public float groundSize = 100f;
    public float groundHeight = -0.1f;
    public float groundThickness = 0.5f;

    [Header("Putting Green Surroundings")]
    public float greenWidth = 24f;
    public float greenLength = 18f;
    public float fringeWidth = 2f;

    [Header("Trees")]
    public int treeCount = 45;
    public float treeDistance = 35f;

    [Header("Landscaping")]
    public bool addHills = true;
    public bool addBunkers = true;

    [ContextMenu("Build Putting Environment")]
    public void BuildEnvironment()
    {
        Transform old = transform.Find("Generated Putting Environment");

        if (old != null)
            DestroyImmediate(old.gameObject);

        GameObject generated =
            new GameObject("Generated Putting Environment");

        generated.transform.SetParent(transform, false);

        CreateGround(generated.transform);
        CreateFringe(generated.transform);
        CreateTrees(generated.transform);

        if (addHills)
            CreateHills(generated.transform);

        if (addBunkers)
            CreateBunkers(generated.transform);
    }

    void CreateGround(Transform parent)
    {
        CreateCube(
            "Surrounding Grass",
            parent,
            new Vector3(0, groundHeight - groundThickness / 2f, 0),
            new Vector3(groundSize, groundThickness, groundSize),
            new Color(0.20f, 0.42f, 0.14f)
        );
    }

    void CreateFringe(Transform parent)
    {
        float outerX = greenWidth / 2f + fringeWidth / 2f;
        float outerZ = greenLength / 2f + fringeWidth / 2f;

        float y = groundHeight + 0.012f;

        Color fringeColor = new Color(0.12f, 0.32f, 0.10f);

        CreateCube("Fringe Left", parent,
            new Vector3(-outerX, y, 0),
            new Vector3(fringeWidth, 0.025f, greenLength + fringeWidth * 2),
            fringeColor);

        CreateCube("Fringe Right", parent,
            new Vector3(outerX, y, 0),
            new Vector3(fringeWidth, 0.025f, greenLength + fringeWidth * 2),
            fringeColor);

        CreateCube("Fringe Front", parent,
            new Vector3(0, y, -outerZ),
            new Vector3(greenWidth, 0.025f, fringeWidth),
            fringeColor);

        CreateCube("Fringe Back", parent,
            new Vector3(0, y, outerZ),
            new Vector3(greenWidth, 0.025f, fringeWidth),
            fringeColor);
    }

    void CreateTrees(Transform parent)
    {
        Random.InitState(42);

        for (int i = 0; i < treeCount; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float distance = treeDistance + Random.Range(-7f, 10f);

            Vector3 position = new Vector3(
                Mathf.Cos(angle) * distance,
                groundHeight,
                Mathf.Sin(angle) * distance
            );

            float size = Random.Range(0.75f, 1.5f);

            CreateTree(parent, position, size);
        }
    }

    void CreateTree(Transform parent, Vector3 position, float size)
    {
        GameObject tree = new GameObject("Decorative Tree");
        tree.transform.SetParent(parent, false);
        tree.transform.localPosition = position;

        CreateCylinder(
            "Trunk",
            tree.transform,
            new Vector3(0, 2f * size, 0),
            new Vector3(0.45f * size, 2f * size, 0.45f * size),
            new Color(0.35f, 0.22f, 0.12f)
        );

        CreateSphere(
            "Tree Canopy",
            tree.transform,
            new Vector3(0, 5f * size, 0),
            new Vector3(4f * size, 3.5f * size, 4f * size),
            new Color(
                Random.Range(0.08f, 0.16f),
                Random.Range(0.28f, 0.42f),
                Random.Range(0.07f, 0.13f)
            )
        );
    }

    void CreateHills(Transform parent)
    {
        Color hillColor = new Color(0.17f, 0.36f, 0.12f);

        CreateSphere("Hill Back Left", parent,
            new Vector3(-28, groundHeight - 4f, 28),
            new Vector3(30, 12, 22), hillColor);

        CreateSphere("Hill Back Right", parent,
            new Vector3(28, groundHeight - 5f, 30),
            new Vector3(35, 14, 25), hillColor);

        CreateSphere("Hill Side", parent,
            new Vector3(36, groundHeight - 4f, 0),
            new Vector3(20, 10, 35), hillColor);
    }

    void CreateBunkers(Transform parent)
    {
        Color sandColor = new Color(0.83f, 0.73f, 0.49f);

        CreateSphere("Sand Bunker Left", parent,
            new Vector3(-21, groundHeight + 0.015f, 5),
            new Vector3(9, 0.08f, 5), sandColor);

        CreateSphere("Sand Bunker Back", parent,
            new Vector3(10, groundHeight + 0.015f, 22),
            new Vector3(11, 0.08f, 6), sandColor);
    }

    GameObject CreateCube(string name, Transform parent,
        Vector3 position, Vector3 scale, Color color)
    {
        return CreatePrimitive(
            PrimitiveType.Cube, name, parent, position, scale, color);
    }

    GameObject CreateSphere(string name, Transform parent,
        Vector3 position, Vector3 scale, Color color)
    {
        return CreatePrimitive(
            PrimitiveType.Sphere, name, parent, position, scale, color);
    }

    GameObject CreateCylinder(string name, Transform parent,
        Vector3 position, Vector3 scale, Color color)
    {
        return CreatePrimitive(
            PrimitiveType.Cylinder, name, parent, position, scale, color);
    }

    GameObject CreatePrimitive(PrimitiveType type, string name,
        Transform parent, Vector3 position, Vector3 scale, Color color)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = scale;

        Collider collider = obj.GetComponent<Collider>();
        if (collider != null)
            DestroyImmediate(collider);

        Renderer renderer = obj.GetComponent<Renderer>();

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        if (renderer != null && shader != null)
        {
            Material material = new Material(shader);
            material.color = color;
            renderer.sharedMaterial = material;
        }

        return obj;
    }
}