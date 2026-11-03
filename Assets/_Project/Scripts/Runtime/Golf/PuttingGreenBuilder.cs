using UnityEngine;

/// <summary>Builds a compact practice green with three playable cup and flag targets.</summary>
[ExecuteAlways]
public sealed class PuttingGreenBuilder : MonoBehaviour
{
    [SerializeField] private Vector2 greenSize = new Vector2(24f, 18f);
    [SerializeField] private float greenHeight = 0f;
    private const string GeneratedName = "Practice Putting Green (Generated)";

    private void OnEnable()
    {
        if (!Application.isPlaying) Rebuild();
    }

    [ContextMenu("Rebuild Practice Green")]
    public void Rebuild()
    {
        Transform old = transform.Find(GeneratedName);
        if (old != null)
        {
            if (Application.isPlaying) Destroy(old.gameObject);
            else DestroyImmediate(old.gameObject);
        }

        Transform root = new GameObject(GeneratedName).transform;
        root.SetParent(transform, false);
        root.localPosition = Vector3.zero;

        Material grass = MakeMaterial(new Color(0.16f, 0.39f, 0.18f));
        Material fringe = MakeMaterial(new Color(0.25f, 0.43f, 0.20f));
        Material cupMat = MakeMaterial(new Color(0.045f, 0.055f, 0.045f));
        Material[] flagMats = {
            MakeMaterial(new Color(0.92f, 0.19f, 0.13f)),
            MakeMaterial(new Color(0.12f, 0.42f, 0.92f)),
            MakeMaterial(new Color(0.98f, 0.76f, 0.10f))
        };

        // A broad, low fringe gives the putting surface a clear edge in the room.
        MakeCube("Putting Green Fringe", root, new Vector3(0, greenHeight - 0.07f, 0),
            new Vector3(greenSize.x + 1.4f, 0.14f, greenSize.y + 1.4f), fringe);
        MakeCube("Putting Surface", root, new Vector3(0, greenHeight, 0),
            new Vector3(greenSize.x, 0.08f, greenSize.y), grass);

        Vector2[] cups = { new Vector2(-7f, 4.8f), new Vector2(7f, 4.8f), new Vector2(0f, -5.2f) };
        for (int i = 0; i < cups.Length; i++)
        {
            Vector2 p = cups[i];
            Transform pin = new GameObject("Pin " + (i + 1)).transform;
            pin.SetParent(root, false);
            pin.localPosition = new Vector3(p.x, greenHeight + 0.05f, p.y);
            MakeCylinder("Cup " + (i + 1), pin, new Vector3(0, -0.028f, 0), 0.21f, 0.018f, cupMat);
            MakeCylinder("Flagstick " + (i + 1), pin, new Vector3(0, 0.82f, 0), 0.025f, 1.64f, MakeMaterial(Color.white));
            GameObject flag = MakeCube("Flag " + (i + 1), pin, new Vector3(0.22f, 1.43f, 0),
                new Vector3(0.43f, 0.24f, 0.035f), flagMats[i]);
            flag.transform.localRotation = Quaternion.Euler(0, 0, -7f);
            TextMesh label = new GameObject("Pin Number " + (i + 1)).AddComponent<TextMesh>();
            label.transform.SetParent(pin, false);
            label.transform.localPosition = new Vector3(0, 1.42f, -0.025f);
            label.transform.localRotation = Quaternion.Euler(0, 180, 0);
            label.text = (i + 1).ToString();
            label.fontSize = 32;
            label.characterSize = 0.12f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = Color.white;
        }
    }

    private static Material MakeMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader);
        material.color = color;
        return material;
    }

    private static GameObject MakeCube(string name, Transform parent, Vector3 position, Vector3 size, Material material)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = size;
        obj.GetComponent<Renderer>().sharedMaterial = material;
        return obj;
    }

    private static GameObject MakeCylinder(string name, Transform parent, Vector3 position, float diameter, float height, Material material)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = new Vector3(diameter, height * 0.5f, diameter);
        obj.GetComponent<Renderer>().sharedMaterial = material;
        return obj;
    }
}
