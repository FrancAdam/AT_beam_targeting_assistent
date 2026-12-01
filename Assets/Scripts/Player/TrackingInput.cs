using System.Runtime.CompilerServices;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class TrackingInput : MonoBehaviour
{
    [SerializeField] private CameraTargetTracker _camTracker;
    [SerializeField] private EyeBeam _eyeBeam;

    public InputActionAsset InputActions;

    private InputAction _toggleTargeting;
    private InputAction _switchTarget;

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
        _toggleTargeting = InputSystem.actions.FindAction("ToggleTargetting"); // might need to be "Player/ToggleTargetting"
        _switchTarget = InputSystem.actions.FindAction("SwitchTarget");
    }

    // Update is called once per frame
    void Update()
    {
        if (_toggleTargeting.WasPressedThisFrame())
        {
            _camTracker.ToggleTracking();
        }

        if (_switchTarget.WasPressedThisFrame())
        {
            if (!_camTracker.GetTrackingStatus()) // should stop from selecting targets when tracking is off
            {
                return;
            }
            // Call getTarget() on EyeBeam
            Transform target = _eyeBeam.GetTarget();
            if (target == null)
            {
                Debug.Log("INFO: No target found");
                return;
            }
            _camTracker.SetTarget(target);
        }
    }
}
