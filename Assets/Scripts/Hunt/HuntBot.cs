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
    [Tooltip("Its body when it has the chainsaw.")] public SplutterLook sawLook;
    [Tooltip("Its number: 50 and up.")] public int me = Hunt.Robot;
    [Tooltip("Seconds the saw runs, and seconds of pulling the cord before that.")] public float sawTime = 9f, cordTime = 1.5f;
    public float prowlSpeed = 2.3f, chaseSpeed = 4.3f, sight = 14f, hearing = 12f, catchDistance = 0.85f;
    [Tooltip("Seconds of warning before a pounce, and the rest after one.")] public float warning = 0.65f, rest = 2f;
    [Tooltip("Seconds it spends on someone it caught, so the others can get away.")] public float gloat = 5f;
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
    /// <summary>Who it is after, or -1.</summary>
    public int Target => target;

    bool saw;
    float fuel, cord = -1f;
    public bool Sawing => saw && fuel > 0f;
    RodBody Shown => saw ? sawLook : look;
    AudioClip cough, starts;

    void Awake()
    {
        voice = head.gameObject.AddComponent<AudioSource>();
        Sounds.Place(voice, 40f);
        head.gameObject.AddComponent<Muffled>();
        cough = Synth.Make("Bot Saw Cough", 0.4f, t => Splutter.Engine(t, 38f + 60f * t) * Mathf.Sin(Mathf.PI * t / 0.4f));
        starts = Synth.Make("Bot Saw Starts", 0.8f, t => Splutter.Engine(t, 40f + 90f * Mathf.Min(1f, t * 1.6f)) * Mathf.Min(1f, t * 8f));
        thud = Synth.Make("Bot Step", 0.16f, t => Mathf.Sin(2f * Mathf.PI * 60f * t) * Mathf.Exp(-t * 24f));
        ready = Synth.Make("Bot Ready", 0.7f, t => Mathf.Sin(2f * Mathf.PI * (160f + 420f * t) * t) * 0.6f * Mathf.Min(1f, t * 6f));
        whoosh = Synth.Make("Bot Leap", 0.5f, t => (Mathf.PerlinNoise(t * 900f, 0f) - 0.5f) * 1.2f * Mathf.Sin(Mathf.PI * t / 0.5f));
        breath = Synth.Make("Bot Growl", 1.1f, t => (Mathf.Sin(2f * Mathf.PI * (74f * t + 0.8f * Mathf.Sin(t * 50f))) * 0.6f + (Mathf.PerlinNoise(t * 700f, 5f) - 0.5f) * 0.5f) * Mathf.Sin(Mathf.PI * t / 1.1f));
    }

    void OnEnable() => HandSounds.Tapped += Hear;
    void OnDisable() => HandSounds.Tapped -= Hear;

    public void Appear(Vector3 place, bool withSaw = false, int hat = -1)
    {
        saw = withSaw;
        fuel = 0f;
        cord = -1f;
        ((LopeLook)look).hat = sawLook.hat = hat;
        feet = place - Vector3.up * 0.8f;
        Walker.Step(ref feet, Vector3.zero);
        goal = feet;
        target = -1;
        preySpeed = Vector3.zero;
        warn = leap = -1f;
        tired = 1f;
        victim = null;
        busy = false;
        grabLeft = grabRight = null;
        head.position = feet + Vector3.up * 1f;
        left.position = right.position = head.position;
        gameObject.SetActive(true);
        look.gameObject.SetActive(!saw);
        sawLook.gameObject.SetActive(saw);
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
        if (Sawing) { fuel -= dt; if (fuel <= 0f) voice.PlayOneShot(Sounds.Any(cough)); }
        FindPrey();
        KeepApart(dt);
        if (busy && !victim)
        {
            // They got loose: it stands there, puzzled
            busy = false;
            grabLeft = grabRight = null;
            tired = 2.5f;
            idle = 1.4f;
        }
        if (victim) TearApart(dt);
        else if (cord >= 0f) PullCord(dt);
        else if (leap >= 0f) Leaping(dt);
        else if (warn >= 0f) Warning(dt);
        else Walk(dt);
        Animate(dt);
        if (victim) return; // busy
        foreach (int id in prey)
        {
            Vector3 gap = hunt.HeadOf(id) - head.position;
            if (new Vector2(gap.x, gap.z).magnitude > catchDistance + (Sawing ? 0.3f : 0f) || Mathf.Abs(gap.y + 0.22f) > 0.9f || !Clear(hunt.HeadOf(id))) continue;
            if (Sawing) { if (hunt.Cut(id, me)) { target = -1; idle = 1.2f; } }
            else if (hunt.Take(id, me, false)) Got(id);
            break;
        }
    }

    // Stands still and yanks: the time to get away from it
    void PullCord(float dt)
    {
        float before = cord;
        cord += dt;
        int pulls = Mathf.RoundToInt(cordTime / 0.5f);
        Vector3 aim = goal - feet;
        aim.y = 0f;
        if (aim.sqrMagnitude > 0.01f) facing = Vector3.Slerp(facing, aim.normalized, 1f - Mathf.Exp(-dt * 6f)).normalized;
        float t = cord % 0.5f / 0.5f, yank = t < 0.45f ? 0f : Mathf.Sin((t - 0.45f) / 0.55f * Mathf.PI);
        Vector3 side = Vector3.Cross(Vector3.up, facing);
        grabRight = feet + facing * 0.45f + side * 0.12f + Vector3.up * 0.62f;
        grabLeft = grabRight.Value - side * (0.15f + 0.75f * yank) + Vector3.up * (0.1f + 0.45f * yank) - facing * (0.25f * yank);
        if ((int)(before / 0.5f) != (int)(cord / 0.5f) && (int)(cord / 0.5f) < pulls) voice.PlayOneShot(Sounds.Any(cough));
        if (cord < cordTime) return;
        cord = -1f;
        fuel = sawTime;
        grabLeft = grabRight = null;
        voice.PlayOneShot(Sounds.Any(starts));
    }

    // Several of them shouldn't stand inside each other
    void KeepApart(float dt)
    {
        foreach (HuntBot other in hunt.bots)
        {
            if (other == this || !other.isActiveAndEnabled) continue;
            Vector3 gap = Vector3.ProjectOnPlane(feet - other.feet, Vector3.up);
            if (gap.magnitude < 1f) Walker.Step(ref feet, (gap.sqrMagnitude < 0.001f ? transform.right * (me - other.me) : gap.normalized) * (dt * 0.8f));
        }
    }

    Remains victim;
    float torn, bashing;
    bool busy;
    Vector3? grabLeft, grabRight;

    // Lifts them up to its face for a good look, which is the time to wriggle free. Then an arm, then the head.
    void TearApart(float dt)
    {
        const float look_ = 2.4f;
        float was = torn;
        torn += dt;
        bool At(float when) => was < when && torn >= when;
        Vector3 side = Vector3.Cross(Vector3.up, facing), front = feet + facing * 0.76f + Vector3.up * 0.82f;
        // Turns to where there is room, so it doesn\x27t hold them in a wall
        if (Physics.Raycast(feet + Vector3.up, facing, 1.3f, 1, QueryTriggerInteraction.Ignore)) facing = Quaternion.Euler(0f, dt * 220f, 0f) * facing;
        float up = Mathf.SmoothStep(0f, 1f, torn / 0.7f), shiver = torn > 1.2f && torn < look_ ? 0.035f : 0f;
        grabRight = Vector3.Lerp(right.position, front + side * 0.08f + new Vector3(Mathf.Sin(torn * 47f), Mathf.Sin(torn * 61f), 0f) * shiver, Mathf.Max(0.15f, up));
        if (At(1.2f)) voice.PlayOneShot(Sounds.Any(breath));
        if (torn < look_) { grabLeft = front - side * 0.5f - Vector3.up * 0.3f; return; }

        if (At(look_)) { nearLeft = Vector3.Dot(victim.PlaceOf(Remains.Left) - victim.PlaceOf(Remains.Right), side) < 0f ? Remains.Left : Remains.Right; voice.PlayOneShot(Sounds.Any(ready)); }
        if (torn < 2.65f) grabLeft = victim.PlaceOf(nearLeft);
        else if (torn < 3.3f) grabLeft = Vector3.Lerp(front - side * 0.3f, front - side * 1.05f + Vector3.down * 0.15f, Mathf.InverseLerp(2.65f, 3.1f, torn));
        else if (torn < 3.75f) grabLeft = victim.PlaceOf(Remains.Head);
        else grabLeft = front + Vector3.up * (0.2f + 0.9f * Mathf.InverseLerp(3.75f, 4.15f, torn)) - side * 0.1f;

        if (At(2.65f)) victim.Hold(nearLeft, left);
        if (At(3f)) victim.Rip(nearLeft);
        if (At(3.3f)) victim.Release(nearLeft, -side * 4f + Vector3.up * 2f);
        if (At(3.75f)) victim.Hold(Remains.Head, left);
        if (At(4.05f)) { victim.Rip(Remains.Head); voice.PlayOneShot(Sounds.Any(breath)); }
        if (torn < gloat - 0.3f) return;
        if (victim.HeldBy(Remains.Head, left)) victim.Release(Remains.Head, facing * 4f + Vector3.up * 2.5f);
        if (victim.HeldBy(Remains.Chest, right)) victim.Release(Remains.Chest, facing * 2.5f + Vector3.up);
        victim = null;
        busy = false;
        grabLeft = grabRight = null;
    }

    int nearLeft;

    void Got(int id)
    {
        target = -1;
        tired = idle = gloat;
        torn = 0f;
        victim = Remains.Of(id);
        busy = victim;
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
            if (target < 0) { voice.pitch = 1f; voice.PlayOneShot(Sounds.Any(breath)); }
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
        if (saw && !Sawing && target >= 0 && tired <= 0f && flat.magnitude < 9f) { cord = 0f; return; }
        if (!saw && target >= 0 && tired <= 0f && flat.magnitude < 4.5f && Mathf.Abs(goal.y - feet.y) < 3.2f && Clear(goal))
        {
            warn = 0f;
            voice.pitch = 1f;
            voice.PlayOneShot(Sounds.Any(ready));
            return;
        }
        Vector3 way = walker.Direction(feet, goal);
        if (way == Vector3.zero)
        {
            // As near as it can get on foot: wait below, then lose interest
            if (target < 0) goal = hunt.Prowl();
            return;
        }
        Shutter door = Shutter.Ahead(feet, way, 1f);
        if (door)
        {
            // No thumbs for buttons, so it breaks the door down
            facing = Vector3.Slerp(facing, way, 1f - Mathf.Exp(-dt * 8f)).normalized;
            Vector3 at = feet + facing * 0.75f + Vector3.up * 1.1f, side = Vector3.Cross(Vector3.up, facing) * 0.35f;
            float before = bashing;
            bashing += dt;
            float swing = Mathf.Abs(Mathf.Sin(bashing / 0.85f * Mathf.PI));
            grabLeft = at - side - facing * (0.6f * swing) + Vector3.up * (0.5f * swing);
            grabRight = at + side - facing * (0.6f * swing) + Vector3.up * (0.5f * swing);
            if ((int)(before / 0.85f) != (int)(bashing / 0.85f)) Shutter.AskBash(door.id, Sawing ? Shutter.Strength : 1);
            return;
        }
        if (bashing > 0f) { bashing = 0f; grabLeft = grabRight = null; }
        float speed = target >= 0 ? Chase : flat.magnitude > 14f ? Mathf.Max(prowlSpeed, travelSpeed) : prowlSpeed; // it lopes when it has far to go
        facing = Vector3.Slerp(facing, way, 1f - Mathf.Exp(-dt * 7f)).normalized;
        Walker.Step(ref feet, way * (speed * dt));
        stride += dt * speed * 0.55f;
        if ((int)(stride * 2f) == steps) return;
        steps = (int)(stride * 2f);
        voice.pitch = target >= 0 ? 1.3f : 0.9f;
        voice.PlayOneShot(Sounds.Any(thud), target >= 0 ? 0.9f : 0.5f);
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
        voice.PlayOneShot(Sounds.Any(whoosh));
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
        if (saw) sawLook.power = Sawing ? 1f : 0f;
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
        voice.PlayOneShot(Sounds.Any(breath), 0.7f);
    }

    void Hand(Transform hand, float shift, float side, float dt)
    {
        float t = (stride + shift) % 1f * Mathf.PI * 2f;
        Vector3 want = feet + facing * (0.5f + Mathf.Cos(t) * 0.45f) + Vector3.Cross(Vector3.up, facing) * (0.34f * side) + Vector3.up * (0.05f + Mathf.Max(0f, -Mathf.Sin(t)) * 0.22f);
        Vector3? grab = side < 0f ? grabLeft : grabRight;
        if (grab.HasValue) want = grab.Value;
        if (leap >= 0f) want = head.position + facing * 0.7f + Vector3.Cross(Vector3.up, facing) * (0.2f * side) - Vector3.up * 0.1f;
        hand.position = Vector3.Lerp(hand.position, want, 1f - Mathf.Exp(-dt * 22f));
        if (saw && side > 0f && !grab.HasValue)
        {
            // Held out in front and swung about when it runs, dragged along low when it doesn't
            Vector3 across = Vector3.Cross(Vector3.up, facing);
            want = Sawing ? feet + facing * 0.5f + across * (0.12f + 0.22f * Mathf.Sin(Time.time * 5f)) + Vector3.up * (0.78f + 0.1f * Mathf.Sin(Time.time * 7f)) : feet + facing * 0.3f + across * 0.42f + Vector3.up * 0.3f;
            hand.position = Vector3.Lerp(hand.position, want, 1f - Mathf.Exp(-dt * 14f));
            hand.rotation = Quaternion.Slerp(hand.rotation, Quaternion.LookRotation(facing + (Sawing ? across * (0.35f * Mathf.Sin(Time.time * 5f)) : Vector3.down * 0.25f + across * 0.2f)), 1f - Mathf.Exp(-dt * 14f));
            return;
        }
        hand.rotation = Quaternion.LookRotation(facing);
    }
}
