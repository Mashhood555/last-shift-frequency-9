using UnityEngine;

/// <summary>
/// Life for the radio face: the needle hunts across the amber scale, settles on
/// whichever channel is calling (or was last pressed), and the knobs turn with it.
/// </summary>
public class RadioTuner : MonoBehaviour
{
    [SerializeField] private Transform needle;
    [SerializeField] private Transform[] knobs;
    [SerializeField] private DeskButton buttonA;
    [SerializeField] private DeskButton buttonB;

    [Header("Needle travel (offset along world X from its start)")]
    [SerializeField] private float channelAOffset = -0.2f;
    [SerializeField] private float channelBOffset = 0.2f;
    [SerializeField] private float smoothTime = 0.35f;
    [SerializeField] private float degreesPerMetre = 700f;

    private Vector3 needleHome;
    private Quaternion[] knobHomes;
    private float offset;
    private float velocity;
    private float target;

    private void Awake()
    {
        needleHome = needle.position;
        knobHomes = new Quaternion[knobs.Length];

        for (int i = 0; i < knobs.Length; i++)
        {
            knobHomes[i] = knobs[i].rotation;
        }
    }

    private void OnEnable()
    {
        buttonA.OnButtonClicked += TuneTo;
        buttonB.OnButtonClicked += TuneTo;
    }

    private void OnDisable()
    {
        buttonA.OnButtonClicked -= TuneTo;
        buttonB.OnButtonClicked -= TuneTo;
    }

    private void TuneTo(RadioCallData.RadioChannel channel)
    {
        target = channel == RadioCallData.RadioChannel.B ? channelBOffset : channelAOffset;
    }

    private void Update()
    {
        bool a = buttonA.IsBlinking;
        bool b = buttonB.IsBlinking;

        if (a && b)
        {
            // Both calling at once: the needle swings between them.
            target = Mathf.Sin(Time.time * 2.2f) > 0f ? channelBOffset : channelAOffset;
        }
        else if (a || b)
        {
            target = a ? channelAOffset : channelBOffset;
        }

        offset = Mathf.SmoothDamp(offset, target, ref velocity, smoothTime);
        float drift = (Mathf.PerlinNoise(Time.time * 1.8f, 3f) - 0.5f) * 0.016f;
        needle.position = needleHome + Vector3.right * (offset + drift);

        // The knobs sit on the front face, so they spin about world Z.
        for (int i = 0; i < knobs.Length; i++)
        {
            float turn = (offset + drift) * degreesPerMetre * (i == 0 ? -1f : 0.6f);
            knobs[i].rotation = Quaternion.AngleAxis(turn, Vector3.forward) * knobHomes[i];
        }
    }
}
