using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the radio room dressing (panelling, window trim, status board, shelf,
/// cables, lamp prop) under a "RoomDressing" root. Safe to run again: it replaces
/// what it built before. Nothing gets a collider, so clicks are never blocked.
/// </summary>
public static class RoomDressingBuilder
{
    private const string MaterialFolder = "Assets/Materials/";
    private const string ModelFolder = "Assets/Models";

    [MenuItem("Tools/Last Shift/Rebuild Room Dressing")]
    public static void Build()
    {
        var old = GameObject.Find("RoomDressing");
        if (old) Object.DestroyImmediate(old);
        Transform root = new GameObject("RoomDressing").transform;

        var panel = Lit("Mat_Panel", new Color(0.36f, 0.20f, 0.10f), 0.25f, new Color(0.020f, 0.009f, 0.003f));
        var trim = Lit("Mat_TrimWarm", new Color(0.55f, 0.32f, 0.15f), 0.4f, new Color(0.038f, 0.017f, 0.006f));
        var cable = Lit("Mat_Cable", new Color(0.20f, 0.13f, 0.08f), 0.65f, new Color(0.022f, 0.012f, 0.005f));
        var board = Lit("Mat_Board", new Color(0.09f, 0.11f, 0.10f), 0.3f, new Color(0.012f, 0.016f, 0.014f));
        var shade = Lit("Mat_LampShade", new Color(0.10f, 0.28f, 0.18f), 0.7f, new Color(0.012f, 0.040f, 0.022f));
        var brass = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "Mat_Brass.mat");
        var amber = Unlit("Mat_LedAmber", new Color(1f, 0.62f, 0.12f));
        var green = Unlit("Mat_LedGreen", new Color(0.25f, 0.95f, 0.4f));
        var bulb = Unlit("Mat_LampGlow", new Color(1f, 0.82f, 0.52f));

        // Wainscot under the window, with a chair rail.
        var wain = Group(root, "Wainscot");
        for (int i = -10; i <= 10; i++)
            Box(wain, "Board", new Vector3(i * 0.37f, 0.32f, 2.435f), new Vector3(0.33f, 0.62f, 0.025f), panel);
        Box(wain, "ChairRail", new Vector3(0f, 0.655f, 2.41f), new Vector3(7.8f, 0.05f, 0.06f), trim);

        // Moulding around the window, outside the existing frame.
        var frame = Group(root, "WindowTrim");
        Box(frame, "Header", new Vector3(0.2f, 2.01f, 2.39f), new Vector3(3.22f, 0.09f, 0.10f), trim);
        Box(frame, "HeaderCap", new Vector3(0.2f, 2.07f, 2.37f), new Vector3(3.34f, 0.035f, 0.14f), trim);
        Box(frame, "CasingL", new Vector3(-1.31f, 1.34f, 2.39f), new Vector3(0.10f, 1.25f, 0.08f), trim);
        Box(frame, "CasingR", new Vector3(1.71f, 1.34f, 2.39f), new Vector3(0.10f, 1.25f, 0.08f), trim);
        Box(frame, "SillLip", new Vector3(0.2f, 0.77f, 2.285f), new Vector3(3.08f, 0.022f, 0.02f), trim);
        Box(frame, "CeilingBeam", new Vector3(0f, 2.27f, 2.30f), new Vector3(7.8f, 0.14f, 0.20f), panel);

        // Raised panel frames on the upper wall.
        var panels = Group(root, "WallPanels");
        foreach (float x in new[] { -3.25f, -2.62f, 2.85f, 3.48f })
        {
            Box(panels, "RailTop", new Vector3(x, 1.88f, 2.432f), new Vector3(0.52f, 0.035f, 0.03f), panel);
            Box(panels, "RailBottom", new Vector3(x, 0.82f, 2.432f), new Vector3(0.52f, 0.035f, 0.03f), panel);
            Box(panels, "StileL", new Vector3(x - 0.243f, 1.35f, 2.432f), new Vector3(0.035f, 1.07f, 0.03f), panel);
            Box(panels, "StileR", new Vector3(x + 0.243f, 1.35f, 2.432f), new Vector3(0.035f, 1.07f, 0.03f), panel);
        }

        // Sector status board, right of the window.
        var status = Group(root, "StatusBoard");
        Box(status, "Back", new Vector3(2.06f, 1.38f, 2.40f), new Vector3(0.52f, 0.66f, 0.05f), board);
        Box(status, "EdgeTop", new Vector3(2.06f, 1.72f, 2.38f), new Vector3(0.57f, 0.03f, 0.08f), trim);
        Box(status, "EdgeBottom", new Vector3(2.06f, 1.04f, 2.38f), new Vector3(0.57f, 0.03f, 0.08f), trim);
        Box(status, "EdgeL", new Vector3(1.79f, 1.38f, 2.38f), new Vector3(0.03f, 0.66f, 0.08f), trim);
        Box(status, "EdgeR", new Vector3(2.33f, 1.38f, 2.38f), new Vector3(0.03f, 0.66f, 0.08f), trim);
        Label(status, "SECTOR 9 STATUS", new Vector3(2.06f, 1.64f, 2.372f), 0.48f, 0.40f);
        for (int i = 0; i < 4; i++)
        {
            float y = 1.52f - i * 0.11f;
            Label(status, "RELAY " + (i + 1), new Vector3(1.99f, y, 2.372f), 0.28f, 0.36f);
            Ball(status, "Led", new Vector3(2.22f, y, 2.368f), 0.032f, i % 2 == 0 ? green : amber);
        }

        // Shelf with two receivers, left of the window.
        var shelf = Group(root, "Shelf");
        Box(shelf, "Plank", new Vector3(-1.72f, 1.10f, 2.34f), new Vector3(0.62f, 0.04f, 0.22f), trim);
        Box(shelf, "BracketL", new Vector3(-1.96f, 1.02f, 2.39f), new Vector3(0.03f, 0.13f, 0.10f), panel);
        Box(shelf, "BracketR", new Vector3(-1.48f, 1.02f, 2.39f), new Vector3(0.03f, 0.13f, 0.10f), panel);
        Box(shelf, "ReceiverA", new Vector3(-1.84f, 1.21f, 2.35f), new Vector3(0.28f, 0.18f, 0.15f), board);
        Box(shelf, "ReceiverB", new Vector3(-1.56f, 1.18f, 2.35f), new Vector3(0.20f, 0.12f, 0.15f), board);
        Box(shelf, "Dial", new Vector3(-1.86f, 1.24f, 2.272f), new Vector3(0.17f, 0.035f, 0.004f), amber);
        Ball(shelf, "Led", new Vector3(-1.93f, 1.16f, 2.272f), 0.022f, green);
        Ball(shelf, "Led", new Vector3(-1.56f, 1.18f, 2.272f), 0.022f, amber);

        // Coiled cables on pegs.
        var cables = Group(root, "WallCables");
        Mesh coil = CoilMesh();
        Coil(cables, coil, new Vector3(-2.55f, 1.45f, 2.38f), 1f, cable, brass);
        Coil(cables, coil, new Vector3(2.82f, 1.50f, 2.38f), 0.85f, cable, brass);
        Box(cables, "Run", new Vector3(-1.45f, 0.72f, 2.39f), new Vector3(2.2f, 0.014f, 0.014f), cable);
        Box(cables, "Drop", new Vector3(-2.55f, 0.92f, 2.39f), new Vector3(0.014f, 0.42f, 0.014f), cable);

        // Desk lamp at the back right corner, clear of the map.
        var lamp = Group(root, "DeskLampProp");
        Primitive(lamp, PrimitiveType.Cylinder, "Base", new Vector3(1.36f, 0.765f, 0.62f), new Vector3(0.18f, 0.015f, 0.18f), brass);
        Rod(lamp, "Stem", new Vector3(1.36f, 0.77f, 0.62f), new Vector3(1.36f, 1.16f, 0.62f), 0.022f, brass);
        Rod(lamp, "Arm", new Vector3(1.36f, 1.16f, 0.62f), new Vector3(1.18f, 1.22f, 0.54f), 0.018f, brass);
        var head = new Vector3(1.13f, 1.19f, 0.52f);
        var cone = new GameObject("Shade", typeof(MeshFilter), typeof(MeshRenderer));
        cone.transform.SetParent(lamp, false);
        cone.transform.SetPositionAndRotation(head, Quaternion.Euler(0f, 0f, -18f));
        cone.transform.localScale = new Vector3(0.22f, 0.12f, 0.22f);
        cone.GetComponent<MeshFilter>().sharedMesh = ShadeMesh();
        cone.GetComponent<MeshRenderer>().sharedMaterial = shade;
        Ball(lamp, "Bulb", head + new Vector3(-0.012f, -0.055f, 0f), 0.075f, bulb);

        // One warm bounce off the lamp onto the wall and trim.
        var desk = GameObject.Find("DeskLamp").transform;
        var oldBounce = desk.Find("LampBounce");
        if (oldBounce) Object.DestroyImmediate(oldBounce.gameObject);
        var bounce = new GameObject("LampBounce").AddComponent<Light>();
        bounce.transform.SetParent(desk, false);
        bounce.transform.position = new Vector3(0.6f, 1.55f, 1.45f);
        bounce.type = LightType.Point;
        bounce.color = new Color(1f, 0.62f, 0.3f);
        bounce.intensity = 1.1f;
        bounce.range = 2.8f;
        bounce.shadows = LightShadows.None;

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
    }

    private static Transform Group(Transform root, string name)
    {
        var group = new GameObject(name).transform;
        group.SetParent(root, false);
        return group;
    }

    private static Material Make(string name, string shader)
    {
        string path = MaterialFolder + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(material, path);
        }

        return material;
    }

    private static Material Lit(string name, Color color, float smoothness, Color emission)
    {
        var material = Make(name, "Universal Render Pipeline/Lit");
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", emission);
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material Unlit(string name, Color color)
    {
        var material = Make(name, "Universal Render Pipeline/Unlit");
        material.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static GameObject Primitive(Transform parent, PrimitiveType type, string name,
        Vector3 position, Vector3 scale, Material material)
    {
        var go = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    private static void Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        Primitive(parent, PrimitiveType.Cube, name, position, size, material);
    }

    private static void Ball(Transform parent, string name, Vector3 position, float diameter, Material material)
    {
        Primitive(parent, PrimitiveType.Sphere, name, position, Vector3.one * diameter, material);
    }

    private static void Rod(Transform parent, string name, Vector3 a, Vector3 b, float diameter, Material material)
    {
        var go = Primitive(parent, PrimitiveType.Cylinder, name, (a + b) * 0.5f,
            new Vector3(diameter, (b - a).magnitude * 0.5f, diameter), material);
        go.transform.rotation = Quaternion.FromToRotation(Vector3.up, b - a);
    }

    private static void Label(Transform parent, string text, Vector3 position, float width, float size)
    {
        var label = new GameObject("Label").AddComponent<TextMeshPro>();
        label.transform.SetParent(parent, false);
        label.transform.position = position;
        label.rectTransform.sizeDelta = new Vector2(width, 0.08f);
        label.text = text;
        label.fontSize = size;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(0.95f, 0.78f, 0.5f);
    }

    private static void Coil(Transform parent, Mesh mesh, Vector3 position, float scale, Material cable, Material peg)
    {
        var go = new GameObject("Coil", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = Vector3.one * scale;
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = cable;
        Box(parent, "Peg", position + new Vector3(0f, 0.17f * scale, 0.01f), new Vector3(0.04f, 0.04f, 0.09f), peg);
    }

    private static Mesh Save(Mesh mesh, string name)
    {
        if (!AssetDatabase.IsValidFolder(ModelFolder)) AssetDatabase.CreateFolder("Assets", "Models");
        string path = ModelFolder + "/" + name + ".asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // Several loose turns of cable as one tube.
    private static Mesh CoilMesh()
    {
        const int turns = 5, steps = 40, sides = 6;
        const float tube = 0.011f;
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        int rings = turns * steps + 1;

        for (int i = 0; i < rings; i++)
        {
            float t = i / (float)steps;
            Vector3 centre = CoilPoint(t);
            Vector3 forward = (CoilPoint(t + 0.01f) - centre).normalized;
            Vector3 right = Vector3.Cross(forward, Vector3.forward).normalized;
            Vector3 up = Vector3.Cross(right, forward);
            for (int s = 0; s < sides; s++)
            {
                float a = s * Mathf.PI * 2f / sides;
                vertices.Add(centre + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * tube);
            }
        }

        for (int i = 0; i < rings - 1; i++)
        {
            for (int s = 0; s < sides; s++)
            {
                int a = i * sides + s, b = i * sides + (s + 1) % sides, c = a + sides, d = b + sides;
                triangles.AddRange(new[] { a, b, c, b, d, c });
            }
        }

        var mesh = new Mesh { name = "CoilCable" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        return Save(mesh, "CoilCable");
    }

    private static Vector3 CoilPoint(float t)
    {
        float a = t * Mathf.PI * 2f;
        float radius = 0.165f + 0.014f * Mathf.Sin(t * 2.3f);
        return new Vector3(
            Mathf.Sin(a) * radius * 0.85f + 0.008f * Mathf.Sin(t * 1.7f),
            Mathf.Cos(a) * radius,
            0.016f * Mathf.Sin(t * 4.1f));
    }

    // Open truncated cone with both faces, capped on top.
    private static Mesh ShadeMesh()
    {
        const int sides = 24;
        var vertices = new List<Vector3>();
        var triangles = new List<int>();

        for (int face = 0; face < 2; face++)
        {
            int start = vertices.Count;
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                var direction = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                vertices.Add(direction * 0.22f + Vector3.up * 0.55f);
                vertices.Add(direction * 0.55f - Vector3.up * 0.45f);
            }

            for (int i = 0; i < sides; i++)
            {
                int a = start + i * 2, b = a + 1, c = a + 2, d = a + 3;
                triangles.AddRange(face == 0 ? new[] { a, c, b, c, d, b } : new[] { a, b, c, c, b, d });
            }
        }

        int centre = vertices.Count;
        vertices.Add(Vector3.up * 0.55f);
        for (int i = 0; i < sides; i++) triangles.AddRange(new[] { centre, i * 2 + 2, i * 2 });

        var mesh = new Mesh { name = "LampShade" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        return Save(mesh, "LampShade");
    }
}
