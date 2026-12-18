using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// A clickable 3D radio button. Raises an event for its channel, plays a click
/// sound, and can blink the emission of an associated indicator light.
///
/// Requirements for clicks: a Collider on this object (or a child), a
/// PhysicsRaycaster on the camera and an EventSystem in the scene.
/// </summary>
public class DeskButton : MonoBehaviour, IPointerClickHandler
{
    private const string EmissionKeyword = "_EMISSION";
    private const float PulsesPerSecond = 1.5f;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [Header("Radio")]
    [SerializeField] private RadioCallData.RadioChannel channel;

    [Header("Indicator Light")]
    [SerializeField] private Renderer targetLightRenderer;
    [SerializeField] private Color blinkColor = Color.green;
    [SerializeField] private float emissionIntensity = 2.5f;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip clickClip;

    /// <summary>Raised when the player clicks this button.</summary>
    public event Action<RadioCallData.RadioChannel> OnButtonClicked;

    // Per-renderer material instance, so the shared material asset is never modified.
    private Material lightMaterial;
    private bool isBlinking;
    private float blinkStartTime;

    /// <summary>True while this button's indicator is asking to be pressed.</summary>
    public bool IsBlinking => isBlinking;

    /// <summary>Starts or stops the indicator light pulse.</summary>
    public void SetBlinking(bool active)
    {
        // Ignore repeat calls so the pulse does not restart mid-cycle.
        if (active == isBlinking || !TryGetLightMaterial())
        {
            return;
        }

        isBlinking = active;

        if (active)
        {
            blinkStartTime = Time.time;
            lightMaterial.EnableKeyword(EmissionKeyword);
        }
        else
        {
            lightMaterial.SetColor(EmissionColorId, Color.black);
            lightMaterial.DisableKeyword(EmissionKeyword);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (audioSource != null && clickClip != null)
        {
            audioSource.PlayOneShot(clickClip);
        }

        OnButtonClicked?.Invoke(channel);
    }

    private void Update()
    {
        if (!isBlinking)
        {
            return;
        }

        // Smooth 0 -> 1 -> 0 wave that always starts from dark.
        float phase = (Time.time - blinkStartTime) * PulsesPerSecond * 2f * Mathf.PI;
        float pulse = 0.5f - 0.5f * Mathf.Cos(phase);

        lightMaterial.SetColor(EmissionColorId, blinkColor * (emissionIntensity * pulse));
    }

    private void OnDisable()
    {
        // Don't leave the light stuck on if the button is disabled mid-blink.
        SetBlinking(false);
    }

    private void OnDestroy()
    {
        // Renderer.material creates an instance that we own and must release.
        if (lightMaterial != null)
        {
            Destroy(lightMaterial);
        }
    }

    private bool TryGetLightMaterial()
    {
        if (lightMaterial == null && targetLightRenderer != null)
        {
            lightMaterial = targetLightRenderer.material;
        }

        return lightMaterial != null;
    }
}
