using UnityEngine;

/// <summary>Lope: a big pale ape smeared with blood: a hollow chest, a grin, and two long arms that are red to the elbow.</summary>
public class LopeLook : RodBody
{
    public Material skin;
    public Mesh headMesh, jawMesh, bodyMesh, neckMesh, handLeft, handRight;
    [Tooltip("1 when a player is Lope. The computer's one is bigger.")] public float size = 1f;

    [Tooltip("In infection rounds it still wears the hat it had.")] public Mesh[] hats;
    [System.NonSerialized] public int hat = -1;
    Transform cap;
    int capIs = -1;

    /// <summary>For apes that carry something as well.</summary>
    protected virtual void Extra(float k) { }

    Transform skull, jaw, torso, handL, handR;
    Transform neck;
    readonly BentArm[] arms = new BentArm[2];
    Vector3 hips;
    float gape, twitch, tilt, nextTwitch;

    void Build()
    {
        skull = Part(headMesh);
        if (jawMesh) jaw = Part(jawMesh);
        torso = Part(bodyMesh);
        handL = Part(handLeft);
        handR = Part(handRight);
        neck = Part(neckMesh);
        for (int i = 0; i < 2; i++)
            arms[i] = new BentArm(transform, skin, new[] { 0.066f, 0.076f, 0.07f, 0.06f, 0.056f, 0.062f, 0.058f, 0.05f, 0.043f, 0.038f },
                t => Color.Lerp(new Color(0.42f, 0.49f, 0.55f, 0f), Color.Lerp(new Color(0.2f, 0.006f, 0.008f, 0f), new Color(0.07f, 0.002f, 0.003f, 0f), Mathf.InverseLerp(0.6f, 1f, t)), Mathf.Clamp01(Mathf.InverseLerp(0.4f, 0.5f, t) + 0.35f * Mathf.Max(0f, Mathf.Sin(t * 34f)) * Mathf.InverseLerp(0.1f, 0.3f, t))), 0.6f);
        if (!ownView) return;
        // Playing as Lope you only see your arms
        foreach (Transform part in new[] { skull, jaw, torso, neck }) if (part) part.gameObject.SetActive(false);
    }

    void OnDestroy() { foreach (BentArm arm in arms) arm?.Free(); }

    protected Transform Part(Mesh mesh)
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
            Vector3 shoulder = chest + side * (0.17f * s * k), along_ = hand.forward, wrist = hand.position - along_ * (0.04f * k);
            Vector3 elbow = Bend(shoulder, wrist, Mathf.Max(0.25f * k, (wrist - shoulder).magnitude * 0.515f), side * (s * 0.8f) - ahead * 0.5f - along_ * 0.5f); // nearly straight
            arms[i].Pose(shoulder, (side * s + (elbow - shoulder).normalized * 1.3f).normalized, elbow, wrist, along_, k);
            claw.SetPositionAndRotation(hand.position, hand.rotation);
        }
        Extra(k);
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
        if (jaw) jaw.SetPositionAndRotation(skull.position + face * new Vector3(0f, -0.07f, -0.01f) * k, face * Quaternion.Euler(gape, 0f, 0f));

        if (capIs != hat)
        {
            capIs = hat;
            if (cap) Destroy(cap.gameObject);
            cap = hat >= 0 && hats != null && hats.Length > 0 ? Part(hats[hat % hats.Length]) : null;
        }
        if (cap) cap.SetPositionAndRotation(skull.TransformPoint(new Vector3(0.008f, 0.012f, 0f)), face * Quaternion.Euler(0f, 0f, -7f));

        Vector3 along = (chest - hips).normalized;
        torso.SetPositionAndRotation(hips, Quaternion.LookRotation(Vector3.ProjectOnPlane(-up, along), along));
        torso.localScale = new Vector3(k, (chest - hips).magnitude / 0.3f, k);
        Vector3 nape = eyes - (head.forward * 0.1f + head.up * 0.05f) * k, line = nape - chest;
        neck.SetPositionAndRotation(chest, Quaternion.FromToRotation(Vector3.up, line));
        neck.localScale = new Vector3(0.078f * k, line.magnitude, 0.078f * k);
    }
}
