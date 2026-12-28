using UnityEngine;

/// <summary>How other players look: a small site worker with a hard hat, long stretchy sleeves and big gloves, walking on their hands.</summary>
public class SurvivorLook : RodBody
{
    public Material suit, skin, glove, dark, white;
    public Mesh headMesh, bodyMesh, bootMesh, gloveLeft, gloveRight;
    [System.NonSerialized] public Color colour = Color.white;

    Transform face, chest, handL, handR, bootL, bootR;
    Material mine;

    void Build()
    {
        mine = new Material(suit);
        wire = mine; // the sleeves
        face = Part(headMesh, skin, glove, dark, white);
        chest = Part(bodyMesh, mine, glove, dark);
        handL = Part(gloveLeft, glove, mine);
        handR = Part(gloveRight, glove, mine);
        bootL = Part(bootMesh, dark, glove);
        bootR = Part(bootMesh, dark, glove);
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
        mine.SetColor("_BaseColor", colour);
        Vector3 ahead = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        ahead = ahead.sqrMagnitude < 1e-4f ? Vector3.ProjectOnPlane(head.up, Vector3.up).normalized : ahead.normalized;
        var facing = Quaternion.LookRotation(ahead, Vector3.up);
        Vector3 side = facing * Vector3.right, middle = head.position - Vector3.up * 0.29f - ahead * 0.05f;

        face.SetPositionAndRotation(head.position - head.forward * 0.04f, head.rotation);
        face.localScale = Vector3.one;
        chest.SetPositionAndRotation(middle, facing);
        chest.localScale = new Vector3(0.72f, 0.66f, 0.62f);
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1f : 1f;
            Transform hand = i == 0 ? left : right, mitt = i == 0 ? handL : handR, boot = i == 0 ? bootL : bootR;
            Vector3 shoulder = middle + Vector3.up * 0.09f + side * (0.13f * s);
            Vector3 elbow = Bend(shoulder, hand.position, 0.36f, side * s - ahead * 0.5f);
            Rod(shoulder, elbow, 0.04f);
            Rod(elbow, hand.position, 0.035f);
            mitt.SetPositionAndRotation(hand.position, hand.rotation);
            mitt.localScale = Vector3.one;
            boot.SetPositionAndRotation(middle - Vector3.up * 0.18f + side * (0.075f * s), facing);
            boot.localScale = Vector3.one * 0.72f;
        }
    }
}
