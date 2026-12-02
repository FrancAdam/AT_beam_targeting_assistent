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
    [SerializeField] private bool trackingOn = true;
    
    

    private Transform _currentTarget;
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

    /// <summary>
    /// Keep the tracking camera in correct position to the player
    /// </summary>
    private void UpdatePivot()
    {
        _pivot.position = playerCameraRoot.position;

        Vector3 dir = _currentTarget.position - _pivot.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.0001f)
            _pivot.rotation = Quaternion.LookRotation(dir, Vector3.up);
    }

    /// <summary>
    /// Used for syncing the player and tracking cameras
    /// </summary>
    private void SyncPlayerCamera()
    {
        if (playerController == null) return;

        Vector3 e = trackingCamera.transform.eulerAngles;
        playerController.SetCameraAngles(e.y, Mathf.DeltaAngle(0f, e.x));
    }

    /// <summary>
    /// Aplies the trackingCamera direction. Tracks _currentTarget
    /// </summary>
    void Apply()
    {
        if (playerCamera == null || trackingCamera == null) return;

        bool wasActive = _isActive;
        _isActive = trackingOn && _currentTarget != null;

        // Tracking just ended: hand the current view back to the player camera
        if (wasActive && !_isActive)
            SyncPlayerCamera();

        if (_isActive)
        {
            UpdatePivot();
        }

        trackingCamera.Follow = _pivot;          // _pivot needed to keep the camera behind the player
        trackingCamera.LookAt = _currentTarget;  // direction of the camera
        trackingCamera.Priority.Value = playerCamera.Priority.Value + (_isActive ? 10 : -10);

        if (playerController != null)
        {
            playerController.LockCameraPosition = _isActive;
        }

        UpdateOutline();
    }

    /// <summary>
    /// Called from TrackingInput.cs on the player -> sets tracking target if possible
    /// </summary>
    /// <param name="target">
    /// whatever the player is looking at and is trackable
    /// </param>
    public void SetTarget(Transform target)
    {
        if (!trackingOn)
        {
            trackingOn = true;
        }
        _currentTarget = target;
        Apply();
    }

    /// <summary>
    /// Deselects and turns of the tracking
    /// </summary>
    public void DeselectTarget()
    {
        if (trackingOn)
        {
            trackingOn = false;
            SetTarget(null);
        }

        Apply();
    }

    /// <summary>
    /// Getter for Tracking on or off
    /// </summary>
    /// <returns></returns>
    public bool GetTrackingStatus()
    {
        return trackingOn; // TODO: this might not need to exist anymore, not sure
    }

    /// <summary>
    /// Updates the shader outline on the currently selected target
    /// </summary>
    private void UpdateOutline()
    {
        // _currentTarget may be a child (e.g. CenterPoint), so look up to the root
        TrackOutline wanted = (_isActive && _currentTarget != null)
            ? _currentTarget.GetComponentInParent<TrackOutline>()
            : null;

        if (wanted == outlined) return;

        if (outlined != null) outlined.SetOutline(false);
        outlined = wanted;
        if (outlined != null) outlined.SetOutline(true);
    }
}
