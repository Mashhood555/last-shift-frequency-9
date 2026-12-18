using UnityEngine;

/// <summary>
/// Gentle storm-power flicker for a lamp: a slow waver plus an occasional short
/// sag. Kept soft and infrequent so it never strobes.
/// </summary>
[RequireComponent(typeof(Light))]
public class LampFlicker : MonoBehaviour
{
    [SerializeField, Range(0f, 0.3f)] private float waver = 0.07f;
    [SerializeField, Range(0f, 0.6f)] private float sagDepth = 0.3f;
    [SerializeField] private float sagDuration = 0.35f;
    [SerializeField] private Vector2 secondsBetweenSags = new Vector2(7f, 16f);

    private Light lamp;
    private float baseIntensity;
    private float nextSag;

    private void Awake()
    {
        lamp = GetComponent<Light>();
        baseIntensity = lamp.intensity;
        ScheduleSag();
    }

    private void Update()
    {
        float level = 1f + (Mathf.PerlinNoise(Time.time * 6f, 0.5f) - 0.5f) * 2f * waver;

        float into = Time.time - nextSag;
        if (into >= sagDuration)
        {
            ScheduleSag();
        }
        else if (into > 0f)
        {
            level -= sagDepth * Mathf.Sin(into / sagDuration * Mathf.PI);
        }

        lamp.intensity = baseIntensity * level;
    }

    private void OnDisable()
    {
        lamp.intensity = baseIntensity;
    }

    private void ScheduleSag()
    {
        nextSag = Time.time + Random.Range(secondsBetweenSags.x, secondsBetweenSags.y);
    }
}
