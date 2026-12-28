using UnityEngine;

/// <summary>Lope: a big ash-grey ape that is only a hollow chest, a grin and two long arms dipped in tar.</summary>
public class LopeLook : RodBody
{
    public Material skin;
    public Mesh headMesh, jawMesh, bodyMesh, upperMesh, lowerMesh, handLeft, handRight;
    [Tooltip("1 when a player is Lope. The computer's one is bigger.")] public float size = 1f;

    Transform skull, jaw, torso, handL, handR;
    readonly Transform[] limbs = new Transform[5];
    Vector3 hips;
    float gape, twitch, tilt, nextTwitch;

    void Build()
    {
        skull = Part(headMesh);
        jaw = Part(jawMesh);
        torso = Part(bodyMesh);
        handL = Part(handLeft);
        handR = Part(handRight);
        for (int i = 0; i < limbs.Length; i++) limbs[i] = Part(i % 2 == 1 ? lowerMesh : upperMesh); // the last one is the neck
        if (!ownView) return;
        // Playing as Lope you only see your arms
        foreach (Transform part in new[] { skull, jaw, torso, limbs[4] }) part.gameObject.SetActive(false);
    }

    Transform Part(Mesh mesh)
    {
        Transform part = Shape(mesh.name, PrimitiveType.Cube, skin);
        part.GetComponent<MeshFilter>().sharedMesh = mesh;
        part.localScale = Vector3.one * size;
        return part;
    }

    protected override void Draw()
    {
        if (!skull) Build();
        float dt = Time.deltaTime, k = size;
        Vector3 eyes = head.position, up = Vector3.up;
        Vector3 ahead = Vector3.ProjectOnPlane(head.forward, up);
        ahead = ahead.sqrMagnitude < 1e-4f ? Vector3.forward : ahead.normalized;
        Vector3 side = Vector3.Cross(up, ahead);

        // The head hangs forward, low between the shoulders
        Vector3 chest = eyes - (ahead * 0.17f + up * 0.13f) * k;
        Vector3 wantHips = chest - (ahead * 0.13f + up * 0.27f) * k; // no legs: the torn end swings behind
        hips = placed ? Vector3.Lerp(hips, wantHips, 1f - Mathf.Exp(-dt * 11f)) : wantHips;

        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1f : 1f;
            Transform hand = i == 0 ? left : right, claw = i == 0 ? handL : handR;
            Vector3 shoulder = chest + side * (0.2f * s * k), wrist = hand.position - hand.forward * (0.085f * k);
            Vector3 elbow = Bend(shoulder, wrist, Mathf.Max(0.25f * k, (wrist - shoulder).magnitude * 0.515f), side * (s * 0.8f) - ahead * 0.6f); // nearly straight
            Limb(i * 2, shoulder, elbow, 0.066f * k);
            Limb(i * 2 + 1, elbow, wrist, 0.06f * k);
            claw.SetPositionAndRotation(hand.position, hand.rotation);
        }
        if (ownView) return;

        // Now and then the head snaps to one side
        if (Time.time > nextTwitch)
        {
            nextTwitch = Time.time + Random.Range(0.8f, 4f);
            tilt = Random.value < 0.6f ? Random.Range(-32f, 32f) : 0f;
        }
        twitch = Mathf.Lerp(twitch, tilt, 1f - Mathf.Exp(-dt * 22f));
        gape = Mathf.Lerp(gape, 9f + 5f * Mathf.Sin(Time.time * 2.3f) + 42f * power, 1f - Mathf.Exp(-dt * 12f));
        Quaternion face = head.rotation * Quaternion.Euler(0f, 0f, twitch);
        skull.SetPositionAndRotation(eyes - head.forward * (0.04f * k), face);
        jaw.SetPositionAndRotation(skull.position + face * new Vector3(0f, -0.07f, -0.01f) * k, face * Quaternion.Euler(gape, 0f, 0f));

        Vector3 along = (chest - hips).normalized;
        torso.SetPositionAndRotation(hips, Quaternion.LookRotation(Vector3.ProjectOnPlane(-up, along), along));
        torso.localScale = new Vector3(k, (chest - hips).magnitude / 0.3f, k);
        Limb(4, chest, eyes - (head.forward * 0.1f + head.up * 0.05f) * k, 0.075f * k);
    }

    void Limb(int index, Vector3 a, Vector3 b, float thick)
    {
        Vector3 line = b - a;
        float length = Mathf.Max(line.magnitude, 0.001f);
        limbs[index].SetPositionAndRotation(a, Quaternion.FromToRotation(Vector3.up, line / length));
        limbs[index].localScale = new Vector3(thick, length, thick);
    }
}
