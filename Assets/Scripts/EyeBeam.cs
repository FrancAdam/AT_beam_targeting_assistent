using Eyeware.BeamEyeTracker.Unity;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class GazeRay : BeamEyeTrackerMonoBehaviour
{
    [SerializeField] private Transform rayOrigin;

    [SerializeField] private float maxDistance = 50f;

    [Tooltip("Offset so the line is visible.")]
    [SerializeField] private Vector3 startOffset = new Vector3(0.15f, -0.15f, 0.3f);


    private LineRenderer line;
    private Camera cam;

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.startWidth = 0.01f;
        line.endWidth = 0.01f;
        if (line.sharedMaterial == null)
            line.material = new Material(Shader.Find("Sprites/Default"));
        line.startColor = line.endColor = Color.red;

        cam = Camera.main;
    }

    private void LateUpdate()
    {
        if (betInputDevice == null || cam == null || rayOrigin == null)
        {
            line.enabled = false;
            return;
        }

        if (betInputDevice.trackingStatus.ReadValue() != 1)
        {
            line.enabled = false;
            return;
        }

        Vector2 gaze = betInputDevice.viewportGazePosition.ReadValue();

        // Direction comes from the real rendering camera (Main Camera),
        // which Cinemachine drives to match the PlayerFollowCamera.
        Ray gazeRay = cam.ViewportPointToRay(new Vector3(gaze.x, gaze.y, 0f));

        Vector3 start = rayOrigin.TransformPoint(startOffset);
        Vector3 end = Physics.Raycast(gazeRay, out RaycastHit hit, maxDistance)
            ? hit.point
            : gazeRay.origin + gazeRay.direction * maxDistance;

        line.enabled = true;
        line.SetPosition(0, start);
        line.SetPosition(1, end);
    }
}
