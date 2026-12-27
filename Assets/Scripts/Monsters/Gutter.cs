using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Gutter, the climber. Hold grip and its palms stick to anything, even ceilings. Survivors don't look up, so they don't
/// notice it there. Letting go of a ceiling is a fast, silent drop that catches anyone close to where it lands.
/// On open floor it is slow and clumsy.
/// </summary>
[DefaultExecutionOrder(110)]
public class Gutter : Monster
{
    [Tooltip("How far each push carries it on a floor. Under 1 is clumsy.")] public float floorStride = 0.4f;
    [Tooltip("Head height above the floor from which survivors stop noticing it.")] public float unseenHeight = 2f;
    [Tooltip("How much faster it falls after letting go of a ceiling.")] public float dropPull = 2.2f;
    public float landingReach = 1f;
    public float landingTime = 0.3f;

    public bool Hanging { get; private set; }
    public bool Dropping { get; private set; }

    public override string Title => "GUTTER";
    public override string Help => "hold grip to stick to walls and ceilings\nhang above someone, then let go";
    public override bool Unseen => height > unseenHeight;
    public override float ExtraReach => landing > 0f ? landingReach : 0f;

    float height, landing, normalGravity;
    bool heldLeft, heldRight;
    AudioClip pat, splat;

    protected override void Awake()
    {
        base.Awake();
        pat = Synth.Make("Pat", 0.09f, t => (Mathf.PerlinNoise(t * 1500f, 3f) - 0.5f) * 1.6f * Mathf.Exp(-t * 60f));
        splat = Synth.Make("Splat", 0.3f, t => (Mathf.PerlinNoise(t * 500f, 7f) - 0.5f) * 2f * Mathf.Exp(-t * 14f) + Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.6f * Mathf.Exp(-t * 18f));
    }

    void Update() => Tick(Time.deltaTime);

    protected override void Changed(bool on)
    {
        if (on) normalGravity = body.gravity;
        body.gravity = normalGravity;
        body.gripAnything = on;
        body.stride = on ? floorStride : 1f;
        Hanging = Dropping = heldLeft = heldRight = false;
        height = landing = 0f;
    }

    /// <summary>One frame of monster rules, after the body has moved. Public for tests.</summary>
    public void Tick(float dt)
    {
        if (!Active || dt <= 0f) return;
        landing -= dt;

        Pat(body.left, ref heldLeft, XRNode.LeftHand);
        Pat(body.right, ref heldRight, XRNode.RightHand);
        bool touching = body.left.touching || body.right.touching;

        height = Physics.SphereCast(body.head.position, 0.1f, Vector3.down, out RaycastHit floor, 30f, body.world, QueryTriggerInteraction.Ignore) ? floor.distance : 30f;

        if (Hanging && !touching)
        {
            Dropping = true;
            body.gravity = normalGravity * dropPull;
        }
        else if (Dropping && (body.Grounded || touching))
        {
            Dropping = false;
            body.gravity = normalGravity;
            if (body.Grounded)
            {
                landing = landingTime;
                Play(splat, 0.8f, 1f);
                Buzz(XRNode.LeftHand, 0.9f, 0.15f);
                Buzz(XRNode.RightHand, 0.9f, 0.15f);
            }
        }
        Hanging = OnCeiling(body.left) || OnCeiling(body.right);

        if (look)
        {
            Vector3 normal = (body.left.touching ? body.left.normal : Vector3.zero) + (body.right.touching ? body.right.normal : Vector3.zero);
            if (!touching && body.Grounded) normal = Vector3.up;
            if (normal.sqrMagnitude > 0.1f) look.surface = Vector3.Slerp(look.surface, normal.normalized, 1f - Mathf.Exp(-dt * 8f));
        }
    }

    static bool OnCeiling(ArmLocomotion.Hand hand) => hand.touching && hand.gripHeld && hand.normal.y < -0.5f;

    void Pat(ArmLocomotion.Hand hand, ref bool held, XRNode node)
    {
        bool now = hand.touching && hand.gripHeld;
        if (now && !held)
        {
            Play(pat, 0.5f, 0.9f + 0.2f * Mathf.PerlinNoise(Time.time, 0f));
            Buzz(node, 0.35f, 0.04f);
        }
        held = now;
    }
}
