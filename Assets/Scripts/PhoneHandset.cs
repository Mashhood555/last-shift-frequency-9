using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// The desk telephone handset. It rattles while a call is ringing, waits for the
/// operator's hand, lifts to their ear and settles back on the cradle afterwards.
/// Also draws the coiled cord between the handset and the phone.
///
/// Requirements for clicks: a Collider on this object or a child, a
/// PhysicsRaycaster on the camera and an EventSystem in the scene.
/// </summary>
public class PhoneHandset : MonoBehaviour, IPointerClickHandler
{
    [Header("Held Pose")]
    [Tooltip("Pose at the operator's ear. When empty, the viewport pose below is used.")]
    [SerializeField] private Transform heldAnchor;
    [Tooltip("Seconds the operator's hand takes to reach the cradle before the handset moves.")]
    [SerializeField] private float reachDuration = 0.4f;
    [SerializeField] private Camera viewCamera;
    [Tooltip("Viewport x/y and distance from the camera, so it holds up at any aspect ratio.")]
    [SerializeField] private Vector3 heldViewport = new Vector3(0.07f, 0.6f, 0.8f);
    [Tooltip("Rotation relative to the camera while held.")]
    [SerializeField] private Vector3 heldEuler = new Vector3(0f, 20f, 75f);
    [SerializeField] private float moveDuration = 0.55f;
    [SerializeField] private float liftArc = 0.12f;

    [Header("Ringing")]
    [SerializeField] private float jitterDistance = 0.006f;
    [SerializeField] private float jitterDegrees = 3.5f;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip ringClip;
    [SerializeField] private AudioClip pickupClip;

    [Header("Cord")]
    [SerializeField] private LineRenderer cord;
    [SerializeField] private Transform cordBase;
    [SerializeField] private Transform cordPlug;

    /// <summary>Raised when the player clicks the handset.</summary>
    public event Action OnClicked;

    /// <summary>0 = hand at rest, 1 = hand on the handset.</summary>
    public float Reach => reach;

    /// <summary>0 = on the cradle, 1 = at the ear.</summary>
    public float LiftAmount => blend;

    public bool IsLifted => lifted;
    public bool IsRinging => ringing;

    /// <summary>Where the fingers close around the grip.</summary>
    public Vector3 GripPosition => transform.TransformPoint(gripOffset);

    private static readonly Vector3 gripOffset = new Vector3(0f, 0.03f, -0.02f);
    private const int CordPoints = 160;
    private const int CordTurns = 26;
    private const float CoilRadius = 0.009f;

    private readonly Vector3[] cordPositions = new Vector3[CordPoints];
    private Collider[] colliders;
    private Vector3 cradlePosition;
    private Quaternion cradleRotation;
    private float blend;
    private float reach;
    private bool lifted;
    private bool ringing;

    private void Awake()
    {
        colliders = GetComponentsInChildren<Collider>();
        cradlePosition = transform.position;
        cradleRotation = transform.rotation;
        cord.positionCount = CordPoints;
    }

    /// <summary>Starts or stops the bell and the rattle.</summary>
    public void SetRinging(bool active)
    {
        if (active == ringing || (active && lifted))
        {
            return;
        }

        ringing = active;

        if (active && ringClip != null)
        {
            audioSource.clip = ringClip;
            audioSource.loop = true;
            audioSource.Play();
        }
        else if (!active)
        {
            audioSource.Stop();
        }
    }

    /// <summary>Takes the handset off the cradle.</summary>
    public void Lift()
    {
        if (lifted)
        {
            return;
        }

        SetRinging(false);
        SetLifted(true);
    }

    /// <summary>Ends the call: stops any ringing and returns the handset.</summary>
    public void HangUp()
    {
        SetRinging(false);

        if (lifted)
        {
            SetLifted(false);
        }
    }

    /// <summary>Snaps straight back to the cradle without sound.</summary>
    public void ResetToCradle()
    {
        SetRinging(false);
        lifted = false;
        blend = 0f;
        reach = 0f;
        SetClickable(true);
        transform.SetPositionAndRotation(cradlePosition, cradleRotation);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        OnClicked?.Invoke();
    }

    private void SetLifted(bool value)
    {
        lifted = value;

        // While held it must not block clicks on the desk behind it.
        SetClickable(!value);

        // Picking up is heard when the handset leaves the cradle (see Update);
        // putting down is heard straight away.
        if (!value && pickupClip != null)
        {
            audioSource.PlayOneShot(pickupClip);
        }
    }

    private void SetClickable(bool value)
    {
        foreach (Collider part in colliders)
        {
            part.enabled = value;
        }
    }

    private void Update()
    {
        // The hand arrives first, then the handset moves; on the way back the
        // handset lands first, then the hand withdraws.
        if (lifted || blend <= 0f)
        {
            reach = Mathf.MoveTowards(reach, lifted ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, reachDuration));
        }

        if (!lifted || reach >= 1f)
        {
            if (lifted && blend <= 0f && pickupClip != null)
            {
                audioSource.PlayOneShot(pickupClip);
            }

            blend = Mathf.MoveTowards(blend, lifted ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, moveDuration));
        }

        float eased = Mathf.SmoothStep(0f, 1f, blend);

        Vector3 held = heldAnchor != null ? heldAnchor.position : viewCamera.ViewportToWorldPoint(heldViewport);
        Quaternion heldRotation = heldAnchor != null
            ? heldAnchor.rotation
            : viewCamera.transform.rotation * Quaternion.Euler(heldEuler);
        Vector3 position = Vector3.Lerp(cradlePosition, held, eased)
            + Vector3.up * (liftArc * Mathf.Sin(eased * Mathf.PI));
        Quaternion rotation = Quaternion.Slerp(cradleRotation, heldRotation, eased);

        // Rattle only during the two bursts at the start of each 3 s ring cycle.
        if (ringing && blend <= 0f && Time.time % 3f < 1.1f)
        {
            float shake = Time.time * 70f;
            position += Vector3.up * (Mathf.Abs(Mathf.Sin(shake)) * jitterDistance);
            rotation *= Quaternion.Euler(Mathf.Sin(shake * 1.3f) * jitterDegrees, 0f, Mathf.Sin(shake * 0.9f) * jitterDegrees * 0.5f);
        }

        transform.SetPositionAndRotation(position, rotation);
    }

    private void LateUpdate()
    {
        Vector3 start = cordBase.position;
        Vector3 end = cordPlug.position;

        // A Bezier curve that sags toward the desk, wound into a coil.
        Vector3 control = (start + end) * 0.5f;
        control.y = Mathf.Min(start.y, end.y) - 0.04f;

        for (int i = 0; i < CordPoints; i++)
        {
            float t = i / (CordPoints - 1f);
            Vector3 point = Vector3.Lerp(Vector3.Lerp(start, control, t), Vector3.Lerp(control, end, t), t);
            Vector3 tangent = Vector3.Lerp(control - start, end - control, t).normalized;
            Vector3 side = Vector3.Cross(tangent, Vector3.forward).normalized;
            Vector3 other = Vector3.Cross(tangent, side);
            float angle = t * CordTurns * Mathf.PI * 2f;
            float radius = CoilRadius * Mathf.Clamp01(Mathf.Min(t, 1f - t) * 12f);
            cordPositions[i] = point + (side * Mathf.Cos(angle) + other * Mathf.Sin(angle)) * radius;
        }

        cord.SetPositions(cordPositions);
    }
}
