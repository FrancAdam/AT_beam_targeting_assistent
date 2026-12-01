using Eyeware.BeamEyeTracker.Unity;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class EyeBeam : BeamEyeTrackerMonoBehaviour
{
    [SerializeField] private Transform rayOrigin;
    [SerializeField] private float maxDistance = 50f;

    [Tooltip("Offset so the line is visible.")]
    [SerializeField] private Vector3 startOffset = new Vector3(0.15f, -0.15f, 0.3f);

    [Header("Targeting")]
    [SerializeField] private string targetTag = "Targetable";
    [SerializeField] private float targetRadius = 2f;
    //[Tooltip("Layers the eye beam ray can hit, Exclude player")]
    //[SerializeField] private LayerMask beamMask = -0;
    [Tooltip("If a targetable has a child with this name, the camera aims at it instead")]
    [SerializeField] private string aimPointName = "CenterPoint";


    private LineRenderer _line;
    private Camera _cam;

    private Vector3 _beamEnd;
    private bool _hasBeam;
    private Transform _currentTarget;
    private readonly Collider[] overlapBuffer = new Collider[32]; 


    private void Awake()
    {
        _line = GetComponent<LineRenderer>();
        _line.positionCount = 2;
        _line.useWorldSpace = true;
        _line.startWidth = 0.01f;
        _line.endWidth = 0.01f;
        if (_line.sharedMaterial == null)
            _line.material = new Material(Shader.Find("Sprites/Default"));
        _line.startColor = _line.endColor = Color.red;

        _cam = Camera.main;
    }

    private void LateUpdate()
    {
        _hasBeam = false;

        if (betInputDevice == null || _cam == null || rayOrigin == null)
        {
            _line.enabled = false;
            return;
        }

        if (betInputDevice.trackingStatus.ReadValue() != 1)
        {
            _line.enabled = false;
            return;
        }

        Vector2 gaze = betInputDevice.viewportGazePosition.ReadValue();

        // Direction comes from the real rendering camera (Main Camera),
        // which Cinemachine drives to match the PlayerFollowCamera.
        Ray gazeRay = _cam.ViewportPointToRay(new Vector3(gaze.x, gaze.y, 0f));

        Vector3 start = rayOrigin.TransformPoint(startOffset);
        Vector3 end = Physics.Raycast(gazeRay, out RaycastHit hit, maxDistance)
            ? hit.point
            : gazeRay.origin + gazeRay.direction * maxDistance;

        _beamEnd = end;
        _hasBeam = true;

        _line.enabled = true;
        _line.SetPosition(0, start);
        _line.SetPosition(1, end);
    }

    public Transform GetTarget()
    {
        // using the already existing raycast in a certain radius at the end of the raycast
        // if a gameobject with a tag "targetable" collides with the radius it returns its Transform (needs to be its specific transorm so the camera can follow it
        // - if theres no target return null
        // - if its pressed when a target is already selected:
        //              - if theres no other target, keep the same target
        //              - if theres a different target in the radius, select the other target
        // - always prioritze the one closes to the center of the raycast
        if (!_hasBeam)
        {
            return null;
        }

        int count = Physics.OverlapSphereNonAlloc(
            _beamEnd, targetRadius, overlapBuffer, ~0, QueryTriggerInteraction.Ignore);

        Transform bestOther = null;
        float bestOtherDist = float.MaxValue;
        bool currentInRadius = false;

        for (int i = 0; i < count; i++)
        {
            Collider col = overlapBuffer[i];
            if (!col.CompareTag(targetTag)) continue;

            Transform t = ResolveAimPoint(col.transform);

            if (t == _currentTarget)
            {
                currentInRadius = true;
                continue;
            }

            // Distance from the end of the gaze ray to the closest point of this collider
            float d = (col.bounds.ClosestPoint(_beamEnd) - _beamEnd).sqrMagnitude;
            if (d < bestOtherDist)
            {
                bestOtherDist = d;
                bestOther = t;
            }
        }

        if (bestOther != null)
        {
            _currentTarget = bestOther;   // a different target is in range: switch to the nearest one
            return _currentTarget;
        }

        if (currentInRadius)
            return _currentTarget;        // only the current target is in range: keep it

        return null;                     // nothing in range
    }

    /// <summary>
    /// Returns either the Root of the transform or if the transform has a child called aimPointName (centerpoint)
    /// returns the centerpoint instead
    /// </summary>
    /// <param name="root"></param>
    /// <returns>
    /// either returns back the same or centerpoint defined by a child
    /// </returns>
    private Transform ResolveAimPoint(Transform root)
    {
        Transform p = root.Find(aimPointName);
        return p != null ? p : root;
    }
}
