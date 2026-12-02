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
    [SerializeField] private float gazeRadius = 0.1f;
    [SerializeField] private float adjustTick = 0.05f;
    
    [Tooltip("If a targetable has a child with this name, the camera aims at it instead")]
    [SerializeField] private string aimPointName = "CenterPoint";

    [Header("Debug")]
    [Tooltip("Show the area the eye tracking is targetting")]
    [SerializeField] private bool debugShowArea = false;
    [SerializeField] private Color debugAreaColor = new Color(1f, 0.92f, 0.1f, 0.25f);


    private LineRenderer _line;
    private Camera _cam;

    private Vector3 _beamEnd;
    private bool _hasBeam;
    private Transform _currentTarget;

    private Vector2 _gazeViewport;
    private Texture2D _circleTex;

    private void Awake()
    { 
        _cam = Camera.main;

        CreateDebug();
    }

    //private override void OnDestroy()
    //{
    //    base.OnDestroy();

    //    if (_circleTex != null)
    //    {
    //        Destroy(_circleTex);
    //    }
    //}

    /// <summary>
    /// Creates the line and circle debug to signal where the player is looking
    /// </summary>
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

        const int size = 128;
        _circleTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                _circleTex.SetPixel(x, y, dx * dx + dy * dy <= 1f ? Color.white : Color.clear);
            }
        _circleTex.Apply();
    }

    private void OnGUI()
    {
        if (!debugShowArea || !_hasBeam) return;

        float r = gazeRadius * Screen.height;
        // GUI y runs top-down, viewport y runs bottom-up
        Vector2 p = new Vector2(_gazeViewport.x * Screen.width, (1f - _gazeViewport.y) * Screen.height);

        GUI.color = debugAreaColor;
        GUI.DrawTexture(new Rect(p.x - r, p.y - r, r * 2f, r * 2f), _circleTex);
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

        _gazeViewport = beam;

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

        if (!debugShowArea)
        {
            return;
        }
        //line
        _line.SetPosition(0, start);
        _line.SetPosition(1, end);
    }

    private void HideVisuals()
    {
        _line.enabled = false;
    }

    /// <summary>
    /// This is the main method used for selecting the actual target
    /// - Selects the closes target to the center of the circle that ins'target already selected
    /// </summary>
    /// <returns></returns>
    public Transform GetTarget()
    {
        if (!_hasBeam) return null;

        Transform bestOther = null;
        float bestOtherDist = float.MaxValue;
        bool currentInRange = false;

        foreach (GameObject go in GameObject.FindGameObjectsWithTag(targetTag))
        {
            Transform target = ResolveAimPoint(go.transform);

            float distance = ScreenDistance(target.position);
            if (distance > gazeRadius) continue;          // behind camera or too far from the gaze

            if (target == _currentTarget)
            {
                currentInRange = true;
                continue;
            }

            if (distance < bestOtherDist)
            {
                bestOtherDist = distance;
                bestOther = target;
            }
        }

        if (bestOther != null)
        {
            _currentTarget = bestOther;
            return _currentTarget;
        }

        return currentInRange ? _currentTarget : null;
    }

    /// <summary>
    /// Measure how far apart are 2 point:
    /// - where player is looking
    /// - where a world object appears on screen (2d)
    /// </summary>
    /// <param name="worldPos"></param>
    /// <returns></returns>
    private float ScreenDistance(Vector3 worldPos)
    {
        Vector3 vp = _cam.WorldToViewportPoint(worldPos);
        if (vp.z <= 0f) return float.MaxValue;

        // Viewport x and y are both 0..1, so correct for aspect ratio to get a round circle
        float dx = (vp.x - _gazeViewport.x) * _cam.aspect;
        float dy = vp.y - _gazeViewport.y;
        return Mathf.Sqrt(dx * dx + dy * dy);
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

    /// <summary>
    /// Used to toggle the debug showing what area is used for targetting
    /// </summary>
    public void ToggleDebug()
    {
        debugShowArea = !debugShowArea;
    }

    /// <summary>
    /// Used for adjusting how large the selection area of the gaze is
    /// </summary>
    /// <param name="bigger">
    /// if true, makes it bigger, if false makes it smaller
    /// </param>
    public void AdjustArea(bool bigger)
    {
        if (bigger)
        {
            gazeRadius += adjustTick;
        }
        else
        {
            gazeRadius -= adjustTick;
        }
    }
}
