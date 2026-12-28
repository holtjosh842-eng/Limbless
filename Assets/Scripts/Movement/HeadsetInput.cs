using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

/// <summary>Reads the headset and controllers: poses the head and hands, snap turns, and passes on the grip buttons.</summary>
[DefaultExecutionOrder(50)]
public class HeadsetInput : MonoBehaviour
{
    public ArmLocomotion body;
    public float snapDegrees = 30f;

    InputAction turn, gripLeft, gripRight;
    bool turned;

    void Awake()
    {
        Track(body.head, "<XRHMD>/centerEyePosition", "<XRHMD>/centerEyeRotation", "<XRHMD>/trackingState");
        // Hands sit where the controller is, but turn the way it points. Its own turn follows the handle, which bends the wrists back.
        Track(body.left.tracked, "<XRController>{LeftHand}/devicePosition", "<XRController>{LeftHand}/pointerRotation", "<XRController>{LeftHand}/trackingState");
        Track(body.right.tracked, "<XRController>{RightHand}/devicePosition", "<XRController>{RightHand}/pointerRotation", "<XRController>{RightHand}/trackingState");
        turn = new InputAction("Turn", InputActionType.Value, "<XRController>{RightHand}/{Primary2DAxis}");
        gripLeft = new InputAction("Grip Left", InputActionType.Button, "<XRController>{LeftHand}/{GripButton}");
        gripRight = new InputAction("Grip Right", InputActionType.Button, "<XRController>{RightHand}/{GripButton}");
    }

    static void Track(Transform target, string position, string rotation, string state)
    {
        // Added switched off, so it only starts once its actions are set.
        target.gameObject.SetActive(false);
        var driver = target.gameObject.AddComponent<TrackedPoseDriver>();
        driver.positionInput = new InputActionProperty(new InputAction("Position", InputActionType.Value, position));
        driver.rotationInput = new InputActionProperty(new InputAction("Rotation", InputActionType.Value, rotation));
        driver.trackingStateInput = new InputActionProperty(new InputAction("State", InputActionType.Value, state));
        target.gameObject.SetActive(true);
    }

    void OnEnable() { turn.Enable(); gripLeft.Enable(); gripRight.Enable(); }

    void OnDisable() { turn.Disable(); gripLeft.Disable(); gripRight.Disable(); }

    void Update()
    {
        if (!HeadsetOn) return;
        body.left.gripHeld = gripLeft.IsPressed();
        body.right.gripHeld = gripRight.IsPressed();

        float x = turn.ReadValue<Vector2>().x;
        if (!turned && Mathf.Abs(x) > 0.7f)
        {
            turned = true;
            body.Turn(Mathf.Sign(x) * snapDegrees);
        }
        else if (Mathf.Abs(x) < 0.4f) turned = false;
    }

    public static bool HeadsetOn => InputSystem.GetDevice<XRHMD>() != null;
}
