using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What is left of a caught monkey: a limp body that a monster can pull apart. They bleed.
/// Every player has their own copy that flops by itself; only who holds what, and what has come off, is sent.
/// </summary>
[DefaultExecutionOrder(130)]
public class Remains : MonoBehaviour
{
    public const int Head = 0, Left = 1, Right = 2, Chest = 3;
    public static readonly List<Remains> All = new List<Remains>();
    const float life = 40f;

    public struct Pose { public Vector3 head, left, right; public Quaternion headTurn, leftTurn, rightTurn; }

    class Piece
    {
        public Rigidbody body;
        public Joint joint;
        public Transform hand;
        public Vector3 grabbed, offset;
        public float stretch;
        public BentArm arm;
    }

    /// <summary>Whose body this was.</summary>
    public int Who { get; private set; }
    readonly Piece[] pieces = new Piece[4];
    // Oldest drops are used again, so there are never more than this
    const int MostDrops = 70;
    readonly List<Transform> drips = new List<Transform>();
    readonly List<Vector3> dripSpeed = new List<Vector3>();
    readonly List<(Transform from, float ends)> wounds = new List<(Transform, float)>();
    int nextDrop;
    float nextSpurt, nextCry;
    static AudioClip struggle, scream, gurgle;
    SurvivorLook model;
    Material skin;
    float age, size;
    static AudioClip snap, thump;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Fresh()
    {
        All.Clear();
        snap = thump = struggle = scream = gurgle = null;
    }

    public static Remains Of(int who) => All.FindLast(r => r.Who == who);

    public static Remains Drop(SurvivorLook model, int who, Pose at, float size, Color colour)
    {
        if (All.Count >= 5 && All.Find(r => !r.InHand) is Remains oldest && oldest) Destroy(oldest.gameObject);
        var made = new GameObject("Remains").AddComponent<Remains>();
        made.model = model;
        made.Who = who;
        made.size = size;
        made.Build(at, colour);
        All.Add(made);
        return made;
    }

    void OnDestroy()
    {
        All.Remove(this);
        foreach (Piece piece in pieces) piece?.arm?.Free();
        if (skin) Destroy(skin);
    }

    void Build(Pose at, Color colour)
    {
        if (!snap) snap = Synth.Make("Rip", 0.55f, t => (Random.value * 2f - 1f) * (Mathf.Exp(-t * 9f) * 0.5f + (Mathf.Sin(t * 260f) > 0.55f ? 0.45f : 0f) * Mathf.Exp(-t * 5f)) + Mathf.Sin(t * 420f) * 0.5f * Mathf.Exp(-t * 16f));
        if (!thump) thump = Synth.Make("Body Falls", 0.4f, t => Mathf.Sin(2f * Mathf.PI * (75f - 60f * t) * t) * 0.9f * Mathf.Exp(-t * 11f) + (Random.value * 2f - 1f) * 0.2f * Mathf.Exp(-t * 25f));
        skin = new Material(model.fur);
        skin.SetColor("_BaseColor", SurvivorLook.Dirty(colour));
        skin.SetFloat("_Rim", SurvivorLook.Outline);

        SurvivorLook.Frame f = SurvivorLook.FrameOf(at.head, at.headTurn, Vector3.up, size, false);
        Rigidbody chest = Make(Chest, "Chest", f.middle, f.lean, model.bodyMesh, 8f);
        Round(chest, new Vector3(0, -0.02f, 0) * size, 0.13f * size, 0.38f * size, 1);
        Rigidbody head = Make(Head, "Head", at.head - at.headTurn * Vector3.forward * (0.05f * size), at.headTurn, model.headMesh, 2.5f);
        Round(head, Vector3.zero, 0.125f * size, 0f, 1);
        if (model.hat >= 0 && model.hats != null && model.hats.Length > 0) Mesh_(model.hats[model.hat % model.hats.Length], head.transform).GetComponent<Renderer>().sharedMaterial = model.fur;
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1f : 1f;
            Vector3 hand = i == 0 ? at.left : at.right, shoulder = f.Shoulder(s);
            Quaternion turn = i == 0 ? at.leftTurn : at.rightTurn;
            // Its own arms never reach further than this
            hand = shoulder + Vector3.ClampMagnitude(hand - shoulder, 0.62f * size);
            Rigidbody arm = Make(Left + i, "Arm", shoulder, Quaternion.LookRotation((hand - shoulder).normalized, Vector3.up), null, 2f);
            Piece piece = pieces[Left + i];
            piece.arm = SurvivorLook.NewArm(arm.transform, skin);
            SurvivorLook.PoseArm(piece.arm, f, s, hand, turn, size);
            Transform palm = Mesh_(i == 0 ? model.handLeft : model.handRight, arm.transform);
            palm.SetPositionAndRotation(hand, turn);
            Round(arm, new Vector3(0, 0, (hand - shoulder).magnitude * 0.5f), 0.05f * size, (hand - shoulder).magnitude, 2);
        }
        var solids = GetComponentsInChildren<Collider>();
        foreach (Collider a in solids) foreach (Collider b in solids) if (a != b) Physics.IgnoreCollision(a, b);
        Join(Head, f.neck, 35f);
        Join(Left, f.Shoulder(-1f), 75f);
        Join(Right, f.Shoulder(1f), 75f);
        chest.linearVelocity = Vector3.up * 0.8f;
        chest.angularVelocity = Random.insideUnitSphere * 2f;
        Sounds.At(thump, f.middle);
    }

    Transform Mesh_(Mesh mesh, Transform parent)
    {
        var look = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer)).transform;
        look.SetParent(parent, false);
        look.localScale = Vector3.one * size;
        look.GetComponent<MeshFilter>().sharedMesh = mesh;
        look.GetComponent<Renderer>().sharedMaterial = skin;
        return look;
    }

    Rigidbody Make(int index, string name, Vector3 at, Quaternion turn, Mesh mesh, float mass)
    {
        var part = new GameObject(name) { layer = 2 }; // Ignore Raycast: hands and walkers pass through
        part.transform.SetParent(transform, false);
        part.transform.SetPositionAndRotation(at, turn);
        if (mesh) Mesh_(mesh, part.transform);
        var body = part.AddComponent<Rigidbody>();
        body.mass = mass;
        body.linearDamping = 0.4f;
        body.angularDamping = 1.5f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        pieces[index] = new Piece { body = body };
        return body;
    }

    static void Round(Rigidbody body, Vector3 middle, float radius, float height, int axis)
    {
        var solid = body.gameObject.AddComponent<CapsuleCollider>();
        solid.center = middle;
        solid.radius = radius;
        solid.height = height;
        solid.direction = axis;
    }

    void Join(int index, Vector3 at, float swing)
    {
        Rigidbody body = pieces[index].body;
        var joint = body.gameObject.AddComponent<CharacterJoint>();
        joint.connectedBody = pieces[Chest].body;
        joint.anchor = body.transform.InverseTransformPoint(at);
        joint.swing1Limit = new SoftJointLimit { limit = swing };
        joint.swing2Limit = new SoftJointLimit { limit = swing };
        joint.lowTwistLimit = new SoftJointLimit { limit = -swing };
        joint.highTwistLimit = new SoftJointLimit { limit = swing };
        joint.enableProjection = true;
        pieces[index].joint = joint;
    }

    // ---- Pulling it apart ----

    public Vector3 PlaceOf(int piece) => pieces[piece].body.worldCenterOfMass;
    public bool Attached(int piece) => pieces[piece].joint;
    /// <summary>Nothing has come off yet.</summary>
    public bool Whole => Attached(Head) && Attached(Left) && Attached(Right);
    /// <summary>Somebody has hold of some part of it.</summary>
    public bool InHand { get { foreach (Piece piece in pieces) if (piece.hand) return true; return false; } }
    public Vector3 SpeedOf(int piece) => pieces[piece].body.linearVelocity;
    public Transform PartOf(int piece) => pieces[piece].body.transform;

    /// <summary>When it is you being held, your own head must not block your view.</summary>
    public void ShowHead(bool on)
    {
        foreach (Renderer part in pieces[Head].body.GetComponentsInChildren<Renderer>()) part.enabled = on;
    }

    /// <summary>Still alive, so it kicks and swings its arms.</summary>
    [System.NonSerialized] public bool alive;
    /// <summary>Held up by the chest, it is turned to face this.</summary>
    [System.NonSerialized] public Transform facing;

    void Turn(Rigidbody part, Quaternion to)
    {
        (to * Quaternion.Inverse(part.rotation)).ToAngleAxis(out float angle, out Vector3 axis);
        if (angle > 180f) angle -= 360f;
        if (Mathf.Abs(angle) > 0.5f && !float.IsInfinity(axis.x)) part.angularVelocity = axis * Mathf.Clamp(angle * Mathf.Deg2Rad * 9f, -9f, 9f);
    }
    public bool HeldBy(int piece, Transform hand) => pieces[piece].hand == hand;

    /// <summary>The piece nearest to a hand, or -1 when nothing is in reach.</summary>
    public int Near(Vector3 hand, float reach, out float far)
    {
        int best = -1;
        far = reach;
        for (int i = 0; i < 4; i++)
        {
            float d = (pieces[i].body.GetComponent<Collider>().ClosestPoint(hand) - hand).magnitude + (i == Chest ? 0.06f : 0f); // rather an arm than the chest
            if (d < far && !pieces[i].hand) { far = d; best = i; }
        }
        return best;
    }

    public void Hold(int index, Transform hand)
    {
        Piece piece = pieces[index];
        piece.hand = hand;
        // Held where it was touched, or by its middle if the hand was not quite there
        Vector3 touch = piece.body.GetComponent<Collider>().ClosestPoint(hand.position);
        piece.grabbed = piece.body.transform.InverseTransformPoint(touch);
        // Comes off a little past where it can reach, or after a good pull from where it was
        Vector3 joint = piece.joint ? piece.body.transform.TransformPoint(piece.joint.anchor) : touch, chest = pieces[Chest].body.position;
        piece.stretch = Mathf.Min((joint - chest).magnitude + (touch - joint).magnitude + 0.1f * size, (hand.position - chest).magnitude + 0.3f * size);
        age = Mathf.Min(age, life - 12f);
    }

    public void Release(int index, Vector3 speed)
    {
        pieces[index].hand = null;
        pieces[index].body.linearVelocity = Vector3.ClampMagnitude(speed, 9f);
    }

    /// <summary>How close this piece is to coming off: 0 to 1.</summary>
    public float Strain(int index)
    {
        Piece piece = pieces[index];
        if (!piece.joint || !piece.hand) return 0f;
        return Mathf.InverseLerp(piece.stretch - 0.2f * size, piece.stretch, (piece.hand.position - pieces[Chest].body.position).magnitude);
    }

    public void Rip(int index)
    {
        Piece piece = pieces[index];
        if (!piece.joint) return;
        Vector3 at = piece.body.transform.TransformPoint(piece.joint.anchor);
        Destroy(piece.joint);
        piece.joint = null;
        Vector3 away = (piece.body.worldCenterOfMass - pieces[Chest].body.position).normalized;
        // On the outside of each piece, not buried in it
        if (index == Head) Wound(piece.body.transform, new Vector3(0f, -0.235f, -0.07f), new Vector3(0f, -1f, -0.1f), index);
        else Wound(piece.body.transform, new Vector3(0f, 0f, -0.01f), Vector3.back, index);
        float s = index == Left ? -1f : 1f;
        if (index == Head) Wound(pieces[Chest].body.transform, new Vector3(0f, 0.225f, 0f), Vector3.up, index);
        else Wound(pieces[Chest].body.transform, new Vector3(0.195f * s, 0.12f, 0f), new Vector3(s, 0.1f, 0f), index);
        for (int i = 0; i < 16; i++) Bleed(at, away * Random.Range(-1.5f, 2.5f) + Random.insideUnitSphere * 2f + Vector3.up * 1.4f, Random.Range(0.012f, 0.03f));
        Sounds.At(snap, at);
        if (alive) Sounds.At(index == Head ? gurgle ??= Synth.Make("Gurgle", 0.2f, t => 0f) : scream ??= Synth.Make("Squeal", 0.2f, t => 0f), at);
    }

    void Wound(Transform on, Vector3 place, Vector3 out_, int index)
    {
        Transform stump = Gore("Stump", model.stump, on);
        stump.localPosition = place * size;
        stump.localRotation = Quaternion.LookRotation(out_, Mathf.Abs(out_.y) > 0.9f ? Vector3.forward : Vector3.up);
        stump.localScale = Vector3.one * ((index == Head ? 0.088f : 0.064f) * size);
        wounds.Add((stump, Time.time + 3.5f));
    }

    void Bleed(Vector3 at, Vector3 speed, float radius)
    {
        if (drips.Count < MostDrops) { drips.Add(Gore("Blood", model.drop, transform)); dripSpeed.Add(speed); }
        int i = nextDrop++ % MostDrops;
        drips[i].GetComponent<MeshFilter>().sharedMesh = model.drop;
        drips[i].SetPositionAndRotation(at, Quaternion.LookRotation(speed));
        drips[i].localScale = new Vector3(1f, 1f, 1.7f) * (radius * size);
        dripSpeed[i] = speed;
    }

    Transform Gore(string name, Mesh mesh, Transform on)
    {
        var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)).transform;
        part.SetParent(on, false);
        part.GetComponent<MeshFilter>().sharedMesh = mesh;
        part.GetComponent<Renderer>().sharedMaterial = model.fur; // one material for all of it, so it is quick to draw
        return part;
    }

    void FixedUpdate()
    {
        bool pulled = false;
        for (int i = 0; i < 4; i++)
        {
            Piece piece = pieces[i];
            if (!piece.hand) continue;
            if (!piece.hand.gameObject.activeInHierarchy) { piece.hand = null; continue; }
            if (piece.joint) pulled = true;
            Vector3 gap = piece.hand.position - piece.body.transform.TransformPoint(piece.grabbed);
            piece.body.linearVelocity = Vector3.ClampMagnitude(gap / Time.fixedDeltaTime * 0.35f, 14f);
            piece.body.angularVelocity *= 0.85f;
        }
        if (alive && facing && pieces[Chest].hand)
        {
            Vector3 way = Vector3.ProjectOnPlane(facing.position - pieces[Chest].body.position, Vector3.up);
            if (way.sqrMagnitude > 0.01f)
            {
                Turn(pieces[Chest].body, Quaternion.LookRotation(way) * Quaternion.Euler(10f, 0f, 0f));
                if (pieces[Head].joint && !pieces[Head].hand) Turn(pieces[Head].body, Quaternion.LookRotation(facing.position - pieces[Head].body.position));
            }
        }
        if (alive && InHand)
            for (int i = Left; i <= Right; i++)
                if (pieces[i].joint && !pieces[i].hand)
                    pieces[i].body.AddTorque(new Vector3(Mathf.PerlinNoise(Time.time * 5f, i * 7f) - 0.5f, Mathf.PerlinNoise(Time.time * 4f, i * 13f) - 0.5f, Mathf.PerlinNoise(Time.time * 6f, i * 3f) - 0.5f) * 14f);
        // The rest of the body is a dead weight, so a pull stretches it instead of just dragging it along
        Rigidbody chest = pieces[Chest].body;
        chest.mass = pulled ? 40f : 8f;
        chest.linearDamping = pulled && !pieces[Chest].hand ? 14f : 0.4f;
    }

    void Update()
    {
        age += Time.deltaTime;
        if (alive && InHand && Time.time > nextCry)
        {
            nextCry = Time.time + Random.Range(0.7f, 1.6f);
            Sounds.At(struggle ??= Synth.Make("Struggle", 0.2f, t => 0f), PlaceOf(Head), 0.7f);
        }
        if (InHand) age = Mathf.Min(age, life - 12f);
        if (wounds.Count > 0 && Time.time > nextSpurt)
        {
            nextSpurt = Time.time + 0.06f;
            foreach (var (from, ends) in wounds)
            {
                float left = ends - Time.time;
                if (left < 0f || !from) continue;
                float beat = Mathf.Max(0f, Mathf.Sin(Time.time * 9f)) * left / 3.5f; // in pulses that get weaker
                Bleed(from.position + from.forward * (0.03f * size), from.forward * (0.3f + 2.2f * beat) + Random.insideUnitSphere * 0.35f, Random.Range(0.008f, 0.018f));
            }
            wounds.RemoveAll(w => Time.time > w.ends);
        }
        for (int i = 0; i < drips.Count; i++)
        {
            if (dripSpeed[i] == Vector3.zero) continue;
            Vector3 step = (dripSpeed[i] += Vector3.down * (9.8f * Time.deltaTime)) * Time.deltaTime;
            if (Physics.Raycast(drips[i].position, step, out RaycastHit hit, step.magnitude + 0.01f, 1, QueryTriggerInteraction.Ignore))
            {
                drips[i].GetComponent<MeshFilter>().sharedMesh = model.splash;
                drips[i].SetPositionAndRotation(hit.point + hit.normal * 0.002f, Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                float wide = drips[i].localScale.x * Random.Range(2.2f, 4.5f);
                drips[i].localScale = new Vector3(wide, 0.02f, wide);
                dripSpeed[i] = Vector3.zero;
            }
            else drips[i].SetPositionAndRotation(drips[i].position + step, Quaternion.LookRotation(step));
        }
        if (age < life) return;
        // Sinks away at the end, and the floor dries up
        foreach (Transform drip in drips) drip.localScale *= 1f - Mathf.Min(1f, Time.deltaTime * 1.5f);
        foreach (Piece piece in pieces) { piece.body.isKinematic = true; piece.body.transform.position += Vector3.down * (Time.deltaTime * 0.25f); }
        if (age > life + 2.5f) Destroy(gameObject);
    }
}
