using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// For testing without a headset. Moves the pretend hands the way a player would, so the real arm movement does the rest.
/// W/S run, mouse looks, Space jumps, hold left mouse to grip. Switches itself off when a headset is on.
/// </summary>
[DefaultExecutionOrder(40)]
public class DesktopArms : MonoBehaviour
{
    public ArmLocomotion body;
    public float strokesPerSecond = 1.6f;
    public float strokeLength = 0.4f;

    float pitch, phase, jump = 1f;

    void Update()
    {
        if (HeadsetInput.HeadsetOn) return;
        var keys = Keyboard.current;
        var mouse = Mouse.current;
        if (keys == null || mouse == null) return;

        if (mouse.rightButton.isPressed)
        {
            Vector2 look = mouse.delta.ReadValue() * 0.12f;
            pitch = Mathf.Clamp(pitch - look.y, -80f, 80f);
            body.Turn(look.x);
        }
        if (keys.qKey.wasPressedThisFrame) body.Turn(-30f);
        if (keys.eKey.wasPressedThisFrame) body.Turn(30f);
        if (keys.spaceKey.wasPressedThisFrame && jump >= 1f) jump = 0f;

        bool grip = mouse.leftButton.isPressed;
        body.left.gripHeld = grip;
        body.right.gripHeld = grip;
        float run = (keys.wKey.isPressed ? 1f : 0f) - (keys.sKey.isPressed ? 1f : 0f);
        Pose(run, Time.deltaTime);
    }

    /// <summary>Starts a two-handed jump.</summary>
    public void StartJump() => jump = 0f;

    /// <summary>Puts the hands where they'd be this frame. run: 1 forwards, -1 backwards, 0 resting.</summary>
    public void Pose(float run, float dt)
    {
        body.head.localPosition = Vector3.zero;
        body.head.localRotation = Quaternion.Euler(pitch, 0f, 0f);

        if (jump < 1f)
        {
            // Both hands go down in front, then sweep down and back hard.
            jump = Mathf.Min(1f, jump + dt / 0.3f);
            float t = jump < 0.5f ? 0f : (jump - 0.5f) * 2f;
            var at = new Vector3(0f, Mathf.Lerp(-0.42f, -0.95f, t), Mathf.Lerp(0.3f, 0f, t));
            Set(body.left, at + Vector3.left * 0.25f);
            Set(body.right, at + Vector3.right * 0.25f);
            return;
        }

        if (Mathf.Approximately(run, 0f))
        {
            phase = 0f;
            Set(body.left, new Vector3(-0.25f, -0.3f, 0.25f));
            Set(body.right, new Vector3(0.25f, -0.3f, 0.25f));
            return;
        }

        phase += dt * strokesPerSecond * run;
        Set(body.left, Stroke(phase, -0.25f));
        Set(body.right, Stroke(phase + 0.5f, 0.25f));
    }

    // Half the time the hand pushes back along the floor, the other half it swings forward in the air.
    Vector3 Stroke(float at, float side)
    {
        float angle = at * Mathf.PI * 2f;
        float forward = Mathf.Cos(angle) * strokeLength;
        float height = -0.5f - Mathf.Sin(angle) * 0.12f;
        return new Vector3(side, height, forward);
    }

    static void Set(ArmLocomotion.Hand hand, Vector3 local)
    {
        hand.tracked.localPosition = local;
        hand.tracked.localRotation = Quaternion.identity;
    }
}
