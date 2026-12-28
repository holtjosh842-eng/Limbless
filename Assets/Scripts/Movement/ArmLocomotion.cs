using System;
using UnityEngine;

/// <summary>
/// Moves the player with their arms. A hand that touches something stays where it is and the body moves instead.
/// Letting go while moving fast throws you. Goes on the rig root; head and hands are children posed by the headset
/// (or by <see cref="DesktopArms"/>). Uses its own sweeps instead of a Rigidbody, so it runs once per rendered frame
/// and doesn't judder in the headset.
/// </summary>
[DefaultExecutionOrder(100)]
public class ArmLocomotion : MonoBehaviour
{
    [Serializable]
    public class Hand
    {
        [Tooltip("Where the real hand is (posed by the controller).")] public Transform tracked;
        [Tooltip("The hand players see. Stops at surfaces.")] public Transform visual;
        [NonSerialized] public bool gripHeld;
        [NonSerialized] public bool touching;
        [NonSerialized] public Vector3 position;
        [NonSerialized] public Vector3 normal;
        [NonSerialized] public MoveSurface surface;
    }

    public Transform head;
    public Hand left = new Hand();
    public Hand right = new Hand();
    public LayerMask world = 1;

    [Header("Arms")]
    public float handRadius = 0.06f;
    [Tooltip("How much longer the arms are than the player's own. Also makes each push carry you further.")] public float armScale = 1.15f;
    public float maxArmLength = 1.4f;
    [Tooltip("How much a hand may lift while dragging and still hold. Higher is stickier.")] public float holdAngle = 0.12f;

    [Header("Body")]
    public float bodyRadius = 0.18f;
    [Tooltip("From the eyes to the bottom of the body. Shorter than a real person, so the hands can reach the floor.")]
    public float bodyLength = 0.5f;

    [Header("Jumping")]
    public float gravity = 9.81f;
    public float jumpMultiplier = 1.4f;
    public float maxJumpSpeed = 9f;
    [Tooltip("Seconds of movement averaged when you let go.")] public float throwWindow = 0.08f;
    public float groundFriction = 5f;

    /// <summary>Stretches each push along the floor. 1 is normal. Monsters use it to build up speed.</summary>
    [NonSerialized] public float stride = 1f;

    /// <summary>Lets the grip button hold on to every surface, not only climbing holds.</summary>
    [NonSerialized] public bool gripAnything;

    /// <summary>Too heavy to jump or to hold on to anything.</summary>
    [NonSerialized] public bool heavy;

    public Vector3 Velocity { get; private set; }
    public bool Grounded { get; private set; }

    [Tooltip("How close a sticky palm has to be to catch a surface.")] public float stickyReach = 0.05f;

    const float Skin = 0.005f;
    readonly Collider[] close = new Collider[8];
    readonly Vector3[] moves = new Vector3[32];
    readonly float[] times = new float[32];
    int sample;
    bool started, wasTouching;
    Vector3 lastHead;
    float surfaceJump = 1f;
    float handsOff;

    void OnEnable() => started = false;

    void Update() => Step(Time.deltaTime);

    /// <summary>One frame of movement. Public so tests can run it without a headset.</summary>
    public void Step(float dt)
    {
        if (dt <= 0f || head == null || left.tracked == null || right.tracked == null) return;
        dt = Mathf.Min(dt, 0.05f);
        if (!started) Restart();

        handsOff -= dt;
        bool holdL = false, holdR = false;
        Vector3 pushL = Vector3.zero, pushR = Vector3.zero;
        if (handsOff <= 0f)
        {
            pushL = Reach(left, out holdL);
            pushR = Reach(right, out holdR);
        }
        bool touching = holdL || holdR;

        Vector3 move;
        if (touching)
        {
            move = holdL && holdR ? (pushL + pushR) * 0.5f : pushL + pushR;
            bool onFloor = (!holdL || left.normal.y > 0.6f) && (!holdR || right.normal.y > 0.6f);
            if (stride != 1f && onFloor)
            {
                // The body goes further (or less far) than the hand pushed, so the hand skims along the floor by the difference.
                Vector3 extra = new Vector3(move.x, 0f, move.z) * (stride - 1f);
                move += extra;
                if (holdL) left.position = SweepHand(left.position, extra, out _, out _);
                if (holdR) right.position = SweepHand(right.position, extra, out _, out _);
            }
            surfaceJump = Mathf.Max(holdL && left.surface ? left.surface.jump : holdL ? 1f : 0f,
                                    holdR && right.surface ? right.surface.jump : holdR ? 1f : 0f);
        }
        else
        {
            if (wasTouching)
            {
                Velocity = Vector3.ClampMagnitude(AverageVelocity() * (jumpMultiplier * surfaceJump), maxJumpSpeed);
                if (heavy && Velocity.y > 0f) Velocity = new Vector3(Velocity.x, 0f, Velocity.z);
            }
            Velocity += Vector3.down * (gravity * dt);
            move = Velocity * dt;
        }

        // The head may also have moved because the player leaned. Sweep the whole change, so walls stop both.
        Vector3 headNow = head.position;
        Vector3 before = transform.position;
        Vector3 newHead = SweepBody(lastHead, headNow + move - lastHead);
        transform.position += newHead - headNow;
        lastHead = newHead;
        // At high frame rates the body can float a hair above the floor between sweeps, so feel for it too.
        if (!Grounded && Velocity.y <= 0f)
            Grounded = Physics.SphereCast(newHead, bodyRadius, Vector3.down, out RaycastHit floor,
                Mathf.Max(0f, bodyLength - bodyRadius) + Skin * 4f, world, QueryTriggerInteraction.Ignore) && floor.normal.y > 0.6f;

        // Remember how far the body really went, for the throw when the hands let go.
        sample = (sample + 1) % moves.Length;
        moves[sample] = touching ? transform.position - before : Vector3.zero;
        times[sample] = touching ? dt : 0f;

        if (touching) Velocity = Vector3.zero;
        else if (Grounded)
        {
            float keep = Mathf.Exp(-groundFriction * dt);
            Velocity = new Vector3(Velocity.x * keep, Velocity.y, Velocity.z * keep);
        }
        wasTouching = touching;

        Settle(left, holdL);
        Settle(right, holdR);
    }

    /// <summary>Throws the body. The hands can't catch hold of anything for a moment, so they don't stop it.</summary>
    public void Launch(Vector3 velocity, float handsOffSeconds = 0.3f)
    {
        Velocity = velocity;
        handsOff = handsOffSeconds;
        wasTouching = false;
        Grounded = false;
        left.touching = right.touching = false;
        Array.Clear(times, 0, times.Length);
    }

    /// <summary>Turns the player around their own head.</summary>
    public void Turn(float degrees)
    {
        if (!started) Restart();
        Vector3 pivot = head.position;
        transform.RotateAround(pivot, Vector3.up, degrees);
        Quaternion turn = Quaternion.AngleAxis(degrees, Vector3.up);
        Velocity = turn * Velocity;
        for (int i = 0; i < moves.Length; i++) moves[i] = turn * moves[i];
        lastHead = head.position;
        Restart(left);
        Restart(right);
    }

    /// <summary>Puts the player's head at a point and stops all movement.</summary>
    public void Teleport(Vector3 headPosition)
    {
        transform.position += headPosition - head.position;
        Restart();
    }

    /// <summary>Moves the player along with something they are standing on.</summary>
    public void Carry(Vector3 by)
    {
        if (!started) Restart();
        transform.position += by;
        lastHead += by;
        foreach (Hand hand in new[] { left, right })
        {
            hand.position += by;
            if (hand.visual) hand.visual.position = hand.position;
        }
    }

    void Restart()
    {
        started = true;
        wasTouching = false;
        Velocity = Vector3.zero;
        Array.Clear(times, 0, times.Length);
        lastHead = head.position;
        Restart(left);
        Restart(right);
    }

    void Restart(Hand hand)
    {
        hand.touching = false;
        // Start at the head, which is never inside a wall, and reach out from there.
        hand.position = SweepHand(head.position, Target(hand) - head.position, out _, out _);
        if (hand.visual) hand.visual.position = hand.position;
    }

    Vector3 Target(Hand hand)
    {
        Vector3 fromHead = (hand.tracked.position - head.position) * armScale;
        return head.position + Vector3.ClampMagnitude(fromHead, maxArmLength);
    }

    /// <summary>Works out whether a hand is holding on, and how far the body must move so the hand can stay put.</summary>
    Vector3 Reach(Hand hand, out bool holding)
    {
        Vector3 target = Target(hand);
        Vector3 delta = target - hand.position;
        holding = false;

        if (hand.touching && StillThere(hand))
        {
            float away = Vector3.Dot(delta, hand.normal);
            float along = (delta - hand.normal * away).magnitude;
            bool climbing = hand.gripHeld && !heavy && (gripAnything || (hand.surface && hand.surface.grabbable));
            if (climbing || away <= along * holdAngle + 0.0005f)
            {
                holding = true;
                float slip = hand.surface && !climbing ? hand.surface.slip : 0f;
                if (slip > 0f)
                {
                    Vector3 slide = Vector3.ProjectOnPlane(delta, hand.normal) * slip;
                    hand.position = SweepHand(hand.position, slide, out _, out _);
                }
                return hand.position - target;
            }
        }

        Vector3 end = SweepHand(hand.position, delta, out bool hit, out RaycastHit info);
        hand.position = end;
        if (!hit)
        {
            holding = gripAnything && hand.gripHeld && Near(hand);
            return Vector3.zero;
        }

        holding = true;
        hand.normal = info.normal;
        hand.surface = info.collider.GetComponentInParent<MoveSurface>();
        return end - target;
    }

    /// <summary>Sticky palms: a gripping hand catches a surface it is almost touching.</summary>
    bool Near(Hand hand)
    {
        int count = Physics.OverlapSphereNonAlloc(hand.position, handRadius + stickyReach, close, world, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            // ClosestPoint can't be used on detailed meshes.
            if (close[i] is MeshCollider mesh && !mesh.convex) continue;
            Vector3 out_ = hand.position - close[i].ClosestPoint(hand.position);
            if (out_.sqrMagnitude < 1e-8f) continue;
            hand.normal = out_.normalized;
            hand.surface = close[i].GetComponentInParent<MoveSurface>();
            return true;
        }
        return false;
    }

    bool StillThere(Hand hand) =>
        Physics.Raycast(hand.position, -hand.normal, handRadius + stickyReach + 0.02f, world, QueryTriggerInteraction.Ignore);

    /// <summary>After the body has moved, puts free hands back on the real hand.</summary>
    void Settle(Hand hand, bool holding)
    {
        hand.touching = holding;
        Vector3 target = Target(hand);
        if (!holding) hand.position = SweepHand(hand.position, target - hand.position, out _, out _);

        // A hand left behind a corner lets go once it is too far away.
        if ((hand.position - target).sqrMagnitude > 0.5f * 0.5f) Restart(hand);

        if (hand.visual)
        {
            hand.visual.position = hand.position;
            hand.visual.rotation = hand.tracked.rotation;
        }
    }

    Vector3 SweepHand(Vector3 from, Vector3 delta, out bool hit, out RaycastHit info)
    {
        float distance = delta.magnitude;
        info = default;
        hit = distance > 1e-6f && Physics.SphereCast(from, handRadius, delta / distance, out info, distance + Skin, world, QueryTriggerInteraction.Ignore);
        if (!hit) return from + delta;
        return from + delta / distance * Mathf.Max(0f, info.distance - Skin);
    }

    /// <summary>Moves the body, sliding along anything it hits. Returns where the head ends up.</summary>
    Vector3 SweepBody(Vector3 from, Vector3 delta)
    {
        Vector3 to = Slide(from, delta);
        // Wedged in a tight corner, a body can end up just inside something. Sweeps ignore whatever they start inside,
        // so without this it would then pass straight through.
        if ((to - from).sqrMagnitude < 1e-12f || !Inside(to) || Inside(from)) return to;
        Velocity *= 0.5f;
        return from;
    }

    bool Inside(Vector3 head) => Physics.CheckCapsule(head, head + Vector3.down * Mathf.Max(0f, bodyLength - bodyRadius), bodyRadius - 0.004f, world, QueryTriggerInteraction.Ignore);

    Vector3 Slide(Vector3 from, Vector3 delta)
    {
        Grounded = false;
        Vector3 down = Vector3.down * Mathf.Max(0f, bodyLength - bodyRadius);
        for (int i = 0; i < 4; i++)
        {
            float distance = delta.magnitude;
            if (distance < 1e-6f) break;
            Vector3 dir = delta / distance;
            if (!Physics.CapsuleCast(from, from + down, bodyRadius, dir, out RaycastHit hit, distance + Skin, world, QueryTriggerInteraction.Ignore))
                return from + delta;

            float free = Mathf.Max(0f, hit.distance - Skin);
            from += dir * free;
            delta = Vector3.ProjectOnPlane(dir * (distance - free), hit.normal);
            // Tiny push off the surface, so the next sweep doesn't start inside it.
            from += hit.normal * 0.0005f;
            if (hit.normal.y > 0.6f) Grounded = true;
            float into = Vector3.Dot(Velocity, hit.normal);
            if (into < 0f) Velocity -= hit.normal * into;
        }
        return from;
    }

    Vector3 AverageVelocity()
    {
        Vector3 total = Vector3.zero;
        float time = 0f;
        for (int i = 0; i < moves.Length && time < throwWindow; i++)
        {
            int k = (sample - i + moves.Length) % moves.Length;
            if (times[k] <= 0f) break;
            total += moves[k];
            time += times[k];
        }
        return time > 0f ? total / time : Vector3.zero;
    }
}
