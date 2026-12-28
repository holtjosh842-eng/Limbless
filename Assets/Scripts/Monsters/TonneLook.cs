using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tonne's body: a collapsed building that got up. Broken concrete slabs in a huge hunch, held together by rusty bars,
/// with one work lamp where a face should be. The slabs drag behind and grind, and the cracks glow when a slam is ready.
/// </summary>
public class TonneLook : RodBody
{
    public Material concrete, core, hat;

    class Slab
    {
        public Transform shape;
        public Vector3 at, size;
        public Quaternion turn;
        public float drag;
        public Vector3 now;
    }

    readonly List<Slab> slabs = new List<Slab>();
    readonly Transform[] forearms = new Transform[2], upperArms = new Transform[2], fists = new Transform[2], knuckles = new Transform[6], legs = new Transform[2], soles = new Transform[2];
    readonly Vector3[] feet = new Vector3[2];
    Transform heart, lamp, brow, jaw, helmet, brim;
    Renderer heartShown;
    MaterialPropertyBlock glow;
    bool built;

    static readonly Mesh[] chunks = new Mesh[6];

    void Build()
    {
        built = true;
        for (int i = 0; i < 2; i++)
        {
            upperArms[i] = Chunk(i);
            forearms[i] = Chunk(i + 2);
            fists[i] = Chunk(i + 4);
        }
        for (int i = 0; i < knuckles.Length; i++) knuckles[i] = Chunk(i);
        if (ownView) return;

        // Where each slab sits, measured from the lamp: right, up, forwards.
        Add(0.05f, 0.40f, -0.50f, 1.00f, 0.32f, 0.78f, -14, 5, 6, 9);     // top of the hunch
        Add(-0.12f, 0.68f, -0.64f, 0.62f, 0.26f, 0.52f, -24, 24, -10, 6); // loose slab above it
        Add(0.30f, 0.62f, -0.44f, 0.30f, 0.22f, 0.34f, 10, 40, 16, 5);
        Add(-0.64f, 0.24f, -0.36f, 0.50f, 0.54f, 0.56f, 8, 10, 18, 11);   // shoulders, one bigger
        Add(0.62f, 0.16f, -0.36f, 0.42f, 0.42f, 0.48f, 5, -14, -14, 11);
        Add(-0.23f, -0.12f, -0.18f, 0.40f, 0.52f, 0.20f, 12, 14, 5, 14);  // chest, split down the middle
        Add(0.24f, -0.15f, -0.19f, 0.36f, 0.46f, 0.20f, 10, -18, -8, 14);
        Add(0.02f, 0.02f, -0.84f, 0.86f, 0.70f, 0.20f, -10, 0, 4, 8);     // back
        Add(-0.45f, -0.14f, -0.52f, 0.18f, 0.48f, 0.50f, 0, 8, -6, 12);   // sides
        Add(0.45f, -0.16f, -0.52f, 0.18f, 0.44f, 0.48f, 0, -6, 8, 12);
        Add(0f, -0.43f, -0.46f, 0.62f, 0.20f, 0.50f, 0, 12, 0, 16);       // hips

        heart = Ball("Core", core);
        heartShown = heart.GetComponent<Renderer>();
        glow = new MaterialPropertyBlock();
        lamp = Ball("Lamp", eye);
        brow = Chunk(1);
        jaw = Chunk(3);
        helmet = Ball("Lost Hat", hat);
        brim = Ball("Lost Hat Brim", hat);
        for (int i = 0; i < 2; i++) { legs[i] = Chunk(i + 1); soles[i] = Chunk(i + 3); }
    }

    void Add(float x, float y, float z, float w, float h, float d, float pitch, float yaw, float roll, float drag) =>
        slabs.Add(new Slab { shape = Chunk(slabs.Count), at = new Vector3(x, y, z), size = new Vector3(w, h, d), turn = Quaternion.Euler(pitch, yaw, roll), drag = drag });

    protected override void Draw()
    {
        if (!built) Build();
        Vector3 ahead = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        ahead = ahead.sqrMagnitude < 1e-4f ? Vector3.ProjectOnPlane(head.up, Vector3.up).normalized : ahead.normalized;
        var facing = Quaternion.LookRotation(ahead, Vector3.up);
        Vector3 At(float x, float y, float z) => head.position + facing * new Vector3(x, y, z);

        for (int i = 0; i < 2; i++) Arm(i, i == 0 ? left : right, At(i == 0 ? -0.62f : 0.60f, 0.12f, -0.32f), facing);
        if (ownView) return;

        float dt = Time.deltaTime, spread = power * 0.05f + jolt * 0.12f;
        foreach (Slab slab in slabs)
        {
            // Pushed out from the middle of the body, then dragged after it.
            Vector3 out_ = slab.at - new Vector3(0f, 0f, -0.45f);
            Vector3 want = head.position + facing * (slab.at + out_.normalized * spread);
            slab.now = placed ? want + Vector3.ClampMagnitude(Vector3.Lerp(slab.now, want, 1f - Mathf.Exp(-dt * slab.drag)) - want, 0.09f) : want;
            slab.shape.SetPositionAndRotation(slab.now, facing * slab.turn);
            slab.shape.localScale = slab.size;
        }

        heart.SetPositionAndRotation(At(0f, 0.02f, -0.48f), facing);
        heart.localScale = new Vector3(1.0f, 0.88f, 0.72f);
        glow.SetColor("_EmissionColor", new Color(1f, 0.32f, 0.06f) * (0.12f + 2.2f * power + 3f * jolt));
        heartShown.SetPropertyBlock(glow);

        lamp.SetPositionAndRotation(head.position + head.right * 0.03f + head.forward * 0.05f, head.rotation);
        lamp.localScale = Vector3.one * 0.15f;
        brow.SetPositionAndRotation(head.position + head.up * 0.16f - head.forward * 0.08f, head.rotation * Quaternion.Euler(14f, 6f, -7f));
        brow.localScale = new Vector3(0.44f, 0.14f, 0.36f);
        jaw.SetPositionAndRotation(head.position - head.up * 0.17f - head.forward * 0.08f, head.rotation * Quaternion.Euler(-8f, -5f, 5f));
        jaw.localScale = new Vector3(0.36f, 0.13f, 0.30f);

        // Rusty bars sticking out of the slabs
        Bar(slabs[0], new Vector3(0.40f, 0.3f, 0.1f), new Vector3(0.62f, 0.95f, 0.05f), new Vector3(0.78f, 1.0f, 0.3f));
        Bar(slabs[0], new Vector3(0.25f, 0.3f, -0.3f), new Vector3(0.34f, 1.3f, -0.45f), new Vector3(0.22f, 1.7f, -0.6f));
        Bar(slabs[1], new Vector3(-0.3f, 0.2f, 0f), new Vector3(-0.55f, 1.1f, 0.1f), new Vector3(-0.85f, 1.25f, 0.2f));
        Bar(slabs[3], new Vector3(-0.3f, 0.3f, 0.2f), new Vector3(-0.62f, 0.75f, 0.3f), new Vector3(-0.70f, 1.0f, 0.55f));
        Bar(slabs[7], new Vector3(-0.2f, 0.2f, -0.3f), new Vector3(-0.3f, 0.45f, -1.5f), new Vector3(-0.25f, 0.8f, -2.0f));
        Bar(slabs[7], new Vector3(0.2f, -0.1f, -0.3f), new Vector3(0.26f, 0f, -1.7f), new Vector3(0.40f, -0.3f, -2.1f));

        // The hat of someone who didn't get out of the way
        Slab holds = slabs[4];
        Quaternion tilt = facing * Quaternion.Euler(18f, 20f, -32f);
        helmet.SetPositionAndRotation(holds.now + facing * new Vector3(0.05f, 0.23f, 0.05f), tilt);
        helmet.localScale = new Vector3(0.26f, 0.22f, 0.29f);
        brim.SetPositionAndRotation(helmet.position - tilt * Vector3.up * 0.02f, tilt);
        brim.localScale = new Vector3(0.34f, 0.035f, 0.38f);

        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1f : 1f;
            Vector3 hip = At(0.24f * s, -0.42f, -0.46f);
            Vector3 want = Physics.Raycast(hip, Vector3.down, out RaycastHit hit, 0.8f, 1, QueryTriggerInteraction.Ignore) ? hit.point : hip + Vector3.down * 0.33f;
            if (!placed || (feet[i] - want).sqrMagnitude > 0.22f * 0.22f) feet[i] = want + (placed ? ahead * 0.09f : Vector3.zero);
            Beam(legs[i], hip, feet[i] + Vector3.up * 0.05f, 0.24f, facing);
            soles[i].SetPositionAndRotation(feet[i] + Vector3.up * 0.07f + ahead * 0.05f, facing * Quaternion.Euler(0f, 9f * s, 0f));
            soles[i].localScale = new Vector3(0.32f, 0.15f, 0.40f);
        }
    }

    // Bare rusty bars at the elbow, a broken pillar for a forearm, and a fist of rubble
    void Arm(int i, Transform hand, Vector3 shoulder, Quaternion facing)
    {
        float s = i == 0 ? -1f : 1f;
        Vector3 fist = hand.position + Vector3.up * 0.05f, side = facing * Vector3.right;
        Vector3 elbow = Bend(shoulder, fist, 0.58f, side * s + Vector3.up * 0.25f);
        Vector3 along = (fist - elbow).normalized;
        Beam(upperArms[i], shoulder, Vector3.Lerp(shoulder, elbow, 0.72f), 0.20f, facing);
        Beam(forearms[i], Vector3.Lerp(elbow, fist, 0.18f), fist - along * 0.10f, 0.25f, facing);
        Vector3 across = Vector3.Cross(along, side).normalized;
        for (int k = 0; k < 3; k++)
        {
            Vector3 off = Quaternion.AngleAxis(k * 120f, along) * across * 0.05f;
            Rod(Vector3.Lerp(shoulder, elbow, 0.6f) + off, elbow + off, 0.012f);
            Rod(elbow + off, Vector3.Lerp(elbow, fist, 0.3f) + off, 0.012f);
        }
        Vector3 spike = Vector3.Lerp(elbow, fist, 0.45f) + side * s * 0.10f;
        Rod(spike, spike + side * s * 0.13f - along * 0.10f, 0.010f);

        fists[i].SetPositionAndRotation(fist, hand.rotation);
        fists[i].localScale = new Vector3(0.27f, 0.23f, 0.27f);
        for (int k = 0; k < 3; k++)
        {
            Transform knuckle = knuckles[i * 3 + k];
            knuckle.SetPositionAndRotation(fist + hand.rotation * new Vector3((k - 1) * 0.095f, 0.02f, 0.13f), hand.rotation * Quaternion.Euler(k * 25f, k * 15f, 0f));
            knuckle.localScale = new Vector3(0.095f, 0.13f, 0.12f);
        }
    }

    // Points are measured in half-sizes of the slab they stick out of.
    void Bar(Slab slab, Vector3 a, Vector3 b, Vector3 c)
    {
        Quaternion turn = slab.shape.rotation;
        Vector3 P(Vector3 p) => slab.now + turn * Vector3.Scale(p, slab.size * 0.8f);
        Rod(P(a), P(b), 0.013f);
        Rod(P(b), P(c), 0.013f);
    }

    static void Beam(Transform shape, Vector3 a, Vector3 b, float width, Quaternion facing)
    {
        Vector3 line = b - a;
        Quaternion turn = line.sqrMagnitude < 1e-6f ? facing : Quaternion.FromToRotation(facing * Vector3.up, line) * facing;
        shape.SetPositionAndRotation((a + b) * 0.5f, turn);
        shape.localScale = new Vector3(width, line.magnitude, width);
    }

    Transform Chunk(int kind)
    {
        Transform shape = Shape("Concrete", PrimitiveType.Cube, concrete);
        kind %= chunks.Length;
        if (!chunks[kind]) chunks[kind] = Broken(kind);
        shape.GetComponent<MeshFilter>().sharedMesh = chunks[kind];
        return shape;
    }

    /// <summary>A one metre cube with crooked sides and its corners snapped off.</summary>
    static Mesh Broken(int seed)
    {
        var random = new System.Random(seed * 71 + 5);
        float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
        var points = new List<Vector3>();
        // Every corner becomes three points, one along each edge that meets there.
        var corner = new Vector3[8, 3];
        for (int c = 0; c < 8; c++)
        {
            var sign = new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1);
            var tip = new Vector3(sign.x * R(0.44f, 0.54f), sign.y * R(0.44f, 0.54f), sign.z * R(0.44f, 0.54f));
            float cut = R(0f, 1f) < 0.35f ? R(0.22f, 0.36f) : R(0.04f, 0.12f);
            for (int axis = 0; axis < 3; axis++)
            {
                Vector3 p = tip;
                p[axis] -= sign[axis] * cut * R(0.7f, 1.2f);
                corner[c, axis] = p;
            }
            Face(corner[c, 0], corner[c, 1], corner[c, 2]);
        }
        for (int axis = 0; axis < 3; axis++)
        {
            int u = (axis + 1) % 3, v = (axis + 2) % 3;
            for (int end = 0; end < 2; end++)
            {
                int C(int a, int b) => (end << axis) | (a << u) | (b << v);
                var ring = new[] { corner[C(0, 0), u], corner[C(1, 0), u], corner[C(1, 0), v], corner[C(1, 1), v], corner[C(1, 1), u], corner[C(0, 1), u], corner[C(0, 1), v], corner[C(0, 0), v] };
                Vector3 middle = Vector3.zero;
                foreach (Vector3 p in ring) middle += p / ring.Length;
                for (int i = 0; i < ring.Length; i++) Face(middle, ring[i], ring[(i + 1) % ring.Length]);
            }
        }
        var mesh = new Mesh { name = "Broken Concrete " + seed };
        mesh.SetVertices(points);
        var index = new int[points.Count];
        for (int i = 0; i < index.Length; i++) index[i] = i;
        mesh.SetTriangles(index, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;

        // Flat sides, always facing out from the middle
        void Face(Vector3 a, Vector3 b, Vector3 c)
        {
            bool flip = Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f;
            points.Add(a);
            points.Add(flip ? c : b);
            points.Add(flip ? b : c);
        }
    }
}
