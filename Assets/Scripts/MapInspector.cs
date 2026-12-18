using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Click the paper map to lift it in front of the camera; click again to put it back.
/// Also draws the grid and location labels on the sheet at runtime.
///
/// Requirements for clicks: a Collider on this object or a child, a
/// PhysicsRaycaster on the camera and an EventSystem in the scene.
/// </summary>
public class MapInspector : MonoBehaviour, IPointerClickHandler
{
    [Header("Sheet")]
    [Tooltip("The visible paper. Defaults to the first child with a Renderer.")]
    [SerializeField] private Renderer sheet;

    [Header("Inspect Pose (world space, centre of the sheet)")]
    [SerializeField] private Vector3 inspectPosition = new Vector3(0.3f, 1.163f, -0.481f);
    [SerializeField] private Vector3 inspectEuler = new Vector3(-45f, 0f, 0f);
    [SerializeField] private float moveDuration = 0.45f;

    [Header("Readability")]
    [Tooltip("How much the paper glows while lifted, since the desk lamp no longer lights it.")]
    [SerializeField] private float inspectGlow = 0.65f;

    [Header("Ink")]
    [SerializeField] private Color inkColor = new Color(0.13f, 0.1f, 0.07f);

    private Vector3 deskPosition;
    private Quaternion deskRotation;
    private Vector3 targetPosition;
    private Quaternion targetRotation;
    private Material inkMaterial;
    private Material paperMaterial;
    private float blend;
    private bool inspecting;

    private void Awake()
    {
        if (sheet == null)
        {
            sheet = GetComponentInChildren<Renderer>();
        }

        deskPosition = transform.position;
        deskRotation = transform.rotation;

        // This object's pivot is not the centre of the paper, so solve for the
        // pose of this transform that puts the paper's centre on the inspect pose.
        Vector3 centreOffset = Quaternion.Inverse(deskRotation) * (sheet.transform.position - deskPosition);
        Quaternion tilt = Quaternion.Inverse(deskRotation) * sheet.transform.rotation;
        targetRotation = Quaternion.Euler(inspectEuler) * Quaternion.Inverse(tilt);
        targetPosition = inspectPosition - targetRotation * centreOffset;

        DrawMap();

        // Instance after the ink is copied, so only the paper itself glows.
        paperMaterial = sheet.material;
        paperMaterial.EnableKeyword("_EMISSION");
        ApplyBlend();
    }

    /// <summary>True while the map is lifted for study.</summary>
    public bool IsInspecting => inspecting;

    public void OnPointerClick(PointerEventData eventData)
    {
        inspecting = !inspecting;
    }

    /// <summary>Snaps the map straight back onto the desk.</summary>
    public void ResetToDesk()
    {
        inspecting = false;
        blend = 0f;
        ApplyBlend();
    }

    private void Update()
    {
        float goal = inspecting ? 1f : 0f;
        if (Mathf.Approximately(blend, goal))
        {
            return;
        }

        blend = Mathf.MoveTowards(blend, goal, Time.deltaTime / Mathf.Max(0.01f, moveDuration));
        ApplyBlend();
    }

    private void ApplyBlend()
    {
        float eased = Mathf.SmoothStep(0f, 1f, blend);

        transform.SetPositionAndRotation(
            Vector3.Lerp(deskPosition, targetPosition, eased),
            Quaternion.Slerp(deskRotation, targetRotation, eased));

        paperMaterial.SetColor("_EmissionColor", paperMaterial.color * (inspectGlow * eased));
    }

    private void OnDestroy()
    {
        if (inkMaterial != null)
        {
            Destroy(inkMaterial);
        }

        if (paperMaterial != null)
        {
            Destroy(paperMaterial);
        }
    }

    // Columns A-C run left to right, rows 1-3 run top to bottom.
    private void DrawMap()
    {
        Bounds bounds = sheet.bounds;
        float cellWidth = bounds.size.x / 3f;
        float cellDepth = bounds.size.z / 3f;
        float top = bounds.max.y + 0.002f;

        inkMaterial = new Material(sheet.sharedMaterial) { color = inkColor };

        for (int i = 1; i <= 2; i++)
        {
            AddLine(new Vector3(bounds.min.x + cellWidth * i, top, bounds.center.z), new Vector3(0.004f, 0.001f, bounds.size.z));
            AddLine(new Vector3(bounds.center.x, top, bounds.min.z + cellDepth * i), new Vector3(bounds.size.x, 0.001f, 0.004f));
        }

        for (int column = 0; column < 3; column++)
        {
            for (int row = 0; row < 3; row++)
            {
                string cell = "" + (char)('A' + column) + (row + 1);
                Vector3 centre = new Vector3(
                    bounds.min.x + cellWidth * (column + 0.5f),
                    top + 0.001f,
                    bounds.max.z - cellDepth * (row + 0.5f));

                AddLabel(cell, Describe(cell), centre, new Vector2(cellWidth, cellDepth) * 0.9f);
            }
        }
    }

    private static string Describe(string cell)
    {
        switch (cell)
        {
            case "A1": return "North Ridge Pass\n<b><color=#8B0000>BLOCKED</color></b>";
            case "A3": return "Radio Tower\n<b>(YOU)</b>";
            case "B2": return "Pine Valley Junction\n<b><color=#0B5D1E>SAFE</color></b>";
            case "C3": return "Old Timber Bridge\n<b><color=#8B0000>UNSTABLE / FLOODED</color></b>";
            default: return string.Empty;
        }
    }

    private void AddLine(Vector3 position, Vector3 size)
    {
        GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
        line.name = "GridLine";
        line.transform.position = position;
        line.transform.localScale = size;
        line.transform.SetParent(transform, true);
        line.GetComponent<Renderer>().sharedMaterial = inkMaterial;
        Destroy(line.GetComponent<Collider>());
    }

    private void AddLabel(string cell, string description, Vector3 position, Vector2 size)
    {
        var label = new GameObject("Label_" + cell).AddComponent<TextMeshPro>();
        label.rectTransform.sizeDelta = size;
        label.transform.SetPositionAndRotation(position, Quaternion.Euler(90f, 0f, 0f));
        label.transform.SetParent(transform, true);
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.color = inkColor;
        label.enableAutoSizing = true;
        label.fontSizeMin = 0.1f;
        label.fontSizeMax = 0.36f;
        label.text = "<size=140%>" + cell + "</size>\n" + description;
    }
}
