using UnityEngine;

/// <summary>
/// Lightning outside the watchtower window, timed to the thunder baked into the
/// rain loop. Each strike is a short double pulse, so it never strobes.
/// </summary>
public class StormLightning : MonoBehaviour
{
    private static readonly int FlashId = Shader.PropertyToID("_Flash");

    [SerializeField] private AudioSource rainSource;
    [SerializeField] private Renderer pane;
    [Tooltip("Directional light that throws the flash into the room.")]
    [SerializeField] private Light flashLight;
    [SerializeField] private float lightPeak = 0.9f;

    [Tooltip("x = seconds into the loop where the thunder cracks, y = strength. Matches THUNDER in Tools/generate_audio.py.")]
    [SerializeField] private Vector2[] strikes = { new(4f, 1f), new(15f, 0.6f), new(24.5f, 0.85f) };

    [Tooltip("How long light arrives before the sound.")]
    [SerializeField] private float lead = 0.25f;

    /// <summary>Current flash brightness, 0 to 1.</summary>
    public float Flash { get; private set; }

    private Material paneMaterial;

    private void Awake()
    {
        paneMaterial = pane.material;
    }

    private void Update()
    {
        Flash = 0f;

        if (rainSource != null && rainSource.clip != null && rainSource.isPlaying)
        {
            float length = rainSource.clip.length;
            float now = rainSource.time;

            foreach (Vector2 strike in strikes)
            {
                float since = Mathf.Repeat(now - (strike.x - lead), length);
                Flash = Mathf.Max(Flash, Envelope(since) * strike.y);
            }
        }

        paneMaterial.SetFloat(FlashId, Flash);
        flashLight.intensity = Flash * lightPeak;
        flashLight.enabled = Flash > 0.001f;
    }

    // A quick first hit, a dip, then a longer afterglow.
    private static float Envelope(float t)
    {
        if (t < 0.12f)
        {
            return Mathf.Sin(t / 0.12f * Mathf.PI) * 0.7f;
        }

        if (t < 0.18f || t > 0.9f)
        {
            return 0f;
        }

        float u = (t - 0.18f) / 0.72f;
        return Mathf.Min(1f, u * 12f) * (1f - u) * (1f - u);
    }

    private void OnDestroy()
    {
        if (paneMaterial != null)
        {
            Destroy(paneMaterial);
        }
    }
}
