using UnityEngine;

/// <summary>A practice survivor. Strolls about, runs from the monster, trips when tired, and leaves a limp body when caught.</summary>
public class Runner : MonoBehaviour
{
    public static readonly System.Collections.Generic.List<Runner> All = new System.Collections.Generic.List<Runner>();

    public MonsterPicker picker;
    [Tooltip("The gorilla, and the three points it follows.")] public SurvivorLook look;
    public Transform head, handL, handR;
    public float strollSpeed = 1.4f, runSpeed = 4.1f, scareDistance = 7f, catchDistance = 0.95f;
    [Tooltip("Seconds of running before it trips, and how long the trip slows it.")] public float stamina = 3.5f, trip = 1.1f;
    public float roomHalf = 18.5f;

    Vector3 heading = Vector3.forward;
    float think, step, falling = -1f, tired, tripping, floored;
    bool out_;
    float waiting;
    readonly Walker walker = new Walker();

    /// <summary>In a hunt: where it wants to go when nothing is chasing it.</summary>
    [System.NonSerialized] public Vector3? goal;
    public float jogSpeed = 2.4f;
    /// <summary>Where it holds a core.</summary>
    public Vector3 CarryPoint => (handL.position + handR.position) * 0.5f;
    /// <summary>Holding a core, so it walks on its feet.</summary>
    [System.NonSerialized] public bool carrying;
    bool riding;

    /// <summary>Lying on the floor after a slam.</summary>
    public bool Down => floored > 0f;

    void OnEnable()
    {
        All.Add(this);
        int n = All.Count;
        if (look.hat < 0) look.hat = (Random.Range(0, 4) * 4 + n) % Wallet.Hats.Length; // never two the same
        look.title = SurvivorLook.NameOf(n);
        look.colour = colours[(n - 1) % colours.Length];
    }

    static readonly Color[] colours = { new Color(0.06f, 0.55f, 0.14f), new Color(0.95f, 0.32f, 0.62f), new Color(0.05f, 0.62f, 0.68f) };
    void OnDisable() => All.Remove(this);

    /// <summary>Knocks it over for a while.</summary>
    public void Knock(float seconds)
    {
        if (falling < 0f) floored = seconds;
    }

    /// <summary>Leaves the map until it is told to come back.</summary>
    public void SitOut()
    {
        out_ = true;
        goal = null;
        transform.position = new Vector3(0, -40, 0);
    }

    /// <summary>Goes up with the lift and stops walking.</summary>
    public void Ride(float up)
    {
        riding = true;
        transform.position += Vector3.up * up;
    }

    public void PutAt(Vector3 place)
    {
        out_ = riding = carrying = false;
        falling = -1f;
        floored = tripping = tired = think = 0f;
        goal = null;
        transform.SetPositionAndRotation(place, Quaternion.LookRotation(Vector3.ProjectOnPlane(place, Vector3.up) + Vector3.forward * 0.001f));
        heading = transform.forward;
    }

    /// <summary>Back to strolling about, if it was out.</summary>
    public void ComeBack()
    {
        goal = null;
        carrying = false;
        if (out_ || riding || falling >= 0f) PutSomewhere();
    }

    public void FallAway()
    {
        falling = 0f;
        floored = 0f;
        goal = null;
        // A limp body stays behind; the worker itself goes away
        Remains.Drop(look, Hunt.Here ? Hunt.Here.NumberOf(this) : 0, new Remains.Pose { head = head.position, headTurn = head.rotation, left = handL.position, leftTurn = handL.rotation, right = handR.position, rightTurn = handR.rotation }, look.size, look.colour);
        transform.position += Vector3.down * 60f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (out_) return;
        if (falling >= 0f) { Fall(dt); return; }
        if (riding) { Walk(0f, false); return; }

        bool threat = Hunt.Threat(picker, transform.position, out Vector3 danger, out float loud);
        Vector3 away = transform.position - danger;
        away.y = 0f;
        bool scared = threat && away.magnitude < scareDistance * loud;

        tripping -= dt;
        floored -= dt;
        tired = scared ? tired + dt : Mathf.Max(0f, tired - dt);
        if (tired > stamina) { tired = 0f; tripping = trip; }

        think -= dt;
        if (think <= 0f)
        {
            think = scared ? 0.2f : 1.2f;
            heading = Choose(scared ? away.normalized : Quaternion.Euler(0, Random.Range(-70f, 70f), 0) * heading, scared);
        }

        bool going = false;
        if (!scared && goal.HasValue)
        {
            Vector3 way = walker.Direction(transform.position, goal.Value);
            going = way != Vector3.zero;
            if (going) heading = Vector3.Slerp(heading, way, 1f - Mathf.Exp(-dt * 8f)).normalized;
        }
        float speed = Down || (goal.HasValue && !going && !scared) ? 0f : scared ? tripping > 0f ? runSpeed * 0.35f : runSpeed : going ? jogSpeed : strollSpeed;
        if (Walker.HasGround)
        {
            Vector3 at = transform.position;
            if (speed > 0f && !Walker.Step(ref at, heading * (speed * dt)) && !going) think = 0f;
            Shutter door = speed > 0f ? Shutter.Crossed(transform.position, at) : null;
            if (door && door.Shut)
            {
                // Pushes the button, and waits for it to go up
                waiting += dt;
                if (waiting > 0.45f) { waiting = 0f; Shutter.Ask(door.id, false); }
                at = transform.position;
                speed = 0f;
            }
            else if (door && scared) Shutter.Ask(door.id, true); // and slams it behind them
            transform.position = at;
        }
        else if (!Physics.SphereCast(transform.position + Vector3.up * 0.7f, 0.3f, heading, out _, speed * dt + 0.15f, 1, QueryTriggerInteraction.Ignore))
            transform.position += heading * (speed * dt);
        else think = 0f;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(heading) * Quaternion.Euler(Down ? 85f : tripping > 0f ? 40f : 0f, 0f, 0f), dt * 10f);

        float before = step;
        step += dt * speed * 3.2f;
        if (speed > 0f && (int)(before / Mathf.PI) != (int)(step / Mathf.PI)) Sounds.At(HandSounds.Clips[0], transform.position, scared ? 0.5f : 0.22f, scared ? 24f : 12f);
        // Gasps when it notices the monster, and keeps whimpering while it runs
        cry -= dt;
        if (scared && cry <= 0f) { cry = Random.Range(2f, 5f); Sounds.At(gasp ??= Synth.Make("Gasp", 0.2f, t => 0f), head.position, 0.8f, 28f, 0.95f + seed * 0.02f); }
        Walk(speed, scared);

        Monster monster = picker.Current;
        // In a hunt a monster has to take hold of them; see Ripper
        if (!monster || (Hunt.On && (!Hunt.Here.Playing || monster.Catches))) return;
        Vector3 gap = transform.position - picker.body.head.position;
        bool near = new Vector2(gap.x, gap.z).magnitude < catchDistance + monster.ExtraReach && Mathf.Abs(gap.y + 0.8f) < 1.2f;
        if (near || Touched(picker.body.left) || Touched(picker.body.right)) Catch(monster);
    }

    // Knuckle-walking: one hand after the other when calm, both together when it runs for its life.
    void Walk(float speed, bool scared)
    {
        float run = Mathf.Min(1f, speed), bob = Mathf.Sin(step * 2f) * 0.02f * run;
        head.localPosition = new Vector3(0, 0.9f + bob + (carrying ? 0.1f : 0f), 0.24f);
        head.localRotation = Quaternion.Euler(scared ? -8f + Mathf.Sin(step) * 8f : 4f, scared ? 0f : Mathf.Sin(Time.time * 0.9f + GetInstanceSeed()) * 22f, 0f);
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1f : 1f, at = step + (scared ? i * 0.5f : i * Mathf.PI);
            Transform hand = i == 0 ? handL : handR;
            hand.localPosition = carrying ? new Vector3(0.13f * s, 0.58f + bob, 0.66f)
                : new Vector3(0.32f * s, 0.07f + Mathf.Max(0f, -Mathf.Cos(at)) * 0.2f * run, 0.42f + Mathf.Sin(at) * (scared ? 0.32f : 0.2f) * run);
            hand.localRotation = carrying ? Quaternion.Euler(-10f, 0f, 75f * s) : Quaternion.Euler(12f, 0f, 0f);
        }
    }

    float seed, cry;
    static AudioClip gasp;
    // So they don't all look round at the same moment
    float GetInstanceSeed() => seed == 0f ? seed = Random.Range(1f, 9f) : seed;

    bool Touched(ArmLocomotion.Hand hand)
    {
        Vector3 gap = hand.position - transform.position;
        return gap.y > -0.2f && gap.y < 1.7f && new Vector2(gap.x, gap.z).magnitude < 0.6f;
    }

    // Looks around in a circle and takes the clearest way that also leads where it wants to go.
    Vector3 Choose(Vector3 want, bool scared)
    {
        Vector3 from = transform.position + Vector3.up * 0.7f, best = want;
        float bestScore = float.MinValue;
        for (int i = 0; i < 16; i++)
        {
            Vector3 dir = Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward;
            float clear = Physics.SphereCast(from, 0.3f, dir, out RaycastHit hit, 6f, 1, QueryTriggerInteraction.Ignore) ? hit.distance : 6f;
            float score = Vector3.Dot(dir, want) * (scared ? 1.2f : 1f) + clear / 6f * 1.3f + (clear < 0.8f ? -5f : 0f);
            if (score > bestScore) { bestScore = score; best = dir; }
        }
        return best;
    }

    void Catch(Monster by)
    {
        if (!by.Catches) { if (Hunt.On) Hunt.Here.Tag(Hunt.Here.NumberOf(this)); return; }
        picker.Caught();
        FallAway();
    }

    void Fall(float dt)
    {
        falling += dt;
        if (falling < 2.5f) return;
        if (Hunt.On) SitOut(); else PutSomewhere();
    }

    void PutSomewhere()
    {
        for (int i = 0; i < 30; i++)
        {
            var spot = Place.Spots.Count > 0 ? Place.Spots[Random.Range(0, Place.Spots.Count)] : new Vector3(Random.Range(-roomHalf, roomHalf), 0f, Random.Range(-roomHalf, roomHalf));
            if (!Place.Inside(spot)) continue;
            if (Physics.CheckSphere(spot + Vector3.up * 0.8f, 0.6f, 1, QueryTriggerInteraction.Ignore)) continue;
            if (i < 25 && (spot - picker.body.head.position).magnitude < 9f) continue;
            PutAt(spot);
            return;
        }
    }
}
