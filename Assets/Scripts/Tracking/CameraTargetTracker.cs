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

    private Transform _pivot;
    private bool _isActive;
    private TrackOutline outlined;

    void Awake()
    {
        _pivot = new GameObject("TrackingPivot").transform;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Apply();
    }

    // Lets you toggle the checkbox in the Inspector during play mode
    void OnValidate()
    {
        if (Application.isPlaying && _pivot != null)
        {
            Apply();
        }
    }

    private void LateUpdate()
    {
        if (!_isActive)
        {
            return;
        }

        UpdatePivot();
    }

    private void UpdatePivot()
    {
        _pivot.position = playerCameraRoot.position;

        Vector3 dir = currentTarget.position - _pivot.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.0001f)
            _pivot.rotation = Quaternion.LookRotation(dir, Vector3.up);
    }

    // Copy the tracking camera's look direction into the player controller,
    // so when tracking ends the player camera is already facing the same way.
    private void SyncPlayerCamera()
    {
        if (playerController == null) return;

        Vector3 e = trackingCamera.transform.eulerAngles;
        playerController.SetCameraAngles(e.y, Mathf.DeltaAngle(0f, e.x));
    }


    void Apply()
    {
        if (playerCamera == null || trackingCamera == null) return;

        bool wasActive = _isActive;
        _isActive = trackingOn && currentTarget != null;

        // Tracking just ended: hand the current view back to the player camera
        if (wasActive && !_isActive)
            SyncPlayerCamera();

        if (_isActive)
        {
            UpdatePivot();
        }

        trackingCamera.Follow = _pivot;          // _pivot needed to keep the camera behind the player
        trackingCamera.LookAt = currentTarget;  // direction of the camera
        trackingCamera.Priority.Value = playerCamera.Priority.Value + (_isActive ? 10 : -10);

        if (playerController != null)
        {
            playerController.LockCameraPosition = _isActive;
        }

        UpdateOutline();
    }

    // Call these later from the Beam eye tracking code
    public void SetTarget(Transform target)
    {
        if (!trackingOn)
        {
            trackingOn = true;
        }
        currentTarget = target;
        Apply();
    }

    public void DeselectTarget()
    {
        if (trackingOn)
        {
            trackingOn = false;
            SetTarget(null);
        }

        Apply();
    }

    public bool GetTrackingStatus()
    {
        return trackingOn;
    }

    private void UpdateOutline()
    {
        // currentTarget may be a child (e.g. CenterPoint), so look up to the root
        TrackOutline wanted = (_isActive && currentTarget != null)
            ? currentTarget.GetComponentInParent<TrackOutline>()
            : null;

        if (wanted == outlined) return;

        if (outlined != null) outlined.SetOutline(false);
        outlined = wanted;
        if (outlined != null) outlined.SetOutline(true);
    }
}
