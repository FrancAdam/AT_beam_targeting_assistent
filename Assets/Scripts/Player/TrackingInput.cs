using System.Runtime.CompilerServices;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class TrackingInput : MonoBehaviour
{
    [SerializeField] private CameraTargetTracker _camTracker;
    [SerializeField] private EyeBeam _eyeBeam;

    public InputActionAsset InputActions;

    private InputAction _deselectTarget;
    private InputAction _switchTarget;
    private InputAction _debugToggle;
    private InputAction _increaseArea;
    private InputAction _decreaseArea;

    private void OnEnable()
    {
        InputActions.FindActionMap("Player").Enable(); 
    }

    private void OnDisable()
    {
        InputActions.FindActionMap("Player").Disable();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        _deselectTarget = InputSystem.actions.FindAction("DeselectTarget"); // might need to be "Player/DeselectTarget"
        _switchTarget = InputSystem.actions.FindAction("SwitchTarget");
        _debugToggle = InputSystem.actions.FindAction("DebugToggle");
        _increaseArea = InputSystem.actions.FindAction("IncreaseArea");
        _decreaseArea = InputSystem.actions.FindAction("DecreaseArea");
    }

    // Update is called once per frame
    void Update()
    {
        if (_deselectTarget.WasPressedThisFrame())
        {
            _camTracker.DeselectTarget();
        }

        if (_switchTarget.WasPressedThisFrame())
        {
            if (!_camTracker.GetTrackingStatus()) // should stop from selecting targets when tracking is off
            {
                return;
            }
            // Get target and return if no target found
            Transform target = _eyeBeam.GetTarget();
            if (target == null)
            {
                Debug.Log("INFO: No target found");
                return;
            }
            _camTracker.SetTarget(target);
        }

        if (_debugToggle.WasPressedThisFrame())
        {
            _eyeBeam.ToggleDebug();
        }

        if (_increaseArea.WasPressedThisFrame())
        {
            _eyeBeam.AdjustArea(true);
        }
        if (_decreaseArea.WasPressedThisFrame())
        {
            _eyeBeam.AdjustArea(false);
        }
    }
}
