using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

/// <summary>
/// Tonne, the heavy. Tall, slow, and too heavy to jump or climb. Everyone hears it coming. Raise both fists over your
/// head, then bring them down together: the slam knocks over everyone near on the floor and breaks weak walls.
/// </summary>
[DefaultExecutionOrder(110)]
public class Tonne : Monster
{
    [Tooltip("How far each push carries it. Under 1 is heavy.")] public float heavyStride = 0.5f;
    [Tooltip("From the eyes to the bottom of the body. Longer than a player's, so it looks down on them.")] public float height = 0.75f;

    [Header("Slam")]
    [Tooltip("Seconds both fists must be over the head.")] public float raiseTime = 0.25f;
    [Tooltip("Seconds to bring the fists down once they leave the top.")] public float swingTime = 0.6f;
    [Tooltip("The fists must land this close together, in seconds.")] public float together = 0.2f;
    public float slamRadius = 5f;
    public float wallReach = 1.5f;
    public float knockTime = 2.2f;
    public float cooldown = 2.5f;

    public bool Raised { get; private set; }
    public float Cooling { get; private set; }
    public int Slams { get; private set; }

    public override string Title => "TONNE";
    public override string Help => "raise both fists over your head, then slam the floor\nslam pink walls to break them";
    public override float Loudness => 1.7f;

    /// <summary>Where the fists hit, and the floor under them.</summary>
    public event System.Action<Vector3, Vector3> Slammed;

    float raise, swing, landedLeft, landedRight, offLeft, offRight, normalLength;
    AudioClip step, ready, boom;

    protected override void Awake()
    {
        base.Awake();
        step = Make("Heavy Step", 0.35f, t => Mathf.Sin(2f * Mathf.PI * (38f * t + 2.5f * (1f - Mathf.Exp(-t * 30f)))) * Mathf.Exp(-t * 11f) + (Mathf.PerlinNoise(t * 400f, 5f) - 0.5f) * 0.5f * Mathf.Exp(-t * 25f));
        ready = Make("Grind", 0.5f, t => (Mathf.PerlinNoise(t * 600f, 2f) - 0.5f) * 2.4f * Mathf.PerlinNoise(t * 45f, 6f) * Mathf.Sin(Mathf.PI * t / 0.5f));
        boom = Make("Slam", 0.9f, t => Mathf.Sin(2f * Mathf.PI * (30f * t + 4f * (1f - Mathf.Exp(-t * 18f)))) * 1.2f * Mathf.Exp(-t * 5f) + (Mathf.PerlinNoise(t * 700f, 9f) - 0.5f) * 1.4f * Mathf.Exp(-t * 9f));
    }

    void Update()
    {
        Tick(Time.deltaTime);
        if (Active && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame && Cooling <= 0f) Slam();
    }

    protected override void Changed(bool on)
    {
        if (on)
        {
            normalLength = body.bodyLength;
            body.bodyLength = height;
            // Stand up first, or the longer body would start inside the floor and fall through it.
            Vector3 head = body.head.position;
            if (Physics.SphereCast(head, 0.1f, Vector3.down, out RaycastHit floor, height, body.world, QueryTriggerInteraction.Ignore))
                body.Teleport(head + Vector3.up * Mathf.Max(0f, height + 0.02f - floor.distance - 0.1f));
        }
        else body.bodyLength = normalLength;
        body.stride = on ? heavyStride : 1f;
        body.heavy = on;
        if (look) look.power = look.jolt = 0f;
        Raised = false;
        raise = swing = Cooling = offLeft = offRight = 0f;
        landedLeft = landedRight = 99f;
    }

    /// <summary>One frame of monster rules, after the body has moved. Public for tests.</summary>
    public void Tick(float dt)
    {
        if (!Active || dt <= 0f) return;
        Cooling = Mathf.Max(0f, Cooling - dt);
        Land(body.left, ref landedLeft, ref offLeft, dt, XRNode.LeftHand);
        Land(body.right, ref landedRight, ref offRight, dt, XRNode.RightHand);
        WatchForSlam(dt);
        if (!look) return;
        look.power = Mathf.MoveTowards(look.power, Raised ? 1f : 0f, dt * 5f);
        look.jolt = Mathf.MoveTowards(look.jolt, 0f, dt * 2f);
    }

    void Land(ArmLocomotion.Hand hand, ref float since, ref float off, float dt, XRNode node)
    {
        since += dt;
        if (!hand.touching) { off += dt; return; }
        // A fist counts only if it was really lifted first, so a shaky hold isn't a drum roll.
        if (off > 0.08f && hand.normal.y > -0.5f)
        {
            since = 0f;
            if (hand.normal.y > 0.6f)
            {
                Play(step, 0.75f, 0.9f + 0.2f * Mathf.PerlinNoise(Time.time, 0f));
                Buzz(node, 0.6f, 0.09f);
                Shockwave.Show(hand.position, 0.7f, 0.25f);
            }
        }
        off = 0f;
    }

    void WatchForSlam(float dt)
    {
        // The real hands, not the long arms, so it works the same under a low ceiling.
        float top = body.head.position.y + 0.05f;
        bool up = body.left.tracked.position.y > top && body.right.tracked.position.y > top;
        if (up && Cooling <= 0f)
        {
            raise += dt;
            if (raise < raiseTime) return;
            if (!Raised)
            {
                Play(ready, 0.7f, 1f);
                Buzz(XRNode.LeftHand, 0.5f, 0.15f);
                Buzz(XRNode.RightHand, 0.5f, 0.15f);
            }
            Raised = true;
            swing = 0f;
            return;
        }
        raise = 0f;
        if (!Raised) return;
        swing += dt;
        // Both landed since the swing began, and close enough together
        if (landedLeft <= swing && landedRight <= swing && Mathf.Abs(landedLeft - landedRight) <= together) Slam();
        else if (swing > swingTime) Raised = false;
    }

    /// <summary>Hits whatever is under or in front of the fists.</summary>
    public void Slam()
    {
        Vector3 at = (body.left.position + body.right.position) * 0.5f;
        Raised = false;
        Cooling = cooldown;
        Slams++;
        if (look) look.jolt = 1f;
        Play(boom, 1f, 1f);
        Buzz(XRNode.LeftHand, 1f, 0.35f);
        Buzz(XRNode.RightHand, 1f, 0.35f);

        Vector3 ground = Physics.Raycast(at + Vector3.up * 0.1f, Vector3.down, out RaycastHit floor, 3f, body.world, QueryTriggerInteraction.Ignore) ? floor.point : at;
        Shockwave.Show(ground, slamRadius, 0.45f);
        foreach (Runner runner in Runner.All) if (Hits(ground, runner.transform.position)) runner.Knock(knockTime);
        if (!NetMatch.IsGuest) BreakWalls(at);
        Slammed?.Invoke(at, ground);
    }

    /// <summary>Would a slam on this spot knock over someone standing there? The shock runs along the floor, so anyone up high is safe.</summary>
    public bool Hits(Vector3 ground, Vector3 feet)
    {
        Vector3 gap = feet - ground;
        return Mathf.Abs(gap.y) < 0.6f && new Vector2(gap.x, gap.z).magnitude < slamRadius;
    }

    public void BreakWalls(Vector3 at)
    {
        foreach (WeakWall wall in WeakWall.All)
            if (wall.Distance(at) < wallReach) wall.Break(at);
    }
}
