using UnityEngine;

/// <summary>
/// The operator in the chair: breathes, leans, turns their head toward whatever
/// needs attention, and reaches for the handset with a two-bone arm. PhoneHandset
/// decides when the hand arrives and lifts; this only follows it.
///
/// Visual only: none of these objects carries a collider, so clicks pass through.
/// </summary>
public class OperatorRig : MonoBehaviour
{
    [Header("Body")]
    [SerializeField] private Transform torso;
    [SerializeField] private Transform head;
    [SerializeField] private Transform shoulder;

    [Header("Arm (segments are unit-height capsules along local Y)")]
    [SerializeField] private Transform upperArm;
    [SerializeField] private Transform foreArm;
    [SerializeField] private Transform elbow;
    [SerializeField] private Transform hand;
    [SerializeField] private float upperLength = 0.64f;
    [SerializeField] private float foreLength = 0.62f;
    [Tooltip("Arm length while the handset is at the ear, so the folded elbow stays close.")]
    [SerializeField, Range(0.3f, 1f)] private float foldedScale = 0.55f;
    [SerializeField] private Vector3 restHandPosition = new Vector3(0.02f, 0.78f, -0.6f);
    [Tooltip("Which way the elbow bends out.")]
    [SerializeField] private Vector3 elbowHint = new Vector3(1f, -0.6f, -0.3f);

    [Header("Attention")]
    [SerializeField] private PhoneHandset phone;
    [SerializeField] private MapInspector map;
    [SerializeField] private Transform phoneLookTarget;
    [SerializeField] private Transform mapLookTarget;
    [SerializeField] private Transform radioLookTarget;

    [Header("Motion")]
    [SerializeField] private float breathsPerMinute = 13f;
    [SerializeField] private float breathRise = 0.012f;
    [SerializeField] private float reachLean = 0.14f;

    private Vector3 torsoHome;
    private Quaternion torsoHomeRotation;
    private Quaternion headHomeRotation;
    private Quaternion look = Quaternion.identity;

    private void Awake()
    {
        torsoHome = torso.position;
        torsoHomeRotation = torso.rotation;
        headHomeRotation = head.rotation;
    }

    // After PhoneHandset.Update, so the hand never trails the handset by a frame.
    private void LateUpdate()
    {
        float breath = Mathf.Sin(Time.time * breathsPerMinute / 60f * Mathf.PI * 2f);
        float reach = Mathf.SmoothStep(0f, 1f, phone.Reach);
        float held = Mathf.SmoothStep(0f, 1f, phone.LiftAmount);

        // Lean forward to grab, then settle back with the handset at the ear.
        float lean = reach * (1f - held * 0.75f);
        torso.position = torsoHome + Vector3.up * (breath * breathRise) + Vector3.forward * (lean * reachLean);
        torso.rotation = Quaternion.Euler(breath * 0.8f + lean * 7f, 0f, breath * 0.25f) * torsoHomeRotation;

        TurnHead(breath);
        PoseArm(reach, held);
    }

    private void TurnHead(float breath)
    {
        Transform focus = map.IsInspecting ? mapLookTarget
            : phone.IsRinging ? phoneLookTarget
            : phone.IsLifted ? radioLookTarget
            : null;

        Quaternion goal;

        if (focus != null)
        {
            // Turn most of the way, the way a head does before the eyes finish.
            Vector3 toFocus = focus.position - head.position;
            goal = Quaternion.Slerp(Quaternion.identity, Quaternion.LookRotation(toFocus), 0.65f);
        }
        else
        {
            // Idle: a slow glance between the desk and the storm.
            float yaw = (Mathf.PerlinNoise(Time.time * 0.11f, 0.3f) - 0.5f) * 55f;
            goal = Quaternion.Euler(6f, yaw, 0f);
        }

        look = Quaternion.Slerp(look, goal, 1f - Mathf.Exp(-3f * Time.deltaTime));
        head.rotation = look * Quaternion.Euler(breath * 0.9f, 0f, 0f) * headHomeRotation;
    }

    private void PoseArm(float reach, float held)
    {
        // The stylised arm is long enough to cross the desk, and draws in as it folds.
        float scale = Mathf.Lerp(1f, foldedScale, held);
        float upper = upperLength * scale;
        float fore = foreLength * scale;
        Vector3 start = shoulder.position;
        Vector3 goal = Vector3.Lerp(restHandPosition, phone.GripPosition, reach)
            + Vector3.up * (0.1f * Mathf.Sin(reach * Mathf.PI));

        Vector3 toGoal = goal - start;
        float distance = Mathf.Clamp(toGoal.magnitude, Mathf.Abs(upper - fore) + 0.01f, upper + fore - 0.001f);
        Vector3 direction = toGoal.normalized;

        // Law of cosines gives the elbow's distance along and away from the reach line.
        float along = (upper * upper - fore * fore + distance * distance) / (2f * distance);
        float away = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
        Vector3 bend = Vector3.ProjectOnPlane(elbowHint, direction).normalized;
        Vector3 joint = start + direction * along + bend * away;
        Vector3 wrist = start + direction * distance;

        PlaceSegment(upperArm, start, joint);
        PlaceSegment(foreArm, joint, wrist);
        elbow.position = joint;

        Vector3 forward = (wrist - joint).normalized;
        hand.SetPositionAndRotation(wrist, Quaternion.LookRotation(forward, Vector3.up));
    }

    private static void PlaceSegment(Transform segment, Vector3 from, Vector3 to)
    {
        Vector3 span = to - from;
        segment.SetPositionAndRotation((from + to) * 0.5f, Quaternion.FromToRotation(Vector3.up, span));
        Vector3 scale = segment.localScale;
        scale.y = span.magnitude * 0.5f;
        segment.localScale = scale;
    }
}
