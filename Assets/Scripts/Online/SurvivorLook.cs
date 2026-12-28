using UnityEngine;

/// <summary>How other players look: a small site worker with a hard hat, long stretchy sleeves and big gloves, walking on their hands.</summary>
public class SurvivorLook : RodBody
{
    public Material suit, skin, glove;
    [System.NonSerialized] public Color colour = Color.white;

    Transform face, helmet, brim, chest, belt, handL, handR, bootL, bootR;
    readonly Transform[] eyes = new Transform[2];
    Material mine;

    void Build()
    {
        mine = new Material(suit);
        wire = mine; // the sleeves
        face = Ball("Face", skin);
        helmet = Ball("Hat", glove);
        brim = Ball("Brim", glove);
        chest = Shape("Chest", PrimitiveType.Capsule, mine);
        belt = Shape("Belt", PrimitiveType.Cylinder, glove);
        handL = Ball("Glove", glove);
        handR = Ball("Glove", glove);
        bootL = Ball("Boot", mine);
        bootR = Ball("Boot", mine);
        for (int i = 0; i < 2; i++) eyes[i] = Ball("Eye", eye);
    }

    void OnDestroy() { if (mine) Destroy(mine); }

    protected override void Draw()
    {
        if (!face) Build();
        mine.SetColor("_BaseColor", colour);
        Vector3 ahead = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        ahead = ahead.sqrMagnitude < 1e-4f ? Vector3.ProjectOnPlane(head.up, Vector3.up).normalized : ahead.normalized;
        var facing = Quaternion.LookRotation(ahead, Vector3.up);
        Vector3 side = facing * Vector3.right, middle = head.position - Vector3.up * 0.29f - ahead * 0.05f;

        face.SetPositionAndRotation(head.position - head.forward * 0.04f, head.rotation);
        face.localScale = new Vector3(0.24f, 0.26f, 0.24f);
        helmet.SetPositionAndRotation(face.position + head.up * 0.07f, head.rotation);
        helmet.localScale = new Vector3(0.29f, 0.20f, 0.31f);
        brim.SetPositionAndRotation(face.position + head.up * 0.065f + head.forward * 0.03f, head.rotation);
        brim.localScale = new Vector3(0.33f, 0.03f, 0.38f);
        chest.SetPositionAndRotation(middle, facing);
        chest.localScale = new Vector3(0.30f, 0.17f, 0.22f);
        belt.SetPositionAndRotation(middle - Vector3.up * 0.06f, facing);
        belt.localScale = new Vector3(0.29f, 0.018f, 0.23f);
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1f : 1f;
            Transform hand = i == 0 ? left : right, mitt = i == 0 ? handL : handR, boot = i == 0 ? bootL : bootR;
            eyes[i].position = face.position + head.forward * 0.112f + head.right * (0.05f * s) + head.up * 0.0f;
            eyes[i].localScale = Vector3.one * 0.035f;
            Vector3 shoulder = middle + Vector3.up * 0.09f + side * (0.13f * s);
            Vector3 elbow = Bend(shoulder, hand.position, 0.36f, side * s - ahead * 0.5f);
            Rod(shoulder, elbow, 0.04f);
            Rod(elbow, hand.position, 0.035f);
            mitt.SetPositionAndRotation(hand.position, hand.rotation);
            mitt.localScale = new Vector3(0.12f, 0.10f, 0.15f);
            boot.SetPositionAndRotation(middle - Vector3.up * 0.18f + side * (0.075f * s), facing);
            boot.localScale = new Vector3(0.11f, 0.09f, 0.18f);
        }
    }
}
