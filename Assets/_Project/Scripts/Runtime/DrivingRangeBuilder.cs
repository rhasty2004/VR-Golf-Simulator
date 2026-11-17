using UnityEngine;



// Builds a static, editable prototype of a five-bay VR driving range.

// Attach to a GameObject at position (0,0,0), rotation (0,0,0), scale (1,1,1).

public class DrivingRangeBuilder : MonoBehaviour

{

    private const float YardsToMeters = 0.9144f;

    private const float FieldLength = 220f * YardsToMeters;

    private const float FieldWidth = 110f;

    private Transform root;

    private Shader cachedShader;







    [ContextMenu("Build Driving Range")]

    public void BuildDrivingRange()

    {

        if (Application.isPlaying)

        {

            Debug.LogWarning("Build the driving range in Edit Mode, not Play Mode.");

            return;

        }



        Transform previous = transform.Find("Generated Driving Range");

        if (previous != null)

            DestroyImmediate(previous.gameObject);



        root = new GameObject("Generated Driving Range").transform;

        root.SetParent(transform, false);

        cachedShader = Shader.Find("Universal Render Pipeline/Lit");

        if (cachedShader == null) cachedShader = Shader.Find("Standard");

        if (cachedShader == null) cachedShader = Shader.Find("Sprites/Default");



        Transform field = Group("01 - Field and Fairway");

        Transform bays = Group("02 - Covered Hitting Bays");

        Transform targets = Group("03 - Targets and Flags");

        Transform signs = Group("04 - Yardage Signs");

        Transform trees = Group("05 - Trees and Scenery");
        Transform nets = Group("06 - Safety Netting");



        BuildField(field);

        BuildBays(bays);

        BuildTargets(targets);

        BuildSigns(signs);

        BuildTrees(trees);
        BuildSafetyNetting(nets);



#if UNITY_EDITOR
        // Mark the scene containing this builder as modified, then save it.
        // This ensures generated Edit Mode objects persist when the scene reopens.
        UnityEngine.SceneManagement.Scene scene = gameObject.scene;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        if (!string.IsNullOrEmpty(scene.path))
        {
            bool saved = UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            Debug.Log(saved
                ? "Five-bay driving range generated and scene saved successfully."
                : "Driving range generated, but scene save failed. Save manually with Cmd+S.");
        }
        else
        {
            Debug.LogWarning("Driving range generated in an unsaved scene. Use File > Save As to save the scene.");
        }
#else
        Debug.Log("Five-bay driving range generated.");
#endif

    }



    private Transform Group(string name)

    {

        Transform group = new GameObject(name).transform;

        group.SetParent(root, false);

        return group;

    }



    private void BuildField(Transform parent)

    {

        Color grass = new Color(0.16f, 0.42f, 0.16f);

        Color stripe = new Color(0.21f, 0.49f, 0.19f);

        Box("Main Grass Field", new Vector3(0, -0.16f, FieldLength / 2f),

            new Vector3(FieldWidth, 0.3f, FieldLength + 16f), grass, parent);



        for (int i = 0; i < 9; i++)

        {

            float z = 7f + i * 22f;

            Box("Mowed Fairway Stripe " + (i + 1),

                new Vector3(0, 0.003f, z), new Vector3(94f, 0.012f, 11f), stripe, parent);

        }



        // Darker side strips create a subtle visual boundary.

        Color edge = new Color(0.11f, 0.32f, 0.12f);

        Box("Left Rough", new Vector3(-49, 0.012f, FieldLength / 2f),

            new Vector3(12, 0.02f, FieldLength), edge, parent);

        Box("Right Rough", new Vector3(49, 0.012f, FieldLength / 2f),

            new Vector3(12, 0.02f, FieldLength), edge, parent);

    }



    private void BuildBays(Transform parent)

    {

        Color concrete = new Color(0.52f, 0.54f, 0.52f);

        Color metal = new Color(0.82f, 0.86f, 0.85f);

        Color roofColor = new Color(0.28f, 0.34f, 0.36f);

        Color mat = new Color(0.035f, 0.27f, 0.10f);

        Color trayColor = new Color(0.10f, 0.13f, 0.13f);



        Box("Concrete Hitting Platform", new Vector3(0, 0.08f, -8.5f),

            new Vector3(40f, 0.16f, 15f), concrete, parent);

        Box("Front Platform Edge", new Vector3(0, 0.19f, -1.0f),

            new Vector3(40f, 0.20f, 0.35f), new Color(0.7f, 0.72f, 0.69f), parent);



        for (int i = 0; i < 5; i++)

        {

            float x = (i - 2) * 7f;

            Transform bay = Subgroup("Bay " + (i + 1), parent);

            Box("Green Hitting Mat", new Vector3(x, 0.22f, -3.6f),

                new Vector3(4.3f, 0.10f, 4.2f), mat, bay);

            Box("Mat Border", new Vector3(x, 0.17f, -3.6f),

                new Vector3(4.55f, 0.07f, 4.45f), trayColor, bay);



            // Decorative balls are in the tray only; mats stay empty.

            float trayX = x + 2.65f;

            Box("Ball Tray Base", new Vector3(trayX, 0.29f, -5.1f),

                new Vector3(1.15f, 0.13f, 1.9f), trayColor, bay);

            Box("Tray Left Rim", new Vector3(trayX - 0.56f, 0.40f, -5.1f),

                new Vector3(0.09f, 0.22f, 1.9f), trayColor, bay);

            Box("Tray Right Rim", new Vector3(trayX + 0.56f, 0.40f, -5.1f),

                new Vector3(0.09f, 0.22f, 1.9f), trayColor, bay);

            Box("Tray Front Rim", new Vector3(trayX, 0.40f, -4.15f),

                new Vector3(1.15f, 0.22f, 0.09f), trayColor, bay);

            Box("Tray Back Rim", new Vector3(trayX, 0.40f, -6.05f),

                new Vector3(1.15f, 0.22f, 0.09f), trayColor, bay);



            for (int row = 0; row < 4; row++)

            for (int col = 0; col < 2; col++)

            {

                GameObject ball = Sphere("Decorative Tray Ball", new Vector3(

                    trayX - 0.23f + col * 0.46f, 0.49f, -5.75f + row * 0.43f),

                    0.30f, Color.white, bay);

                RemoveCollider(ball);

            }



            // Decorative monitor behind the mat, angled toward the player.

            float monitorX = x + 2.45f;

            Box("Monitor Stand", new Vector3(monitorX, 1.25f, -9.1f),

                new Vector3(0.12f, 2.35f, 0.12f), metal, bay);

            Box("Monitor Housing", new Vector3(monitorX, 2.25f, -8.98f),

                new Vector3(1.45f, 0.95f, 0.16f), trayColor, bay);

            Box("Monitor Display", new Vector3(monitorX, 2.25f, -8.88f),

                new Vector3(1.25f, 0.73f, 0.025f),

                new Color(0.06f, 0.26f, 0.31f), bay);

        }



        // Low dividers separate stations without enclosing the hitting position.

        for (int i = 0; i < 4; i++)

        {

            float x = -10.5f + i * 7f;

            Box("Bay Divider " + (i + 1), new Vector3(x, 0.88f, -4.8f),

                new Vector3(0.12f, 1.4f, 5.1f),

                new Color(0.20f, 0.28f, 0.26f), parent);

        }



        for (int i = 0; i < 6; i++)

        {

            float x = -17.5f + i * 7f;

            Box("Front Support " + i, new Vector3(x, 2.43f, -1.25f),

                new Vector3(0.22f, 4.85f, 0.22f), metal, parent);

            Box("Rear Support " + i, new Vector3(x, 2.05f, -15.1f),

                new Vector3(0.22f, 4.1f, 0.22f), metal, parent);

        }



        // Roof slopes upward toward the front of the driving range.

        GameObject roof = Box("Slanted Roof", new Vector3(0, 4.62f, -8.15f),

            new Vector3(40f, 0.24f, 15.1f), roofColor, parent);

        roof.transform.localRotation = Quaternion.Euler(-2.9f, 0, 0);

        Box("Front Roof Fascia", new Vector3(0, 4.82f, -1.25f),

            new Vector3(40f, 0.42f, 0.30f), metal, parent);

        Box("Rear Roof Beam", new Vector3(0, 4.12f, -15.1f),

            new Vector3(40f, 0.26f, 0.26f), metal, parent);

    }



    private void BuildTargets(Transform parent)

    {

        int[] distances = { 50, 100, 150, 200 };

        float[] xPositions = { 0f, 13f, -12f, 0f };

        Color[] colors = {

            new Color(0.98f, 0.78f, 0.10f),

            new Color(0.88f, 0.14f, 0.12f),

            new Color(0.06f, 0.72f, 0.92f),

            new Color(0.18f, 0.36f, 0.95f)

        };



        for (int i = 0; i < distances.Length; i++)

        {

            int yards = distances[i];

            float x = xPositions[i];

            float z = yards * YardsToMeters;

            Transform target = Subgroup(yards + " Yard Bullseye", parent);



            // A gentle 12-degree slope faces the hitting bays (negative Z).

            // Raise the discs so their lower edge stays above the grass.

            const float tilt = -12f;

            float targetHeight = 0.78f;

            GameObject outer = Cylinder("Outer White Ring",

                new Vector3(x, targetHeight, z), 6.5f, 0.08f, Color.white, target);

            outer.transform.localRotation = Quaternion.Euler(tilt, 0, 0);

            GameObject ring = Cylinder("Colored Ring",

                new Vector3(x, targetHeight + 0.015f, z), 5f, 0.09f, colors[i], target);

            ring.transform.localRotation = Quaternion.Euler(tilt, 0, 0);

            GameObject inner = Cylinder("Inner White Ring",

                new Vector3(x, targetHeight + 0.030f, z), 3.2f, 0.10f, Color.white, target);

            inner.transform.localRotation = Quaternion.Euler(tilt, 0, 0);

            GameObject bullseye = Cylinder("Bullseye",

                new Vector3(x, targetHeight + 0.045f, z), 1.75f, 0.11f, colors[i], target);

            bullseye.transform.localRotation = Quaternion.Euler(tilt, 0, 0);



            // Flagpole is centered on the bullseye, with no floating yardage number.

            float poleBase = targetHeight + 0.12f;

            float poleHeight = 5.2f;

            Box("Center Flag Pole",

                new Vector3(x, poleBase + poleHeight / 2f, z),

                new Vector3(0.11f, poleHeight, 0.11f), Color.white, target);

            Box("Center Flag",

                new Vector3(x + 0.85f, poleBase + poleHeight - 0.65f, z),

                new Vector3(1.7f, 1.05f, 0.07f), colors[i], target);

        }

    }



    private void BuildSigns(Transform parent)

    {

        int[] distances = { 50, 100, 150, 200 };

        foreach (int yards in distances)

        {

            float z = yards * YardsToMeters;

            Transform sign = Subgroup(yards + " Yard Sign", parent);

            Box("Sign Pole", new Vector3(-38, 1.6f, z),

                new Vector3(0.15f, 3.2f, 0.15f),

                new Color(0.74f, 0.77f, 0.76f), sign);

            Box("Dark Sign Border", new Vector3(-38, 3.65f, z),

                new Vector3(5.3f, 2.7f, 0.24f),

                new Color(0.07f, 0.16f, 0.13f), sign);

            Box("White Sign Face", new Vector3(-38, 3.65f, z - 0.15f),

                new Vector3(5.0f, 2.4f, 0.06f), Color.white, sign);

            // Fit text to the actual board dimensions, regardless of font metrics.

            FittedText("Yardage Number", yards.ToString(),

                new Vector3(-38, 3.98f, z - 0.205f),

                4.65f, 1.65f, new Color(0.06f, 0.19f, 0.10f), sign);

            FittedText("YDS Label", "YARDS",

                new Vector3(-38, 3.00f, z - 0.205f),

                4.55f, 0.68f, new Color(0.06f, 0.19f, 0.10f), sign);

        }

    }



    private void BuildTrees(Transform parent)

    {

        // Deterministic variation: same layout each time the builder runs.

        for (int i = 0; i < 15; i++)

        {

            float z = i * 14f;

            float variationA = 0.82f + (i % 4) * 0.12f;

            float variationB = 0.88f + ((i + 2) % 5) * 0.09f;

            Tree("Left Tree " + (i + 1), -58f - (i % 3) * 2.4f,

                z + (i % 2) * 3f, variationA, parent);

            Tree("Right Tree " + (i + 1), 58f + (i % 3) * 2.4f,

                z + ((i + 1) % 2) * 4f, variationB, parent);

        }

    }



    // Builds visual perimeter netting without changing the existing range objects.
    private void BuildSafetyNetting(Transform parent)
    {
        const float height = 22f;
        const float halfWidth = 56f;
        const float poleSpacing = 20f;
        const float strandSpacing = 4f;
        const float rowSpacing = 2f;
        float back = FieldLength + 5f;
        Color poleColor = new Color(0.09f, 0.10f, 0.11f);
        Color netColor = new Color(0.36f, 0.39f, 0.40f);

        for (float z = 0f; z < back; z += poleSpacing)
        {
            Box("Left Safety Pole", new Vector3(-halfWidth, height / 2f, z),
                new Vector3(0.3f, height, 0.3f), poleColor, parent);
            Box("Right Safety Pole", new Vector3(halfWidth, height / 2f, z),
                new Vector3(0.3f, height, 0.3f), poleColor, parent);
        }
        Box("Rear Left Pole", new Vector3(-halfWidth, height / 2f, back),
            new Vector3(0.3f, height, 0.3f), poleColor, parent);
        Box("Rear Right Pole", new Vector3(halfWidth, height / 2f, back),
            new Vector3(0.3f, height, 0.3f), poleColor, parent);

        var vertices = new System.Collections.Generic.List<Vector3>();
        var indices = new System.Collections.Generic.List<int>();
        System.Action<Vector3, Vector3> line = (a, b) =>
        {
            int i = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            indices.Add(i);
            indices.Add(i + 1);
        };

        foreach (float x in new float[] { -halfWidth, halfWidth })
        {
            for (float z = 0f; z < back; z += strandSpacing)
                line(new Vector3(x, 0f, z), new Vector3(x, height, z));
            line(new Vector3(x, 0f, back), new Vector3(x, height, back));
            for (float y = 0f; y <= height; y += rowSpacing)
                line(new Vector3(x, y, 0f), new Vector3(x, y, back));
        }
        for (float x = -halfWidth; x < halfWidth; x += strandSpacing)
            line(new Vector3(x, 0f, back), new Vector3(x, height, back));
        for (float y = 0f; y <= height; y += rowSpacing)
            line(new Vector3(-halfWidth, y, back), new Vector3(halfWidth, y, back));

        GameObject net = new GameObject("Safety Net Mesh");
        net.transform.SetParent(parent, false);
        Mesh mesh = new Mesh();
        mesh.name = "Driving Range Safety Net";
        mesh.SetVertices(vertices);
        mesh.SetIndices(indices.ToArray(), MeshTopology.Lines, 0);
        mesh.RecalculateBounds();
        net.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = net.AddComponent<MeshRenderer>();
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = cachedShader;
        if (shader != null)
        {
            Material material = new Material(shader);
            material.color = netColor;
            renderer.sharedMaterial = material;
        }
    }

    private void Tree(string name, float x, float z, float size, Transform parent)

    {

        Transform tree = Subgroup(name, parent);

        Color bark = new Color(0.31f, 0.18f, 0.09f);

        Color leavesA = new Color(0.10f, 0.34f, 0.13f);

        Color leavesB = new Color(0.14f, 0.43f, 0.16f);

        Color leavesC = new Color(0.08f, 0.29f, 0.12f);



        // Tapered trunk and angled branches, all static decoration.

        Cylinder("Tree Trunk", new Vector3(x, 2.35f * size, z),

            0.85f * size, 4.7f * size, bark, tree);

        Branch("Left Branch", new Vector3(x, 3.8f * size, z),

            new Vector3(x - 2.0f * size, 5.2f * size, z), 0.35f * size, bark, tree);

        Branch("Right Branch", new Vector3(x, 3.6f * size, z),

            new Vector3(x + 1.9f * size, 5.0f * size, z + 0.5f * size),

            0.32f * size, bark, tree);



        // Multiple overlapping canopy clusters create a fuller silhouette.

        Leaf("Lower Left Foliage", x - 1.8f * size, 5.5f * size, z,

            3.9f * size, leavesA, tree);

        Leaf("Lower Right Foliage", x + 1.7f * size, 5.7f * size, z + 0.3f * size,

            4.1f * size, leavesB, tree);

        Leaf("Rear Foliage", x, 5.8f * size, z + 1.6f * size,

            4.0f * size, leavesC, tree);

        Leaf("Top Foliage", x, 7.0f * size, z,

            4.5f * size, leavesA, tree);

    }



    private void Branch(string name, Vector3 start, Vector3 end,

        float diameter, Color color, Transform parent)

    {

        Vector3 direction = end - start;

        GameObject branch = Cylinder(name, (start + end) / 2f,

            diameter, direction.magnitude, color, parent);

        branch.transform.localRotation = Quaternion.FromToRotation(Vector3.up, direction);

    }



    private void Leaf(string name, float x, float y, float z,

        float size, Color color, Transform parent)

    {

        GameObject obj = Sphere(name, new Vector3(x, y, z), size, color, parent);

        obj.transform.localScale = new Vector3(size, size * 0.8f, size);

        RemoveCollider(obj);

    }



    private Transform Subgroup(string name, Transform parent)

    {

        Transform group = new GameObject(name).transform;

        group.SetParent(parent, false);

        return group;

    }



    private GameObject Box(string name, Vector3 position, Vector3 scale,

        Color color, Transform parent)

    {

        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);

        obj.name = name;

        obj.transform.SetParent(parent, false);

        obj.transform.localPosition = position;

        obj.transform.localScale = scale;

        Colorize(obj, color);

        return obj;

    }



    private GameObject Sphere(string name, Vector3 position, float diameter,

        Color color, Transform parent)

    {

        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);

        obj.name = name;

        obj.transform.SetParent(parent, false);

        obj.transform.localPosition = position;

        obj.transform.localScale = Vector3.one * diameter;

        Colorize(obj, color);

        return obj;

    }



    private GameObject Cylinder(string name, Vector3 position,

        float diameter, float height, Color color, Transform parent)

    {

        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);

        obj.name = name;

        obj.transform.SetParent(parent, false);

        obj.transform.localPosition = position;

        obj.transform.localScale = new Vector3(diameter, height / 2f, diameter);

        Colorize(obj, color);

        return obj;

    }



    private void FittedText(string name, string value, Vector3 position,

        float maxWidth, float maxHeight, Color color, Transform parent)

    {

        GameObject obj = new GameObject(name);

        obj.transform.SetParent(parent, false);

        obj.transform.localPosition = position;

        TextMesh mesh = obj.AddComponent<TextMesh>();

        mesh.text = value;

        mesh.anchor = TextAnchor.MiddleCenter;

        mesh.alignment = TextAlignment.Center;

        mesh.fontSize = 64;

        mesh.characterSize = 0.1f;

        mesh.color = color;

        mesh.fontStyle = FontStyle.Bold;



        // Fit based on rendered bounds, rather than guessing characterSize.

        Renderer textRenderer = obj.GetComponent<Renderer>();

        Bounds bounds = textRenderer.bounds;

        if (bounds.size.x > 0.001f && bounds.size.y > 0.001f)

        {

            float factor = 0.94f * Mathf.Min(maxWidth / bounds.size.x,

                maxHeight / bounds.size.y);

            obj.transform.localScale = Vector3.one * factor;

        }

    }



    private void RemoveCollider(GameObject obj)

    {

        Collider collider = obj.GetComponent<Collider>();

        if (collider != null) DestroyImmediate(collider);

    }



    private void Colorize(GameObject obj, Color color)

    {

        Renderer renderer = obj.GetComponent<Renderer>();

        if (renderer == null || cachedShader == null) return;

        Material material = new Material(cachedShader);

        material.color = color;

        renderer.sharedMaterial = material;

    }

}
