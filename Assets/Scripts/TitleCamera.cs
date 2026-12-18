using UnityEngine;

/// <summary>
/// Frames the storm window while the title screen is up, then glides back to the
/// desk view once the shift starts. The camera is saved in the scene at the title
/// pose, so the desk view is stored here. Only watches the title screen, so game
/// flow is untouched.
/// </summary>
[RequireComponent(typeof(Camera))]
public class TitleCamera : MonoBehaviour
{
    [SerializeField] private GameObject titleScreen;

    [Header("Title Pose (world space)")]
    [SerializeField] private Vector3 titlePosition = new Vector3(0.05f, 1.67f, -1f);
    [SerializeField] private Vector3 titleEuler = new Vector3(10f, 0f, 0f);
    [SerializeField] private float titleFieldOfView = 61f;

    [Header("Desk Pose (world space, used during play)")]
    [SerializeField] private Vector3 deskPosition = new Vector3(0f, 2.1f, -1.95f);
    [SerializeField] private Vector3 deskEuler = new Vector3(31f, 0f, 0f);
    [SerializeField] private float deskFieldOfView = 58f;

    [SerializeField] private float moveDuration = 1.8f;

    private Camera view;
    private float blend; // 0 = desk, 1 = title.

    private void Awake()
    {
        view = GetComponent<Camera>();
        blend = titleScreen != null && titleScreen.activeSelf ? 1f : 0f;
        Apply();
    }

    private void LateUpdate()
    {
        float goal = titleScreen != null && titleScreen.activeSelf ? 1f : 0f;
        if (Mathf.Approximately(blend, goal))
        {
            return;
        }

        blend = Mathf.MoveTowards(blend, goal, Time.deltaTime / Mathf.Max(0.01f, moveDuration));
        Apply();
    }

    private void Apply()
    {
        float eased = Mathf.SmoothStep(0f, 1f, blend);

        transform.SetPositionAndRotation(
            Vector3.Lerp(deskPosition, titlePosition, eased),
            Quaternion.Slerp(Quaternion.Euler(deskEuler), Quaternion.Euler(titleEuler), eased));

        view.fieldOfView = Mathf.Lerp(deskFieldOfView, titleFieldOfView, eased);
    }
}
