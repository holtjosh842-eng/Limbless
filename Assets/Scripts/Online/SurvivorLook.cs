using UnityEngine;
using UnityEngine.Rendering;

/// <summary>How survivors look: a furry monkey all in one colour, with big eyes, a staff badge and no legs, walking on its hands. Used for you, your reflection, friends and workers.</summary>
public class SurvivorLook : RodBody
{
    public Material fur;
    public Mesh headMesh, bodyMesh, limbMesh, handLeft, handRight;
    [Tooltip("1 is a player. Workers are bigger.")] public float size = 1f;
    [Tooltip("This is you or your reflection, so it wears your colour.")] public bool me;
    [Tooltip("Set for workers, who can lie down. Otherwise the body hangs straight down from the head.")] public Transform spine;
    public Color alone = new Color(0.90f, 0.45f, 0.20f);
    [System.NonSerialized] public Color colour = Color.white;

    Transform face, chest, handL, handR;
    readonly Transform[] limbs = new Transform[4];
    Material mine;

    void Build()
    {
        mine = new Material(fur);
        colour = colour == Color.white ? fur.GetColor("_BaseColor") : colour;
        face = Part(headMesh);
        chest = Part(bodyMesh);
        handL = Part(handLeft);
        handR = Part(handRight);
        for (int i = 0; i < limbs.Length; i++) limbs[i] = Part(limbMesh);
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

    void OnDestroy() { if (mine) Destroy(mine); }

    protected override void Draw()
    {
        if (!face) Build();
        if (me) colour = NetPlayer.Mine ? NetPlayer.Mine.Colour : alone;
        mine.SetColor("_BaseColor", colour);

        Vector3 up = spine ? spine.up : Vector3.up;
        Vector3 ahead = Vector3.ProjectOnPlane(head.forward, up);
        ahead = ahead.sqrMagnitude < 1e-4f ? Vector3.ProjectOnPlane(head.up, up).normalized : ahead.normalized;
        Quaternion facing = Quaternion.LookRotation(ahead, up), lean = facing * Quaternion.Euler(20f, 0f, 0f);
        Vector3 side = facing * Vector3.right, along = lean * Vector3.up;
        Vector3 neck = head.position - (up * 0.12f + ahead * (ownView ? 0.15f : 0.07f)) * size, middle = neck - along * (0.19f * size);

        face.SetPositionAndRotation(head.position - head.forward * (0.05f * size), head.rotation);
        face.localScale = Vector3.one * size;
        chest.SetPositionAndRotation(middle, lean);
        chest.localScale = Vector3.one * size;

        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1f : 1f;
            Transform hand = i == 0 ? left : right, palm = i == 0 ? handL : handR;
            Vector3 shoulder = middle + (along * 0.115f + side * (0.15f * s)) * size, wrist = hand.position - hand.forward * (0.09f * size);
            Vector3 elbow = Bend(shoulder, wrist, 0.25f * size, side * (s * 0.8f) - ahead);
            Limb(i * 2, shoulder, elbow, 0.058f * size);
            Limb(i * 2 + 1, elbow, wrist, 0.052f * size);
            palm.SetPositionAndRotation(hand.position, hand.rotation);
            palm.localScale = Vector3.one * size;
        }
    }

    void Limb(int index, Vector3 a, Vector3 b, float thick)
    {
        Vector3 line = b - a;
        float length = Mathf.Max(line.magnitude, 0.001f);
        limbs[index].SetPositionAndRotation(a, Quaternion.FromToRotation(Vector3.up, line / length));
        limbs[index].localScale = new Vector3(thick, length, thick);
    }
}
