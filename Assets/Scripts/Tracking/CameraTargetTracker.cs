using Unity.Cinemachine;
using StarterAssets;
using UnityEngine;

public class CameraTargetTracker : MonoBehaviour
{
    [Header("Cameras")]
    [SerializeField] private CinemachineCamera playerCamera;
    [SerializeField] private CinemachineCamera trackingCamera;

    [Header("Player")]
    [SerializeField] private ThirdPersonController playerController;
    [SerializeField] private Transform playerCameraRoot;

    [Header("Tracking")]
    [SerializeField] private Transform currentTarget;
    [SerializeField] private bool trackingOn = true;

    private Transform pivot;

    void Awake()
    {
        pivot = new GameObject("TrackingPivot").transform;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Apply();
    }

    // Lets you toggle the checkbox in the Inspector during play mode
    void OnValidate()
    {
        if (Application.isPlaying && pivot != null)
        {
            Apply();
        }
    }

    private void LateUpdate()
    {
        if (trackingOn && currentTarget != null)
        {
            UpdatePivot();
        }
    }

    private void UpdatePivot()
    {
        pivot.position = playerCameraRoot.position;

        Vector3 dir = currentTarget.position - pivot.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.0001f)
            pivot.rotation = Quaternion.LookRotation(dir, Vector3.up);
    }


    void Apply()
    {
        if (playerCamera == null || trackingCamera == null) return;

        bool active = trackingOn && currentTarget != null;

        if (active) UpdatePivot();

        trackingCamera.Follow = pivot;          // pivot needed to keep the camera behind the player
        trackingCamera.LookAt = currentTarget;  // direction of the camera

        trackingCamera.Priority.Value = playerCamera.Priority.Value + (active ? 10 : -10);

        if (playerController != null)
            playerController.LockCameraPosition = active;
    }

    // Call these later from the Beam eye tracking code
    public void SetTarget(Transform target)
    {
        currentTarget = target;
        Apply();
    }

    public void SetTrackingEnabled(bool on)
    {
        trackingOn = on;
        Apply();
    }
}
