using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// All blood and flesh that is not part of a body: drops, stains that spread, run down walls and dry, bits that fly off, and things
/// that dangle. It outlives the bodies, so a bad corridor stays bad. Same shapes are drawn together, and there is never more than a
/// fixed number of anything, so it stays quick on Quest. Everyone's own copy looks a little different.
/// </summary>
[DefaultExecutionOrder(140)]
public class Gore : MonoBehaviour
{
    // Which shapes are for what, in "stains"
    public const int Pools = 0, Splats = 2, Streaks = 5, Runs = 7, Print = 9, Smear = 10;

    [System.Serializable] public struct Mark { public int kind; public Vector3 at, size; public Quaternion turn; }

    public Material material;
    public Mesh drop, gut, sinew, stump, neck, gash;
    public Mesh[] stains, bits;

    const int MostStains = 420, MostDrops = 260, MostBits = 54, Batch = 125;
    const float Seen = 30f;

    class Stain { public Mark mark; public Vector3 want; public float born, speed; public Collider on; public bool there, real; }
    struct Drip { public Vector3 at, speed; public float radius; public bool there; }
    class Bit { public Vector3 at, speed, spin; public Quaternion turn; public float size, born; public int kind, bounces; public bool there, still; }
    class Rope { public Transform from; public Vector3 place; public Vector3[] at, was; public float link, radius, floor, look; public Mesh mesh; }

    readonly Stain[] stained = new Stain[MostStains];
    readonly Drip[] drips = new Drip[MostDrops];
    readonly Bit[] flung = new Bit[MostBits];
    readonly List<Rope> ropes = new List<Rope>();
    Mark[] old = new Mark[0];
    int nextStain, nextDrip, nextBit, check;
    float nextThud;
    static AudioClip thud;

    class Pile { public Mesh mesh; public int count; public readonly Matrix4x4[] place = new Matrix4x4[Batch]; public readonly float[] wet = new float[Batch]; }
    readonly Dictionary<Mesh, Pile> piles = new Dictionary<Mesh, Pile>();
    readonly List<MaterialPropertyBlock> blocks = new List<MaterialPropertyBlock>();
    int block;

    static Gore here;
    /// <summary>Made the first time somebody bleeds.</summary>
    public static Gore Here
    {
        get
        {
            if (here || !Application.isPlaying) return here;
            var made = Resources.Load<Gore>("Gore");
            return made ? here = Instantiate(made) : null;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Fresh() { here = null; thud = null; }

    void Awake()
    {
        for (int i = 0; i < MostStains; i++) stained[i] = new Stain();
        for (int i = 0; i < MostBits; i++) flung[i] = new Bit();
        thud = Synth.Make("Meat Falls", 0.2f, t => (Random.value * 2f - 1f) * 0.4f * Mathf.Exp(-t * 30f));
    }

    /// <summary>Dried blood that belongs to the map.</summary>
    public void Old(Mark[] marks) => old = marks;

    /// <summary>For tests.</summary>
    public string Count
    {
        get
        {
            int s = 0, d = 0, b = 0;
            foreach (Stain one in stained) if (one.there) s++;
            foreach (Drip one in drips) if (one.there) d++;
            foreach (Bit one in flung) if (one.there) b++;
            return s + " stains, " + d + " drops, " + b + " bits, " + ropes.Count + " ropes, " + old.Length + " old";
        }
    }

    // ---- Making a mess ----

    public void Spray(Vector3 at, Vector3 way, int many, float wild, float thick)
    {
        for (int i = 0; i < many; i++)
        {
            float u = Random.value;
            drips[nextDrip++ % MostDrops] = new Drip { at = at, speed = way * Random.Range(0.35f, 1.15f) + Random.insideUnitSphere * wild, radius = thick * Mathf.Lerp(0.35f, 1.5f, u * u), there = true };
        }
    }

    /// <summary>Something came off: a wave of blood, and pieces of meat and bone.</summary>
    public void Burst(Vector3 at, Vector3 way, float size, int meat)
    {
        Spray(at, way * 2.6f + Vector3.up * 1.6f, 60, 2.1f, 0.0065f * size);
        Spray(at, way * 0.8f + Vector3.up * 0.4f, 26, 1f, 0.0105f * size);
        for (int i = 0; i < meat; i++)
        {
            Bit bit = flung[nextBit++ % MostBits];
            bit.kind = Random.Range(0, bits.Length);
            bit.at = at + Random.insideUnitSphere * (0.05f * size);
            bit.speed = way * Random.Range(0.5f, 2.8f) + Random.insideUnitSphere * 1.7f + Vector3.up * Random.Range(0.8f, 2.4f);
            bit.spin = Random.insideUnitSphere * 700f;
            bit.turn = Random.rotation;
            float u = Random.value;
            bit.size = Mathf.Lerp(0.009f, 0.036f, u * u) * size;
            bit.born = Time.time;
            bit.bounces = 0;
            bit.there = true;
            bit.still = false;
        }
        // Whoever is close gets it on them
        foreach (RodBody one in RodBody.All) if ((one.head.position - at).magnitude < 1.7f * size) one.Soak(0.5f);
    }

    /// <summary>A pool that keeps growing while something bleeds over it.</summary>
    public void Feed(Vector3 above, float by, float most)
    {
        if (!Physics.Raycast(above, Vector3.down, out RaycastHit hit, 0.7f, 1, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.7f) return;
        foreach (Stain one in stained)
        {
            if (!one.there || one.mark.kind >= Splats || (one.mark.at - hit.point).sqrMagnitude > one.want.x * one.want.x * 0.5f + 0.01f) continue;
            float wide = Mathf.Min(most, one.want.x + by / (1f + one.want.x * 5f));
            one.want = new Vector3(Mathf.Max(one.want.x, wide), one.want.y, Mathf.Max(one.want.z, wide * 0.9f));
            one.born = Mathf.Max(one.born, Time.time - 4f);
            return;
        }
        Stain made = Add(Pools + Random.Range(0, 2), hit, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward, 0.05f, 0.05f, 0.05f);
        made.speed = 0.35f;
    }

    /// <summary>A body hit something, or slid along it.</summary>
    public void Hit(Vector3 at, Vector3 normal, Vector3 speed, float size)
    {
        if (!Physics.Raycast(at + normal * 0.15f, -normal, out RaycastHit hit, 0.3f, 1, QueryTriggerInteraction.Ignore)) return;
        Vector3 along = Vector3.ProjectOnPlane(speed, hit.normal);
        bool slid = along.magnitude > 1.2f;
        float wide = Random.Range(0.1f, 0.2f) * size;
        Add(slid ? Smear : Splats + Random.Range(0, 3), hit, along, wide, slid ? wide * Mathf.Clamp(along.magnitude * 0.7f, 1.3f, 3f) : wide, 0.8f);
        if (Mathf.Abs(hit.normal.y) < 0.5f) for (int i = 0; i < 3; i++) RunDown(hit, Random.Range(0.012f, 0.02f) * size, wide);
        Spray(at + normal * 0.03f, normal * 1.4f, 8, 1.2f, 0.011f * size);
    }

    void RunDown(RaycastHit hit, float r, float beside)
    {
        hit.point += Vector3.Cross(hit.normal, Vector3.up) * Random.Range(-beside, beside) * 0.6f;
        Stain one = Add(Runs + Random.Range(0, 2), hit, Vector3.down, r * 3f, r * 7f, 0.4f);
        one.want.z = r * Random.Range(16f, 42f);
        one.speed = Random.Range(0.25f, 0.6f);
    }

    Stain Add(int kind, RaycastHit hit, Vector3 along, float wide, float far, float start)
    {
        Stain one = stained[nextStain++ % MostStains];
        along = Vector3.ProjectOnPlane(along, hit.normal);
        if (along.sqrMagnitude < 1e-5f) along = Vector3.Cross(hit.normal, Mathf.Abs(hit.normal.x) > 0.7f ? Vector3.up : Vector3.right);
        // Each a hair higher than the last, so they never flicker through each other
        one.mark = new Mark { kind = kind, at = hit.point + hit.normal * (0.0015f + nextStain % 24 * 0.00022f), turn = Quaternion.LookRotation(along, hit.normal) };
        one.want = new Vector3(wide, 0.004f, far);
        one.mark.size = new Vector3(wide * start, 0.004f, far * start);
        one.born = Time.time;
        one.speed = 9f;
        one.on = hit.collider;
        one.there = true;
        return one;
    }

    void Land(Drip drip, RaycastHit hit)
    {
        float r = drip.radius;
        if (r < 0.0045f && Random.value < 0.6f) return;
        if (hit.normal.y > 0.7f)
            foreach (Stain one in stained) // straight into a pool that is already there
                if (one.there && one.mark.kind < Splats && (one.mark.at - hit.point).sqrMagnitude < one.mark.size.x * one.mark.size.x * 0.4f) { one.want += new Vector3(1f, 0f, 1f) * (r * 0.05f); return; }
        if (Random.value < 0.55f) // drops that fall on wet spots join them
            foreach (Stain one in stained)
                if (one.there && one.mark.kind >= Splats && one.mark.kind < Runs && (one.mark.at - hit.point).sqrMagnitude < one.want.x * one.want.x * 0.5f) { if (one.want.x < 0.13f) one.want += new Vector3(1f, 0f, 1f) * (r * 0.5f); return; }
        float wide = r * Random.Range(3.2f, 7f), steep = Mathf.Abs(Vector3.Dot(drip.speed.normalized, hit.normal));
        Vector3 along = Vector3.ProjectOnPlane(drip.speed, hit.normal);
        if (Mathf.Abs(hit.normal.y) < 0.5f && r > 0.0065f && Random.value < 0.45f) { RunDown(hit, r, 0f); Add(Splats + Random.Range(0, 3), hit, Random.onUnitSphere, wide * 0.8f, wide * 0.8f, 0.7f); }
        else if (steep < 0.6f) Add(Streaks + Random.Range(0, 2), hit, along, wide * 0.7f, wide * Mathf.Lerp(2.6f, 1.2f, steep / 0.6f), 0.7f);
        else Add(Splats + Random.Range(0, 3), hit, Random.onUnitSphere, wide, wide * Random.Range(0.8f, 1.2f), 0.7f);
    }

    /// <summary>Something soft that hangs from a body part.</summary>
    public void Hang(Transform from, Vector3 place, Vector3 way, float length, int links, float radius, bool guts)
    {
        if (ropes.Count >= 34) ropes.RemoveAt(0);
        var rope = new Rope { from = from, place = place, at = new Vector3[links + 1], was = new Vector3[links + 1], link = length / links, radius = radius, mesh = guts ? gut : sinew };
        Vector3 at = from.TransformPoint(place);
        for (int i = 0; i <= links; i++)
        {
            rope.at[i] = at + way * (rope.link * 0.35f * i) + Random.insideUnitSphere * (radius * (guts ? 5f : 1.5f));
            rope.was[i] = rope.at[i] - way * (0.02f * i / links);
        }
        rope.floor = at.y - 50f;
        ropes.Add(rope);
    }

    // ---- Every frame ----

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (dt > 0f) { MoveDrips(dt); MoveBits(dt); MoveRopes(dt); MoveStains(dt); }
        Draw();
    }

    void MoveDrips(float dt)
    {
        for (int i = 0; i < MostDrops; i++)
        {
            if (!drips[i].there) continue;
            Drip d = drips[i];
            Vector3 step = (d.speed += Vector3.down * (9.8f * dt)) * dt;
            if (Physics.Raycast(d.at, step, out RaycastHit hit, step.magnitude + 0.01f, 1, QueryTriggerInteraction.Ignore)) { d.there = false; Land(d, hit); }
            else d.at += step;
            if (d.speed.y < -25f) d.there = false; // fell out of the map
            drips[i] = d;
        }
    }

    void MoveBits(float dt)
    {
        foreach (Bit b in flung)
        {
            if (!b.there || b.still) continue;
            Vector3 step = (b.speed += Vector3.down * (9.8f * dt)) * dt;
            float r = b.size * 0.6f;
            if (Physics.Raycast(b.at, step, out RaycastHit hit, step.magnitude + r, 1, QueryTriggerInteraction.Ignore))
            {
                b.at = hit.point + hit.normal * r;
                float hard = -Vector3.Dot(b.speed, hit.normal);
                b.speed = Vector3.ProjectOnPlane(b.speed, hit.normal) * 0.45f + hit.normal * (hard * 0.14f);
                b.spin *= 0.35f;
                if (b.bounces++ < 2)
                {
                    float wide = b.size * Random.Range(1.6f, 2.8f);
                    Add(b.speed.magnitude > 0.7f ? Smear : Splats + Random.Range(0, 3), hit, b.speed, wide, wide * 1.4f, 0.7f);
                    if (b.size > 0.02f && Time.time > nextThud) { nextThud = Time.time + 0.09f; Sounds.At(thud, b.at, Mathf.Clamp01(hard * 0.16f), 12f); }
                }
                if (hit.normal.y > 0.6f && (b.speed.magnitude < 0.35f || b.bounces > 5)) b.still = true;
            }
            else b.at += step;
            b.turn = Quaternion.Normalize(Quaternion.Euler(b.spin * dt) * b.turn); // tiny errors add up otherwise
            if (b.speed.y < -25f) b.there = false;
        }
    }

    void MoveRopes(float dt)
    {
        for (int k = ropes.Count - 1; k >= 0; k--)
        {
            Rope rope = ropes[k];
            if (!rope.from) { ropes.RemoveAt(k); continue; }
            Vector3 top = rope.from.TransformPoint(rope.place);
            if (Time.time > rope.look)
            {
                rope.look = Time.time + 0.12f;
                rope.floor = Physics.Raycast(top + Vector3.up * 0.1f, Vector3.down, out RaycastHit hit, 3f, 1, QueryTriggerInteraction.Ignore) ? hit.point.y : top.y - 50f;
            }
            int n = rope.at.Length;
            if ((rope.at[0] - top).sqrMagnitude > 1f) { Vector3 jump = top - rope.at[0]; for (int i = 0; i < n; i++) { rope.at[i] += jump; rope.was[i] += jump; } }
            for (int i = 1; i < n; i++)
            {
                bool down = rope.at[i].y < rope.floor + rope.radius * 1.3f;
                Vector3 go = (rope.at[i] - rope.was[i]) * (down ? 0.5f : 0.965f);
                rope.was[i] = rope.at[i];
                rope.at[i] += go + Vector3.down * (9.8f * dt * dt);
            }
            for (int pass = 0; pass < 5; pass++)
            {
                rope.at[0] = top;
                for (int i = 1; i < n; i++)
                {
                    Vector3 gap = rope.at[i] - rope.at[i - 1];
                    float far = Mathf.Max(gap.magnitude, 1e-4f);
                    Vector3 fix = gap * ((far - rope.link) / far * (i == 1 ? 1f : 0.5f));
                    rope.at[i] -= fix;
                    if (i > 1) rope.at[i - 1] += fix;
                    if (rope.at[i].y < rope.floor + rope.radius) rope.at[i].y = rope.floor + rope.radius;
                }
            }
        }
    }

    void MoveStains(float dt)
    {
        for (int i = 0; i < 24; i++) // a door that opened, or a wall that broke, takes its stains along
        {
            Stain one = stained[check++ % MostStains];
            if (one.there && (!one.on || !one.on.enabled || !one.on.gameObject.activeInHierarchy)) one.there = false;
        }
        foreach (Stain one in stained) if (one.there) one.mark.size = Vector3.Lerp(one.mark.size, one.want, 1f - Mathf.Exp(-dt * one.speed));
    }

    // ---- Drawing ----

    void Put(Mesh mesh, Vector3 at, Quaternion turn, Vector3 size, float wet)
    {
        if (!piles.TryGetValue(mesh, out Pile pile)) piles[mesh] = pile = new Pile { mesh = mesh };
        pile.place[pile.count] = Matrix4x4.TRS(at, turn, size);
        pile.wet[pile.count++] = wet;
        if (pile.count == Batch) Show(pile);
    }

    static readonly int Wet = Shader.PropertyToID("_Wet");

    void Show(Pile pile)
    {
        if (pile.count == 0) return;
        if (block == blocks.Count) blocks.Add(new MaterialPropertyBlock());
        MaterialPropertyBlock with = blocks[block++];
        with.SetFloatArray(Wet, pile.wet);
        var how = new RenderParams(material) { matProps = with, worldBounds = new Bounds(Vector3.zero, Vector3.one * 600f), receiveShadows = true };
        Graphics.RenderMeshInstanced(how, pile.mesh, 0, pile.place, pile.count);
        pile.count = 0;
    }

    void Draw()
    {
        Camera eye = Camera.main;
        if (!eye) return;
        Vector3 from = eye.transform.position, ahead = eye.transform.forward;
        bool Near(Vector3 at, float r) { Vector3 to = at - from; return to.sqrMagnitude < Seen * Seen && Vector3.Dot(to, ahead) > -r; }
        block = 0;
        float now = Time.time;
        foreach (Mark one in old) if (Near(one.at, one.size.z)) Put(stains[one.kind], one.at, one.turn, one.size, 0.1f);
        foreach (Stain one in stained)
        {
            if (!one.there || !Near(one.mark.at, one.mark.size.z)) continue;
            if (one.mark.size.z < 0.07f && (one.mark.at - from).sqrMagnitude > 100f) continue; // too small to see from there
            float thick = one.mark.kind < Splats ? 2.5f : 1f; // pools stay wet longer
            Put(stains[one.mark.kind], one.mark.at, one.mark.turn, one.mark.size, Mathf.Lerp(1f, 0.12f, (now - one.born - 25f * thick) / (70f * thick)));
        }
        foreach (Drip d in drips) if (d.there && Near(d.at, 1f)) Put(drop, d.at, Quaternion.LookRotation(d.speed), new Vector3(d.radius, d.radius, d.radius * (1.3f + 0.75f * Mathf.Min(d.speed.magnitude, 6f))), 1f);
        foreach (Bit b in flung) if (b.there && Near(b.at, 1f)) Put(bits[b.kind], b.at, b.turn, Vector3.one * b.size, Mathf.Lerp(1f, 0.35f, (now - b.born - 40f) / 90f));
        foreach (Rope rope in ropes)
        {
            if (!Near(rope.at[0], 1.5f)) continue;
            int n = rope.at.Length - 1;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = rope.at[i], line = rope.at[i + 1] - a;
                float r = rope.radius * (rope.mesh == gut ? 1f + 0.1f * Mathf.Sin(i * 1.3f) : 1f - 0.75f * i / n);
                if (line.sqrMagnitude > 1e-8f) Put(rope.mesh, a + line * 0.5f, Quaternion.LookRotation(line), new Vector3(r, r, line.magnitude), 1f);
            }
        }
        foreach (Pile pile in piles.Values) Show(pile);
    }
}
