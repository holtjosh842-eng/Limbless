using UnityEngine;
using UnityEngine.Rendering;

/// <summary>How survivors look: a big-eyed furry ape in the player's colour, with a grey face and belly and no legs, walking on its hands. Used for you, your reflection, friends and workers.</summary>
public class SurvivorLook : RodBody
{
    public Material fur;
    public Mesh headMesh, bodyMesh, handLeft, handRight, drop, splash, stump;
    [Tooltip("1 is a player. Workers are bigger.")] public float size = 1f;
    [Tooltip("This is you or your reflection, so it wears your colour.")] public bool me;
    [Tooltip("Set for workers, who can lie down. Otherwise the body hangs straight down from the head.")] public Transform spine;
    public Color alone = new Color(0.50f, 0.20f, 0.90f);
    [System.NonSerialized] public Color colour = Color.white;

    Transform face, chest, handL, handR;
    readonly BentArm[] arms = new BentArm[2];
    Material mine;

    void Build()
    {
        mine = new Material(fur);
        colour = colour == Color.white ? fur.GetColor("_BaseColor") : colour;
        face = Part(headMesh);
        chest = Part(bodyMesh);
        handL = Part(handLeft);
        handR = Part(handRight);
        for (int i = 0; i < 2; i++) arms[i] = NewArm(transform, mine);
        if (!ownView) return;
        // You'd be inside your own head, so only its shadow shows. Your hands are drawn already.
        face.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        handL.gameObject.SetActive(false);
        handR.gameObject.SetActive(false);
        left.GetComponent<Renderer>().sharedMaterial = mine;
        right.GetComponent<Renderer>().sharedMaterial = mine;
    }

    Transform Part(Mesh mesh)
    {
        Transform part = Shape(mesh.name, PrimitiveType.Cube, mine);
        part.GetComponent<MeshFilter>().sharedMesh = mesh;
        return part;
    }

    void OnDestroy()
    {
        if (mine) Destroy(mine);
        foreach (BentArm arm in arms) arm?.Free();
    }

    /// <summary>The player's colour, a little duller, so it sits in the map's light.</summary>
    public static Color Dirty(Color c)
    {
        float grey = c.grayscale;
        return Color.Lerp(c, new Color(grey, grey, grey), 0.06f) * 0.92f;
    }

    /// <summary>Where the body goes for a head in some place.</summary>
    public struct Frame
    {
        public Vector3 middle, neck, up, ahead, side, along;
        public Quaternion lean;
        public float size;
        public Vector3 Shoulder(float s) => middle + (along * 0.12f + side * (0.13f * s)) * size;
    }

    public static Frame FrameOf(Vector3 head, Quaternion turn, Vector3 up, float size, bool own)
    {
        var f = new Frame { up = up, size = size };
        Vector3 ahead = Vector3.ProjectOnPlane(turn * Vector3.forward, up);
        f.ahead = ahead.sqrMagnitude < 1e-4f ? Vector3.ProjectOnPlane(turn * Vector3.up, up).normalized : ahead.normalized;
        Quaternion facing = Quaternion.LookRotation(f.ahead, up);
        f.lean = facing * Quaternion.Euler(24f, 0f, 0f);
        f.side = facing * Vector3.right;
        f.along = f.lean * Vector3.up;
        f.neck = head - (up * 0.12f + f.ahead * (own ? 0.15f : 0.08f)) * size;
        f.middle = f.neck - f.along * (0.19f * size);
        return f;
    }

    public static BentArm NewArm(Transform parent, Material material) => new BentArm(parent, material,
        new[] { 0.062f, 0.07f, 0.068f, 0.06f, 0.056f, 0.06f, 0.06f, 0.054f, 0.047f, 0.034f }, t =>
        {
            float dark = (t > 0.58f && t < 0.65f) || (t > 0.7f && t < 0.77f) ? 0.3f : 1f; // two bands round the forearm
            return new Color(dark, dark, dark, 1f);
        }, 1f);

    /// <summary>The elbow goes where your own would: out to the side, and behind the way the hand points.</summary>
    public static void PoseArm(BentArm arm, Frame f, float s, Vector3 hand, Quaternion turn, float size)
    {
        Vector3 shoulder = f.Shoulder(s), along = turn * Vector3.forward, wrist = hand - along * (0.022f * size);
        float far = (wrist - shoulder).magnitude;
        Vector3 elbow = Bend(shoulder, wrist, Mathf.Max(0.25f * size, far * 0.52f), f.side * (s * 0.7f) - f.ahead * 0.4f - along * 0.7f - f.up * 0.25f);
        Vector3 out_ = (f.side * s + (elbow - shoulder).normalized * 1.2f).normalized;
        arm.Pose(shoulder - f.side * (s * 0.03f * size), out_, elbow, wrist, along, size);
    }

    protected override void Draw()
    {
        if (!face) Build();
        if (me) colour = NetPlayer.Mine ? NetPlayer.Mine.Colour : alone;
        mine.SetColor("_BaseColor", Dirty(colour));

        Frame f = FrameOf(head.position, head.rotation, spine ? spine.up : Vector3.up, size, ownView);

        face.SetPositionAndRotation(head.position - head.forward * (0.05f * size), head.rotation);
        face.localScale = Vector3.one * size;
        chest.SetPositionAndRotation(f.middle, f.lean);
        chest.localScale = Vector3.one * size;

        for (int i = 0; i < 2; i++)
        {
            Transform hand = i == 0 ? left : right, palm = i == 0 ? handL : handR;
            PoseArm(arms[i], f, i == 0 ? -1f : 1f, hand.position, hand.rotation, size);
            palm.SetPositionAndRotation(hand.position, hand.rotation);
            palm.localScale = Vector3.one * size;
        }
    }
}
