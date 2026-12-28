using UnityEngine;

/// <summary>A practice survivor. Strolls about, runs from the monster, trips when tired, and drops through the floor with a silly noise when caught.</summary>
public class Runner : MonoBehaviour
{
    public static readonly System.Collections.Generic.List<Runner> All = new System.Collections.Generic.List<Runner>();

    public MonsterPicker picker;
    public Material suit, skin, glove, dark, white;
    public Mesh headMesh, bodyMesh, bootMesh, gloveLeft, gloveRight;
    public float strollSpeed = 1.4f, runSpeed = 4.1f, scareDistance = 7f, catchDistance = 0.95f;
    [Tooltip("Seconds of running before it trips, and how long the trip slows it.")] public float stamina = 3.5f, trip = 1.1f;
    public float roomHalf = 18.5f;

    Vector3 heading = Vector3.forward;
    float think, step, falling = -1f, tired, tripping, floored;
    bool out_;
    readonly Walker walker = new Walker();

    /// <summary>In a hunt: where it wants to go when nothing is chasing it.</summary>
    [System.NonSerialized] public Vector3? goal;
    public float jogSpeed = 2.4f;
    /// <summary>Where it holds a core.</summary>
    public Vector3 CarryPoint => handR ? (handL.position + handR.position) * 0.5f + transform.forward * 0.15f : transform.position + Vector3.up;

    /// <summary>Lying on the floor after a slam.</summary>
    public bool Down => floored > 0f;
    AudioSource voice;
    AudioClip whistle;
    Transform footL, footR, handL, handR;

    void OnEnable() => All.Add(this);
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

    public void PutAt(Vector3 place)
    {
        out_ = false;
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
        if (out_ || falling >= 0f) PutSomewhere();
    }

    public void FallAway()
    {
        falling = 0f;
        floored = 0f;
        goal = null;
        if (voice) voice.PlayOneShot(whistle);
    }

    void Start()
    {
        voice = gameObject.AddComponent<AudioSource>();
        voice.spatialBlend = 1f;
        voice.minDistance = 3f;
        whistle = Synth.Make("Whistle", 0.7f, t => Mathf.Sin(2f * Mathf.PI * (1100f * t - 620f * t * t)) * 0.4f);
        Part(bodyMesh, new Vector3(0, 0.62f, 0), 1.25f, suit, glove, dark);
        Part(headMesh, new Vector3(0, 1.16f, 0.01f), 1.3f, skin, glove, dark, white);
        handL = Part(gloveLeft, new Vector3(-0.34f, 0.8f, 0), 1.5f, glove, suit);
        handR = Part(gloveRight, new Vector3(0.34f, 0.8f, 0), 1.5f, glove, suit);
        footL = Part(bootMesh, new Vector3(-0.12f, 0.08f, 0), 1.05f, dark, glove);
        footR = Part(bootMesh, new Vector3(0.12f, 0.08f, 0), 1.05f, dark, glove);
    }

    Transform Part(Mesh mesh, Vector3 at, float size, params Material[] materials)
    {
        var part = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
        part.transform.SetParent(transform, false);
        part.transform.localPosition = at;
        part.transform.localScale = Vector3.one * size;
        part.GetComponent<MeshFilter>().sharedMesh = mesh;
        part.GetComponent<Renderer>().sharedMaterials = materials;
        return part.transform;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (out_) return;
        if (falling >= 0f) { Fall(dt); return; }

        bool threat = Hunt.Threat(picker, out Vector3 danger, out float loud);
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
            transform.position = at;
        }
        else if (!Physics.SphereCast(transform.position + Vector3.up * 0.7f, 0.3f, heading, out _, speed * dt + 0.15f, 1, QueryTriggerInteraction.Ignore))
            transform.position += heading * (speed * dt);
        else think = 0f;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(heading) * Quaternion.Euler(Down ? 85f : tripping > 0f ? 40f : 0f, 0f, 0f), dt * 10f);

        step += dt * speed * 3.2f;
        float swing = Mathf.Sin(step) * (scared ? 0.26f : 0.13f);
        footL.localPosition = new Vector3(-0.12f, 0.08f + Mathf.Max(0f, -Mathf.Cos(step)) * 0.07f * Mathf.Min(1f, speed), swing);
        footR.localPosition = new Vector3(0.12f, 0.08f + Mathf.Max(0f, Mathf.Cos(step)) * 0.07f * Mathf.Min(1f, speed), -swing);
        // panicking runners wave their gloves over their heads
        float arms = scared ? 1.55f : 0.8f;
        handL.localPosition = new Vector3(-0.36f, arms, -swing);
        handR.localPosition = new Vector3(0.36f, arms, swing);
        Quaternion hang = Quaternion.Euler(scared ? -70f : 65f, 0f, 0f);
        handL.localRotation = handR.localRotation = hang;

        Monster monster = picker.Current;
        if (!monster || (Hunt.On && !Hunt.Here.Playing)) return;
        Vector3 gap = transform.position - picker.body.head.position;
        bool near = new Vector2(gap.x, gap.z).magnitude < catchDistance + monster.ExtraReach && Mathf.Abs(gap.y + 0.8f) < 1.2f;
        if (near || Touched(picker.body.left) || Touched(picker.body.right)) Catch(monster);
    }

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
        if (Hunt.On && !Hunt.Here.Caught(Hunt.Here.NumberOf(this))) return;
        picker.Caught();
        FallAway();
    }

    void Fall(float dt)
    {
        falling += dt;
        transform.position += Vector3.down * (dt * 5f * Mathf.Min(1f, falling * 3f));
        transform.Rotate(0, 720f * dt, 0);
        if (falling < 2.5f) return;
        if (Hunt.On) SitOut(); else PutSomewhere();
    }

    void PutSomewhere()
    {
        for (int i = 0; i < 30; i++)
        {
            var spot = new Vector3(Random.Range(-roomHalf, roomHalf), 0f, Random.Range(-roomHalf, roomHalf));
            if (!Place.Inside(spot)) continue;
            if (Physics.CheckSphere(spot + Vector3.up * 0.8f, 0.6f, 1, QueryTriggerInteraction.Ignore)) continue;
            if (i < 25 && (spot - picker.body.head.position).magnitude < 9f) continue;
            PutAt(spot);
            return;
        }
    }
}
