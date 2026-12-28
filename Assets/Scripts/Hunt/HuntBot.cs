using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The computer's Lope, for playing alone. It prowls, goes towards noises, chases whoever it sees, and pounces after a
/// warning sound. It is a little slower than a player, so running and climbing both work.
/// </summary>
[DefaultExecutionOrder(107)]
public class HuntBot : MonoBehaviour
{
    public Hunt hunt;
    public Transform head, left, right;
    public RodBody look;
    public float prowlSpeed = 2.3f, chaseSpeed = 4.3f, sight = 14f, hearing = 12f, catchDistance = 0.85f;
    [Tooltip("Seconds of warning before a pounce, and the rest after one.")] public float warning = 0.65f, rest = 2f;
    [Tooltip("Seconds it stands over someone it caught, so the others can get away.")] public float gloat = 4f;
    [Tooltip("Extra chase speed once every core is in, and for each time in a row you got away.")] public float angrier = 0.3f, learns = 0.15f;
    [Tooltip("How far ahead of a running survivor it aims: 0 is where they are, 1 is exactly where they will be.")] public float lead = 0.65f;

    /// <summary>Times you escaped lately. It gets faster each time, and slows down again when it catches you.</summary>
    [System.NonSerialized] public int escapes;
    [Tooltip("How fast it goes when it has a long way to walk.")] public float travelSpeed = 3.4f;
    float Chase => chaseSpeed + angrier * hunt.State.Placed / Mathf.Max(1f, hunt.State.needed) + learns * escapes;
    Vector3 preyAt, preySpeed;

    readonly Walker walker = new Walker();
    readonly List<int> prey = new List<int>();
    Vector3 feet, facing = Vector3.forward, goal, leapFrom, leapTo;
    float stride, forget, warn = -1f, leap = -1f, tired, idle, growl;
    int target = -1, steps;
    AudioSource voice;
    AudioClip thud, ready, whoosh, breath;

    public bool Chasing => target >= 0;

    void Awake()
    {
        voice = head.gameObject.AddComponent<AudioSource>();
        voice.spatialBlend = 1f;
        voice.minDistance = 2f;
        voice.maxDistance = 30f;
        thud = Synth.Make("Bot Step", 0.16f, t => Mathf.Sin(2f * Mathf.PI * 60f * t) * Mathf.Exp(-t * 24f));
        ready = Synth.Make("Bot Ready", 0.7f, t => Mathf.Sin(2f * Mathf.PI * (160f + 420f * t) * t) * 0.6f * Mathf.Min(1f, t * 6f));
        whoosh = Synth.Make("Bot Leap", 0.5f, t => (Mathf.PerlinNoise(t * 900f, 0f) - 0.5f) * 1.2f * Mathf.Sin(Mathf.PI * t / 0.5f));
        breath = Synth.Make("Bot Growl", 1.1f, t => (Mathf.Sin(2f * Mathf.PI * (74f * t + 0.8f * Mathf.Sin(t * 50f))) * 0.6f + (Mathf.PerlinNoise(t * 700f, 5f) - 0.5f) * 0.5f) * Mathf.Sin(Mathf.PI * t / 1.1f));
    }

    void OnEnable() => HandSounds.Tapped += Hear;
    void OnDisable() => HandSounds.Tapped -= Hear;

    public void Appear(Vector3 place)
    {
        feet = place - Vector3.up * 0.8f;
        Walker.Step(ref feet, Vector3.zero);
        goal = feet;
        target = -1;
        preySpeed = Vector3.zero;
        warn = leap = -1f;
        tired = 1f;
        victim = null;
        grabLeft = grabRight = null;
        head.position = feet + Vector3.up * 1f;
        left.position = right.position = head.position;
        gameObject.SetActive(true);
        look.gameObject.SetActive(true);
    }

    // The player's hands knocking on things. Louder carries further.
    void Hear(bool leftHand, int kind, float loud)
    {
        if (hunt.MyRole != Role.Survivor || target >= 0) return;
        float muffled = kind == (int)MoveSurface.Sound.Soft ? 0.3f : kind == (int)MoveSurface.Sound.Metal ? 1.4f : 1f;
        Vector3 at = hunt.HeadOf(hunt.MyId);
        if ((at - head.position).magnitude < hearing * loud * muffled) goal = at;
    }

    void Update()
    {
        if (!hunt.Playing) return;
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        tired -= dt;
        FindPrey();
        if (victim) TearApart(dt);
        else if (leap >= 0f) Leaping(dt);
        else if (warn >= 0f) Warning(dt);
        else Walk(dt);
        Animate(dt);
        if (victim) return; // busy
        foreach (int id in prey)
        {
            Vector3 gap = hunt.HeadOf(id) - head.position;
            if (new Vector2(gap.x, gap.z).magnitude > catchDistance || Mathf.Abs(gap.y + 0.22f) > 0.9f || !Clear(hunt.HeadOf(id))) continue;
            if (hunt.Caught(id)) Got(id);
            break;
        }
    }

    Remains victim;
    float torn;
    Vector3? grabLeft, grabRight;

    // Stands over the body, pulls both arms off, then the head
    void TearApart(float dt)
    {
        float was = torn;
        torn += dt;
        bool At(float when) => was < when && torn >= when;
        Vector3 chest = victim.PlaceOf(Remains.Chest), flat = Vector3.ProjectOnPlane(chest - feet, Vector3.up);
        if (flat.sqrMagnitude > 0.01f) facing = Vector3.Slerp(facing, flat.normalized, 1f - Mathf.Exp(-dt * 8f)).normalized;
        if (flat.magnitude > 0.75f && torn < 2f) Walker.Step(ref feet, flat.normalized * (2.5f * dt));
        Vector3 side = Vector3.Cross(Vector3.up, facing), front = feet + facing * 0.6f;
        float pull = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 1.7f, torn));
        // Whichever arm is on that side
        int nearLeft = Vector3.Dot(victim.PlaceOf(Remains.Left) - victim.PlaceOf(Remains.Right), side) < 0f ? Remains.Left : Remains.Right, nearRight = Remains.Left + Remains.Right - nearLeft;
        if (torn < 0.9f)
        {
            grabLeft = victim.PlaceOf(nearLeft);
            grabRight = victim.PlaceOf(nearRight);
        }
        else if (torn < 2.2f)
        {
            grabLeft = front + side * (-0.25f - 0.6f * pull) + Vector3.up * (0.4f + 0.5f * pull);
            grabRight = front + side * (0.25f + 0.6f * pull) + Vector3.up * (0.4f + 0.5f * pull);
        }
        else if (torn < 2.7f) grabLeft = grabRight = victim.PlaceOf(Remains.Head);
        else grabLeft = grabRight = front + Vector3.up * (0.4f + 0.9f * Mathf.InverseLerp(2.7f, 3.2f, torn));

        if (At(0.9f)) { holdsLeft = nearLeft; holdsRight = nearRight; victim.Hold(holdsLeft, left); victim.Hold(holdsRight, right); voice.PlayOneShot(ready); }
        if (At(1.55f)) victim.Rip(holdsLeft);
        if (At(1.7f)) victim.Rip(holdsRight);
        if (At(2.2f)) { victim.Release(holdsLeft, -side * 3f + Vector3.up * 2f); victim.Release(holdsRight, side * 3f + Vector3.up * 2f); }
        if (At(2.7f)) victim.Hold(Remains.Head, right);
        if (At(3.1f)) { victim.Rip(Remains.Head); voice.PlayOneShot(breath); }
        if (torn < gloat - 0.2f) return;
        if (victim.HeldBy(Remains.Head, right)) victim.Release(Remains.Head, facing * 4f + Vector3.up * 2.5f);
        victim = null;
        grabLeft = grabRight = null;
    }

    int holdsLeft, holdsRight;

    void Got(int id)
    {
        target = -1;
        tired = idle = gloat;
        torn = 0f;
        victim = hunt.LeaveBody(id);
    }

    bool Clear(Vector3 to) => !Physics.Linecast(head.position, to, 1, QueryTriggerInteraction.Ignore);

    void FindPrey()
    {
        prey.Clear();
        hunt.Survivors(prey);
        float best = float.MaxValue;
        int found = -1;
        foreach (int id in prey)
        {
            Vector3 to = hunt.HeadOf(id) - head.position;
            float far = to.magnitude;
            bool inFront = Vector3.Dot(to.normalized, facing) > -0.1f || far < 3.5f;
            if (far > sight || !inFront || !Clear(hunt.HeadOf(id))) continue;
            // Stays on whoever it is already after, unless someone is much closer
            float score = far * (id == target ? 0.6f : 1f);
            if (score < best) { best = score; found = id; }
        }
        if (found >= 0)
        {
            Vector3 now = hunt.HeadOf(found), step = now - preyAt;
            preyAt = now;
            // A new target or a teleport isn't running
            if (found != target || step.magnitude > 1f) preySpeed = Vector3.zero;
            else if (Time.deltaTime > 0f) preySpeed = Vector3.Lerp(preySpeed, step / Time.deltaTime, 1f - Mathf.Exp(-Time.deltaTime * 6f));
            if (target < 0) { voice.pitch = 1f; voice.PlayOneShot(breath); }
            target = found;
            forget = 3.5f;
            goal = hunt.HeadOf(found);
        }
        else if (target >= 0)
        {
            forget -= Time.deltaTime;
            if (forget > 0f && prey.Contains(target)) goal = hunt.HeadOf(target);
            else target = -1;
        }
    }

    void Walk(float dt)
    {
        idle -= dt;
        if (idle > 0f) return;
        Vector3 flat = goal - feet;
        flat.y = 0f;
        if (target < 0 && flat.magnitude < 1f)
        {
            goal = hunt.Prowl();
            idle = Random.Range(0.3f, 1.4f);
            return;
        }
        if (target >= 0 && tired <= 0f && flat.magnitude < 4.5f && Mathf.Abs(goal.y - feet.y) < 3.2f && Clear(goal))
        {
            warn = 0f;
            voice.pitch = 1f;
            voice.PlayOneShot(ready);
            return;
        }
        Vector3 way = walker.Direction(feet, goal);
        if (way == Vector3.zero)
        {
            // As near as it can get on foot: wait below, then lose interest
            if (target < 0) goal = hunt.Prowl();
            return;
        }
        float speed = target >= 0 ? Chase : flat.magnitude > 14f ? Mathf.Max(prowlSpeed, travelSpeed) : prowlSpeed; // it lopes when it has far to go
        facing = Vector3.Slerp(facing, way, 1f - Mathf.Exp(-dt * 7f)).normalized;
        Walker.Step(ref feet, way * (speed * dt));
        stride += dt * speed * 0.55f;
        if ((int)(stride * 2f) == steps) return;
        steps = (int)(stride * 2f);
        voice.pitch = target >= 0 ? 1.3f : 0.9f;
        voice.PlayOneShot(thud, target >= 0 ? 0.9f : 0.5f);
    }

    void Warning(float dt)
    {
        warn += dt;
        Vector3 flat = goal - feet;
        flat.y = 0f;
        if (flat.sqrMagnitude > 0.01f) facing = Vector3.Slerp(facing, flat.normalized, 1f - Mathf.Exp(-dt * 10f));
        if (warn < warning) return;
        warn = -1f;
        leap = 0f;
        leapFrom = feet;
        // Aimed ahead of a runner, but set the moment it jumps: change direction to dodge
        leapTo = goal - Vector3.up * 0.6f + Vector3.ClampMagnitude(Vector3.ProjectOnPlane(preySpeed, Vector3.up) * (0.55f * lead), 2.5f);
        voice.PlayOneShot(whoosh);
    }

    void Leaping(float dt)
    {
        const float time = 0.55f;
        leap += dt / time;
        Vector3 at = Vector3.Lerp(leapFrom, leapTo, Mathf.Min(leap, 1f)) + Vector3.up * (Mathf.Sin(Mathf.Clamp01(leap) * Mathf.PI) * 0.8f);
        bool blocked = Physics.Linecast(feet + Vector3.up * 0.5f, at + Vector3.up * 0.5f, 1, QueryTriggerInteraction.Ignore);
        if (!blocked) feet = at;
        if (leap < 1f && !blocked) return;
        // Back down to the nearest place it can stand
        if (Physics.Raycast(feet + Vector3.up * 0.4f, Vector3.down, out RaycastHit floor, 20f, 1, QueryTriggerInteraction.Ignore)) feet = floor.point;
        Walker.Step(ref feet, Vector3.zero);
        leap = -1f;
        tired = rest + 0.8f;
        idle = rest * 0.5f;
    }

    void Animate(float dt)
    {
        look.power = Mathf.MoveTowards(look.power, warn >= 0f || leap >= 0f || victim ? 1f : target >= 0 ? 0.35f : 0f, dt * 5f); // the jaw drops
        float crouch = warn >= 0f ? 0.4f : 0f, bob = Mathf.Sin(stride * Mathf.PI * 2f) * 0.04f;
        head.position = Vector3.Lerp(head.position, feet + Vector3.up * (1f - crouch + bob), 1f - Mathf.Exp(-dt * 25f));
        Vector3 at = target >= 0 ? goal - head.position : facing;
        Quaternion turn = Quaternion.LookRotation(Vector3.Slerp(facing, at.sqrMagnitude < 0.01f ? facing : at.normalized, 0.4f), Vector3.up);
        head.rotation = Quaternion.Slerp(head.rotation, turn, 1f - Mathf.Exp(-dt * 9f));
        Hand(left, 0f, -1f, dt);
        Hand(right, 0.5f, 1f, dt);
        growl -= dt;
        if (growl > 0f || target < 0) return;
        growl = Random.Range(2.5f, 5f);
        voice.PlayOneShot(breath, 0.7f);
    }

    void Hand(Transform hand, float shift, float side, float dt)
    {
        float t = (stride + shift) % 1f * Mathf.PI * 2f;
        Vector3 want = feet + facing * (0.5f + Mathf.Cos(t) * 0.45f) + Vector3.Cross(Vector3.up, facing) * (0.34f * side) + Vector3.up * (0.05f + Mathf.Max(0f, -Mathf.Sin(t)) * 0.22f);
        Vector3? grab = side < 0f ? grabLeft : grabRight;
        if (grab.HasValue) want = grab.Value;
        if (leap >= 0f) want = head.position + facing * 0.7f + Vector3.Cross(Vector3.up, facing) * (0.2f * side) - Vector3.up * 0.1f;
        hand.position = Vector3.Lerp(hand.position, want, 1f - Mathf.Exp(-dt * 22f));
        hand.rotation = Quaternion.LookRotation(facing);
    }
}
