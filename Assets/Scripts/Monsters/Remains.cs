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
    class Cut { public Transform from; public float began, ends, strong; public bool neck; }
    readonly List<Cut> wounds = new List<Cut>();
    float nextSpurt, nextCry, nextPool, nextTear, nextHit, soaked;
    bool open;
    static AudioClip struggle, scream, gurgle, tearing;
    SurvivorLook model;
    Material skin;
    float age, size;
    static AudioClip snap, thump;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Fresh()
    {
        All.Clear();
        snap = thump = struggle = scream = gurgle = tearing = null;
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
        part.AddComponent<Bump>().owner = this;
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
        Gore gore = Gore.Here;
        if (gore)
        {
            // On the outside of each piece, not buried in it
            float s = index == Left ? -1f : 1f;
            Transform chest = pieces[Chest].body.transform, part = piece.body.transform;
            if (index == Head)
            {
                Wound(gore.neck, part, new Vector3(0f, -0.268f, -0.074f), new Vector3(0f, -1f, -0.1f), 0.1f, 2.5f, 0.5f);
                Wound(gore.stump, chest, new Vector3(0f, 0.262f, -0.01f), Vector3.up, 0.098f, 7f, 1.5f).neck = true;
            }
            else
            {
                Wound(gore.stump, part, new Vector3(0f, 0f, -0.01f), Vector3.back, 0.066f, 3f, 0.6f);
                Wound(gore.stump, chest, new Vector3(0.212f * s, 0.12f, 0f), new Vector3(s, 0.1f, 0f), 0.078f, 5.5f, 1f);
            }
            gore.Burst(at, away, size, index == Head ? 9 : 7);
            Wet(index == Head ? 0.55f : 0.42f);
            if (!open && !(Attached(Left) && Attached(Right)) && (index == Head || !(Attached(Left) || Attached(Right)))) Open(gore);
        }
        Sounds.At(snap, at);
        if (alive) Sounds.At(index == Head ? gurgle ??= Synth.Make("Gurgle", 0.2f, t => 0f) : scream ??= Synth.Make("Squeal", 0.2f, t => 0f), at);
    }

    /// <summary>The fur soaks up more and more.</summary>
    void Wet(float by)
    {
        soaked = Mathf.Clamp01(soaked + by);
        skin.SetFloat("_Blood", soaked * 0.33f); // a little everywhere, most of it round the wounds
    }

    Cut Wound(Mesh mesh, Transform on, Vector3 place, Vector3 out_, float wide, float seconds, float strong)
    {
        var look = new GameObject("Wound", typeof(MeshFilter), typeof(MeshRenderer)).transform;
        look.SetParent(on, false);
        look.localPosition = place * size;
        look.localRotation = Quaternion.LookRotation(out_, Mathf.Abs(out_.y) > 0.9f ? Vector3.back : Vector3.up);
        look.localScale = Vector3.one * (wide * size);
        look.GetComponent<MeshFilter>().sharedMesh = mesh;
        look.GetComponent<Renderer>().sharedMaterial = Gore.Here.material;
        // Strings of flesh that didn't let go cleanly
        for (int i = 0; i < 3; i++)
        {
            Vector2 side = Random.insideUnitCircle * 0.6f;
            Gore.Here.Hang(look, new Vector3(side.x, side.y, 0.15f), look.forward, Random.Range(0.07f, 0.17f) * size, 4, Random.Range(0.004f, 0.0085f) * size, false);
        }
        var cut = new Cut { from = look, began = Time.time, ends = Time.time + seconds, strong = strong };
        wounds.Add(cut);
        return cut;
    }

    // Torn so badly that the belly gives way
    void Open(Gore gore)
    {
        open = true;
        Transform chest = pieces[Chest].body.transform;
        Transform hole = Wound(gore.gash, chest, new Vector3(0f, -0.06f, 0.178f), new Vector3(0f, -0.12f, 1f), 0.083f, 5f, 0.35f).from;
        for (int i = 0; i < 3; i++) gore.Hang(hole, new Vector3(-0.35f + 0.35f * i, -0.1f + 0.12f * (i % 2), 0f), hole.forward, (0.42f + 0.16f * i) * size, 16 + 4 * i, 0.0165f * size, true);
        gore.Burst(hole.position, hole.forward * 0.6f, size, 4);
        Wet(0.25f);
    }

    /// <summary>One of the pieces hit the map.</summary>
    void Knock(Collision with, Rigidbody part)
    {
        float hard = with.relativeVelocity.magnitude;
        if (soaked < 0.05f || hard < 1.6f || Time.time < nextHit || with.gameObject.layer != 0) return;
        nextHit = Time.time + 0.12f;
        ContactPoint at = with.GetContact(0);
        if (Gore.Here) Gore.Here.Hit(at.point, at.normal, -with.relativeVelocity, size * Mathf.Clamp(hard / 4f, 0.6f, 1.6f));
        if (hard > 3f) Sounds.At(thump, at.point, Mathf.Clamp01(hard / 9f));
    }

    static readonly int[] cutNames = { Shader.PropertyToID("_Cut0"), Shader.PropertyToID("_Cut1"), Shader.PropertyToID("_Cut2"), Shader.PropertyToID("_Cut3") };

    class Bump : MonoBehaviour
    {
        public Remains owner;
        void OnCollisionEnter(Collision with) => owner.Knock(with, GetComponent<Rigidbody>());
    }

    // While it is being pulled, the skin gives before the joint does
    void Tearing(Gore gore)
    {
        for (int i = 0; i < 3; i++)
        {
            float strain = Strain(i);
            if (strain < 0.12f) continue;
            Piece piece = pieces[i];
            Vector3 at = piece.body.transform.TransformPoint(piece.joint.anchor), away = (piece.body.worldCenterOfMass - pieces[Chest].body.position).normalized;
            gore.Spray(at + Random.insideUnitSphere * (0.05f * size), away * 0.4f, 1 + (int)(strain * 4f), 0.5f + strain, 0.009f * size);
            if (soaked < 0.4f) Wet(0.012f + 0.02f * strain);
            if (Time.time < nextTear) continue;
            nextTear = Time.time + 0.55f;
            Sounds.At(tearing ??= Synth.Make("Tearing", 0.3f, t => (Random.value * 2f - 1f) * 0.3f * Mathf.Exp(-t * 6f)), at, 0.5f + 0.5f * strain);
        }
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
        Gore gore = Gore.Here;
        for (int i = 0, shown = 0; i < wounds.Count && shown < 4; i++)
        {
            Cut cut = wounds[i];
            if (!cut.from) continue;
            Vector4 at = cut.from.position;
            at.w = Mathf.Lerp(0.08f, 0.21f, (Time.time - cut.began) / 5f) * size;
            skin.SetVector(cutNames[shown++], at);
        }
        if (gore && Time.time > nextSpurt)
        {
            nextSpurt = Time.time + 0.05f;
            Tearing(gore);
            foreach (Cut cut in wounds)
            {
                float left = (cut.ends - Time.time) / (cut.ends - cut.began);
                if (left < 0f || !cut.from) continue;
                // The heart pumps it out in pulses, slower and weaker each time
                float t = Time.time - cut.began, beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * Mathf.Lerp(5.5f, 10f, left))), 2f) * left * cut.strong;
                gore.Spray(cut.from.position + cut.from.forward * (0.03f * size), cut.from.forward * (0.25f + (cut.neck ? 2.7f : 2f) * beat), beat > 0.25f ? 3 : 1, 0.22f + 0.3f * beat, (0.0048f + 0.0035f * beat) * size);
            }
        }
        if (gore && Time.time > nextPool)
        {
            nextPool = Time.time + 0.2f;
            foreach (Cut cut in wounds) if (cut.from && Time.time < cut.ends + 9f) gore.Feed(cut.from.position + Vector3.up * 0.1f, 0.02f * cut.strong * size, 0.62f * size);
        }
        if (age < life) return;
        // Sinks away at the end. The blood stays
        foreach (Piece piece in pieces) { piece.body.isKinematic = true; piece.body.transform.position += Vector3.down * (Time.deltaTime * 0.25f); }
        if (age > life + 2.5f) Destroy(gameObject);
    }
}
