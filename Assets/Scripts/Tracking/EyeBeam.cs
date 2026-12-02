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
    [SerializeField] private float targetRadius = 10f;
    
    [Tooltip("If a targetable has a child with this name, the camera aims at it instead")]
    [SerializeField] private string aimPointName = "CenterPoint";

    [Header("Debug")]
    [Tooltip("Show the area the eye tracking is targetting")]
    [SerializeField] private bool debugShowArea = false;
    [SerializeField] private Color debugAreaColor = new Color(1f, 0.92f, 0.1f, 0.25f);


    private LineRenderer _line;
    private Camera _cam;
    private Transform _debugSphere;
    private Material _debugMaterial;

    private Vector3 _beamEnd;
    private bool _hasBeam;
    private Transform _currentTarget;
    private readonly Collider[] overlapBuffer = new Collider[32]; 


    private void Awake()
    { 
        _cam = Camera.main;

        CreateDebug();
    }

    private void OnDestroy()
    {
        if (_debugSphere != null)
        {
            Destroy(_debugSphere.gameObject);
        }
        if (_debugMaterial != null)
        {
            Destroy(_debugMaterial);
        }
    }

    private void CreateDebug()
    {
        // Line
        _line = GetComponent<LineRenderer>();
        _line.positionCount = 2;
        _line.useWorldSpace = true;
        _line.startWidth = 0.01f;
        _line.endWidth = 0.01f;
        if (_line.sharedMaterial == null)
            _line.material = new Material(Shader.Find("Sprites/Default"));
        _line.startColor = _line.endColor = Color.red;

        // Sphere
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "EyeBeam_DebugArea";

        // no collider visual only
        Destroy(go.GetComponent<Collider>());

        // Sprites/Default supports transparency and works in any render pipeline
        _debugMaterial = new Material(Shader.Find("Sprites/Default"));
        _debugMaterial.color = debugAreaColor;
        go.GetComponent<Renderer>().sharedMaterial = _debugMaterial;

        _debugSphere = go.transform;
        _debugSphere.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        _hasBeam = false;

        if (betInputDevice == null || _cam == null || rayOrigin == null)
        {
            HideVisuals();
            return;
        }

        if (betInputDevice.trackingStatus.ReadValue() != 1)
        {
            HideVisuals();
            return;
        }

        Vector2 beam = betInputDevice.viewportGazePosition.ReadValue();

        // Direction comes from the real rendering camera (Main Camera),
        // which Cinemachine drives to match the PlayerFollowCamera.
        Ray beamRay = _cam.ViewportPointToRay(new Vector3(beam.x, beam.y, 0f));

        Vector3 start = rayOrigin.TransformPoint(startOffset);
        Vector3 end = Physics.Raycast(beamRay, out RaycastHit hit, maxDistance)
            ? hit.point
            : beamRay.origin + beamRay.direction * maxDistance;

        _beamEnd = end;
        _hasBeam = true;

        UpdateVisuals(start, end);
    }

    private void UpdateVisuals(Vector3 start, Vector3 end)
    {
        // Line and sphere are both debug-only
        _line.enabled = debugShowArea;
        _debugSphere.gameObject.SetActive(debugShowArea);

        if (!debugShowArea)
        {
            return;
        }
        //line
        _line.SetPosition(0, start);
        _line.SetPosition(1, end);
        //sphere
        _debugSphere.position = end;
        _debugSphere.localScale = Vector3.one * (targetRadius * 2f);
        _debugMaterial.color = debugAreaColor;
    }

    private void HideVisuals()
    {
        _line.enabled = false;
        if (_debugSphere != null) _debugSphere.gameObject.SetActive(false);
    }

    public Transform GetTarget()
    {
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
            return null;        // only the current target is in range: keep it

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

    public void ToggleDebug()
    {
        debugShowArea = !debugShowArea;
    }
}
