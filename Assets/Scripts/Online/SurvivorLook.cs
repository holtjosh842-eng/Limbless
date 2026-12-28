using UnityEngine;
using UnityEngine.Rendering;

/// <summary>How survivors look: a gorilla in a hard hat and work vest, walking on its hands. Used for you, your reflection, friends and workers.</summary>
public class SurvivorLook : RodBody
{
    public Material suit, skin, fur, dark, white, trim;
    public Mesh headMesh, bodyMesh, limbMesh, footMesh, handLeft, handRight;
    [Tooltip("1 is a player. Workers are bigger.")] public float size = 1f;
    [Tooltip("This is you or your reflection, so it wears your colour.")] public bool me;
    [Tooltip("Set for workers, who can lie down. Otherwise the body hangs straight down from the head.")] public Transform spine;
    public Color alone = new Color(0.90f, 0.45f, 0.20f);
    [System.NonSerialized] public Color colour = Color.white;

    Transform face, chest, handL, handR, footL, footR;
    readonly Transform[] limbs = new Transform[8];
    Material mine;
    Vector3 before;
    float walked, pace;

    void Build()
    {
        mine = new Material(suit);
        colour = colour == Color.white ? suit.GetColor("_BaseColor") : colour;
        face = Part(headMesh, skin, fur, mine, dark, white);
        chest = Part(bodyMesh, fur, mine, trim);
        handL = Part(handLeft, skin, fur);
        handR = Part(handRight, skin, fur);
        footL = Part(footMesh, skin, fur);
        footR = Part(footMesh, skin, fur);
        for (int i = 0; i < limbs.Length; i++) limbs[i] = Part(limbMesh, fur);
        if (!ownView) return;
        // You'd be inside your own head, so only its shadow shows. Your hands are drawn already.
        face.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        handL.gameObject.SetActive(false);
        handR.gameObject.SetActive(false);
    }

    Transform Part(Mesh mesh, params Material[] materials)
    {
        Transform part = Shape(mesh.name, PrimitiveType.Cube, materials[0]);
        part.GetComponent<MeshFilter>().sharedMesh = mesh;
        part.GetComponent<Renderer>().sharedMaterials = materials;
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
        Quaternion facing = Quaternion.LookRotation(ahead, up), lean = facing * Quaternion.Euler(34f, 0f, 0f);
        Vector3 side = facing * Vector3.right, along = lean * Vector3.up;
        Vector3 neck = head.position - (up * 0.13f + ahead * (ownView ? 0.15f : 0.07f)) * size, middle = neck - along * (0.19f * size);

        face.SetPositionAndRotation(head.position - head.forward * (0.05f * size), head.rotation);
        face.localScale = Vector3.one * size;
        chest.SetPositionAndRotation(middle, lean);
        chest.localScale = new Vector3(1.12f, 1f, 0.92f) * size;

        // Feet step as it moves over the ground
        Vector3 moved = Vector3.ProjectOnPlane(middle - before, up);
        before = middle;
        float dt = Mathf.Max(Time.deltaTime, 0.001f);
        if (!placed || moved.magnitude > 1f) moved = Vector3.zero;
        walked += moved.magnitude / size * 7f;
        pace = Mathf.Lerp(pace, Mathf.Clamp01(moved.magnitude / dt / (1.5f * size)), 1f - Mathf.Exp(-dt * 8f));

        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1f : 1f;
            Transform hand = i == 0 ? left : right, palm = i == 0 ? handL : handR, foot = i == 0 ? footL : footR;
            Vector3 shoulder = middle + (along * 0.11f + side * (0.18f * s)) * size, wrist = hand.position - hand.forward * (0.08f * size);
            Vector3 elbow = Bend(shoulder, wrist, 0.25f * size, side * (s * 0.8f) - ahead);
            Limb(i * 4, shoulder, elbow, 0.062f * size);
            Limb(i * 4 + 1, elbow, wrist, 0.058f * size);
            palm.SetPositionAndRotation(hand.position, hand.rotation);
            palm.localScale = Vector3.one * size;

            float swing = Mathf.Sin(walked + i * Mathf.PI) * pace, lift = Mathf.Max(0f, Mathf.Cos(walked + i * Mathf.PI)) * pace;
            Vector3 hip = middle + (side * (0.085f * s) - along * 0.13f) * size;
            Vector3 sole = head.position + (side * (0.13f * s) - up * (0.465f - lift * 0.05f) + ahead * (-0.2f + swing * 0.1f)) * size;
            // Workers stand on the ground whatever their head is doing
            if (spine) sole += up * (Vector3.Dot(spine.position - sole, up) + (0.035f + lift * 0.05f) * size);
            Vector3 knee = Bend(hip, sole, 0.13f * size, ahead + side * (s * 0.6f));
            Limb(i * 4 + 2, hip, knee, 0.066f * size);
            Limb(i * 4 + 3, knee, sole, 0.05f * size);
            foot.SetPositionAndRotation(sole, facing * Quaternion.Euler(lift * 20f, 12f * s, 0f));
            foot.localScale = Vector3.one * size;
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
