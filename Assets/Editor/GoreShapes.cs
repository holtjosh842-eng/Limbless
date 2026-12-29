using System;
using UnityEditor;
using UnityEngine;
using static Sculpt;

/// <summary>Sculpts blood, flesh and bone, and puts them together in Resources/Gore.</summary>
public static class GoreShapes
{
    static readonly Color Thick = Paint("#420304"), Thin = Paint("#700807"), Muscle = Paint("#6E100E"), Dark = Paint("#2E0304"), Fibre = Paint("#94352C"), Fat = Paint("#A8764C"), Bone = Paint("#D9CBAA"), Marrow = Paint("#6B1A14"), Gut = Paint("#8E4A42"), Vein = Paint("#5C1A2A");
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, Mathf.Clamp01(t));
    // The same bumps every time
    static float Bumpy(Vector3 p, float f, float seed = 0f) => (Mathf.Sin(p.x * f + seed + Mathf.Sin(p.y * f * 0.8f) * 1.6f) + Mathf.Sin(p.y * f * 1.1f + seed * 2f + Mathf.Sin(p.z * f * 0.9f) * 1.4f) + Mathf.Sin(p.z * f * 0.95f + seed * 3f + Mathf.Sin(p.x * f * 1.2f) * 1.5f)) / 3f;

    // Bundles of muscle seen from the end: dark lines between paler strings
    static Color Meat(Vector3 p, float f)
    {
        float lines = Mathf.Abs(Mathf.Sin(p.x * f + Mathf.Sin(p.y * f * 0.45f) * 2f)), clumps = Bumpy(p, f * 0.35f, 4f) * 0.5f + 0.5f;
        return Mix(Mix(Dark, Muscle, lines * 1.5f), Fibre, (lines - 0.72f) * 2f * clumps);
    }

    /// <summary>Where something came off. Forward is outwards, about one unit in radius: torn skin, a line of fat, muscle in bundles, and a broken bone.</summary>
    static void Torn(Sculpt kit, bool bone)
    {
        kit.Skin(p =>
        {
            float a = Mathf.Atan2(p.y, p.x), ragged = 0.1f * Mathf.Sin(a * 5f + 0.6f) + 0.07f * Mathf.Sin(a * 11f + 1f) + 0.04f * Mathf.Sin(a * 19f), r = new Vector2(p.x, p.y).magnitude;
            float d = Egg(p, V(0, 0, -0.14f), V(1.02f + ragged, 1.02f + ragged, 0.42f)) + 0.035f * Bumpy(p, 11f);
            d = Join(d, Mathf.Max(Mathf.Abs(r - 0.94f - ragged) - 0.09f, Mathf.Abs(p.z - 0.1f - ragged * 1.6f) - 0.16f), 0.08f); // skin curling away
            d = Carve(d, Egg(p, V(0, 0, 0.34f), V(0.62f, 0.62f, 0.2f)), 0.12f);
            for (int i = 0; i < 9; i++) // torn strings of muscle, all different
            {
                float b = i * 2.4f + 0.4f, out_ = 0.35f + 0.09f * (i % 5), far = 0.22f + 0.17f * (i * 7 % 5) / 2f;
                var root = V(Mathf.Cos(b) * out_, Mathf.Sin(b) * out_, 0f);
                var tip = root * (1.05f + 0.1f * (i % 3)) + V(0.05f * Mathf.Sin(i * 3f), -0.16f * far, far);
                d = Join(d, Stick(p, root, tip, 0.13f, 0.025f), 0.1f);
            }
            return d;
        }, p =>
        {
            float a = Mathf.Atan2(p.y, p.x), r = new Vector2(p.x, p.y).magnitude - 0.1f * Mathf.Sin(a * 5f + 0.6f) - 0.05f * Mathf.Sin(a * 11f + 1f);
            Color c = Meat(p, 15f);
            c = Mix(c, Fat, Inside(Mathf.Abs(r - 0.83f) - 0.055f + 0.05f * Bumpy(p, 9f, 2f), 0.05f) * 0.55f);
            c = Mix(c, Thick, Inside(0.95f - r, 0.05f)); // blood-soaked skin
            return Mix(c, Thick, Bumpy(p, 5f, 7f) * 1.7f - 0.35f);
        }, -1.4f * Vector3.one, 1.4f * Vector3.one, 0.118f, 0f);
        if (!bone) return;
        // Snapped, with a jagged end and the red inside showing
        kit.Skin(p =>
        {
            float a = Mathf.Atan2(p.y, p.x), end = 0.66f + 0.14f * Mathf.Sin(a * 3f + 1f) + 0.08f * Mathf.Sin(a * 7f), r = new Vector2(p.x - 0.03f, p.y).magnitude;
            float d = Mathf.Max(r - 0.235f - 0.03f * Mathf.Sin(a * 2f), Mathf.Max(p.z - end, -0.3f - p.z));
            return Mathf.Max(d, 0.125f - r + Mathf.Max(0f, 0.35f - p.z) * 3f);
        }, p => Mix(Mix(Bone, Thick, 0.95f - p.z * 1.7f + 0.5f * Bumpy(p, 9f)), Marrow, Inside(new Vector2(p.x - 0.03f, p.y).magnitude - 0.16f, 0.03f)), V(-0.36f, -0.36f, -0.36f), V(0.42f, 0.36f, 0.95f), 0.075f, 0f);
    }

    static Mesh Stump => Get("Gore Stump", kit => Torn(kit, true));

    /// <summary>Under a pulled-off head: part of the spine came along.</summary>
    static Mesh Neck => Get("Gore Neck", kit =>
    {
        Torn(kit, false);
        for (int i = 0; i < 6; i++)
        {
            float z = 0.12f + i * 0.285f * (1f - i * 0.045f), k = 1f - i * 0.075f, bend = i * i * 0.022f;
            var mid = V(0.03f * Mathf.Sin(i * 2f), -bend, z);
            kit.Skin(p =>
            {
                float d = Egg(p, mid, V(0.2f, 0.17f, 0.14f) * k);
                d = Join(d, Stick(p, mid, mid + V(0, 0.33f, 0.09f) * k, 0.07f * k, 0.03f), 0.06f); // the knobs along the back
                foreach (float s in new[] { -1f, 1f }) d = Join(d, Stick(p, mid, mid + V(s * 0.33f, 0.06f, 0.04f) * k, 0.065f * k, 0.035f), 0.06f);
                return d;
            }, p => Mix(Bone, Thick, 0.42f + 0.8f * Bumpy(p, 8f, i) + (0.3f - i * 0.05f)), mid - V(0.44f, 0.28f, 0.2f), mid + V(0.44f, 0.44f, 0.24f), 0.085f, 0f);
            kit.Ball(mid + V(0, 0, 0.145f * k), V(0.15f, 0.13f, 0.1f) * k, Mix(Gut, Thick, 0.4f), 10); // the soft part in between
        }
        kit.Skin(p => { float d = 9f; for (int i = 0; i < 4; i++) d = Mathf.Min(d, Stick(p, V(0.2f * Mathf.Cos(i * 1.7f), -0.16f + 0.1f * Mathf.Sin(i * 1.7f), 0.1f), V(0.12f * Mathf.Cos(i * 1.7f + 0.8f), -0.3f - 0.05f * i, 0.8f + 0.22f * i), 0.06f, 0.02f)); return d; },
            p => Mix(Muscle, Thick, 0.5f + Bumpy(p, 7f)), V(-0.4f, -0.65f, 0f), V(0.4f, 0.15f, 1.65f), 0.075f, 0f);
    });

    /// <summary>A belly torn open: a dark hole with a ragged edge and wet lumps inside.</summary>
    static Mesh Gash => Get("Gore Gash", kit => kit.Skin(p =>
    {
        float a = Mathf.Atan2(p.y, p.x), ragged = 0.12f * Mathf.Sin(a * 4f + 2f) + 0.07f * Mathf.Sin(a * 9f) + 0.04f * Mathf.Sin(a * 17f);
        float d = Egg(p, V(0, 0, -0.2f), V(1.12f + ragged, 0.86f + ragged, 0.42f));
        d = Carve(d, Egg(p, V(0, 0, 0.27f), V(0.8f + ragged, 0.56f + ragged, 0.36f)), 0.08f);
        for (int i = 0; i < 6; i++) d = Join(d, Egg(p, V(0.5f * Mathf.Cos(i * 2.1f), 0.27f * Mathf.Sin(i * 2.1f + 0.7f), -0.2f), V(0.25f, 0.17f, 0.2f)), 0.05f);
        return d + 0.02f * Bumpy(p, 13f);
    }, p =>
    {
        float inside = Inside(Egg(p, V(0, 0, 0.1f), V(0.84f, 0.6f, 0.5f)), 0.1f), rim = new Vector2(p.x / 1.12f, p.y / 0.86f).magnitude;
        Color c = Mix(Mix(Meat(p, 12f), Fat, Inside(Mathf.Abs(rim - 0.84f) - 0.05f, 0.05f) * 0.8f), Mix(Gut, Vein, 0.55f + Bumpy(p, 7f, 3f)), inside * 0.8f);
        return Mix(Mix(c, Thick, Bumpy(p, 5f, 1f) * 1.6f), Dark, inside * Mathf.InverseLerp(0.05f, -0.45f, p.z));
    }, V(-1.45f, -1.2f, -0.75f), V(1.45f, 1.2f, 0.45f), 0.125f, 0f));

    static Mesh Chunk(int n) => Get("Gore Bit " + n, kit => kit.Skin(p =>
    {
        Vector3 r = n == 0 ? V(1f, 0.55f, 0.75f) : n == 1 ? V(0.6f, 0.45f, 1.15f) : V(0.85f, 0.4f, 0.95f);
        float d = Egg(p, Vector3.zero, r) + 0.16f * Bumpy(p, 4.5f, n * 2f + 1f) + 0.06f * Bumpy(p, 10f, n);
        d = Join(d, Stick(p, V(0.3f, 0, 0.4f), V(0.75f - n * 0.4f, -0.2f, 1.15f), 0.15f, 0.04f), 0.15f);
        return Join(d, Stick(p, V(-0.3f, 0, -0.4f), V(-0.8f + n * 0.3f, 0.2f, -1.05f), 0.13f, 0.03f), 0.15f);
    }, p => Mix(Mix(Meat(p, 9f + n * 2f), Fat, (Bumpy(p, 3.2f, n * 5f + 2f) - 0.35f) * 4f), Thick, Bumpy(p, 4f, n + 6f) * 1.5f - 0.1f), -1.45f * Vector3.one, 1.45f * Vector3.one, 0.27f, 0f));

    static Mesh Shard => Get("Gore Bone Bit", kit => kit.Skin(p =>
    {
        float a = Mathf.Atan2(p.y, p.x), r = new Vector2(p.x, p.y).magnitude;
        float d = Mathf.Max(r - 0.3f - 0.05f * Mathf.Sin(a * 2f), Mathf.Max(p.z - 0.9f + 0.3f * Mathf.Sin(a * 2f + 1f), -0.95f - p.z + 0.25f * Mathf.Sin(a * 3f)));
        return Mathf.Max(d, -(p.y + 0.12f + 0.1f * p.z)); // split lengthways
    }, p => Mix(Bone, Thick, 0.25f + 1.1f * Bumpy(p, 5f, 3f) + Mathf.Max(0f, -p.z)), V(-0.5f, -0.4f, -1.3f), V(0.5f, 0.5f, 1.3f), 0.17f, 0f));

    static Mesh Lump => Get("Gore Lump", kit => kit.Skin(p => Join(Egg(p, V(0.1f, 0, 0), V(0.95f, 0.55f, 0.7f)), Egg(p, V(-0.55f, 0.05f, 0.35f), V(0.5f, 0.42f, 0.5f)), 0.25f) + 0.03f * Bumpy(p, 6f),
        p => Mix(Mix(Paint("#5A0F16"), Vein, Bumpy(p, 5f)), Thick, 0.3f + Bumpy(p, 3f, 5f)), -1.4f * Vector3.one, 1.4f * Vector3.one, 0.29f, 0f));

    // ---- Stains: flat, up is y, and a bit higher in the middle ----

    static Mesh Stain(string name, Action<Sculpt> build) => Get(name, build);
    static void Blot(Sculpt kit, Vector3 mid, float rx, float rz, int points, float seed, float rough) => kit.Flat(mid, a => 1f + rough * (0.5f * Mathf.Sin(a * 3f + seed) + 0.35f * Mathf.Sin(a * 5f + seed * 2.3f) + 0.25f * Mathf.Sin(a * 8f + seed * 4.1f)), rx, rz, points, Thick, Thin);

    static Mesh Pool(int n) => Stain("Gore Pool " + n, kit => { Blot(kit, Vector3.zero, 0.92f, 0.86f, 40, 1f + n * 3f, 0.2f); Blot(kit, V(0.98f, 0, 0.45f - n), 0.05f, 0.07f, 9, n, 0.1f); });

    static Mesh Splat(int n) => Stain("Gore Splat " + n, kit =>
    {
        // Thrown outwards from the middle in thin spikes, with loose drops past the ends
        float Spike(float a, float at, float wide, float far) { float d = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, at)) / wide; return far * Mathf.Exp(-d * d); }
        kit.Flat(Vector3.zero, a =>
        {
            float r = 0.6f + 0.05f * Mathf.Sin(a * 2f + n * 2f) + 0.035f * Mathf.Sin(a * 5f + n) + 0.02f * Mathf.Sin(a * 9f + n * 2f);
            for (int i = 0; i < 9; i++) { float k = Mathf.Abs(Mathf.Sin(i * 2.7f + n * 1.9f)); r += Spike(a, i * 40f + 17f * Mathf.Sin(i * 5f + n * 3f), 5.5f, 0.02f + 0.2f * k * k * k); }
            return r;
        }, 1f, 1f, 48, Thick, Thin);
        for (int i = 0; i < 8; i++)
        {
            float a = (i * 40f + 17f * Mathf.Sin(i * 5f + n * 3f)) * Mathf.Deg2Rad, r = 0.86f + 0.42f * Mathf.Abs(Mathf.Sin(i * 4.3f + n)), k = 0.022f + 0.04f * Mathf.Abs(Mathf.Sin(i * 3.1f + n * 2f));
            Blot(kit, V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), k, k, 7, i, 0.08f);
        }
    });

    static Mesh Streak(int n) => Stain("Gore Streak " + n, kit =>
    {
        // Hit at a slant: a long drop pointing the way it went, and smaller ones ahead of it
        kit.Flat(V(0, 0, -0.35f), a => { float up = Mathf.Max(0f, Mathf.Sin(a)); return 1f + 1.1f * Mathf.Pow(up, 14f) + 0.08f * Mathf.Sin(a * 6f + n); }, 0.34f, 0.5f, 30, Thick, Thin);
        for (int i = 0; i < 8; i++)
        {
            float z = 0.35f + 0.11f * i, x = (0.1f + 0.05f * i) * Mathf.Sin(i * 2.6f + n * 1.7f), k = 0.05f - 0.004f * i;
            Blot(kit, V(x, 0, z), k * 0.75f, k * 1.9f, 8, i, 0.05f);
        }
    });

    static Mesh Run(int n) => Stain("Gore Run " + n, kit =>
    {
        // Runs downwards: narrow, uneven, with a heavy drop at the end
        float Wide(float t) => (0.2f + 0.1f * Mathf.Sin(t * 9f + n * 2f) + 0.05f * Mathf.Sin(t * 23f)) * Mathf.Lerp(1.25f, 0.7f, t);
        kit.Strip(16, t => V(0.09f * Mathf.Sin(t * 5f + n * 2f), 0, t), t => t > 0.9f ? 0.34f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((t - 0.93f) / 0.07f, 2f))) : t < 0.05f ? Wide(t) * t * 20f : Wide(t), Thick, Thin);
        if (n == 1) kit.Strip(9, t => V(0.42f - 0.05f * t, 0, t * 0.55f), t => 0.1f * Mathf.Sqrt(Mathf.Clamp01(t * 6f)) * (t > 0.92f ? 0.5f : 1f), Thick, Thin);
    });

    /// <summary>A hand that slid. Forward is where the fingers point.</summary>
    static Mesh Print => Stain("Gore Print", kit =>
    {
        Blot(kit, V(0, 0, -0.3f), 0.46f, 0.44f, 18, 2f, 0.12f);
        foreach (var (x, z, turn) in new[] { (-0.34f, 0.42f, -0.1f), (-0.02f, 0.55f, 0f), (0.31f, 0.43f, 0.1f), (0.64f, -0.18f, 0.5f) })
        {
            Blot(kit, V(x, 0, z), 0.125f, 0.37f, 13, x * 9f, 0.1f); // long fingers, pressed flat
            Blot(kit, V(x * 0.8f, 0, z - 0.36f), 0.1f, 0.14f, 9, x * 5f, 0.2f);
            kit.Strip(6, t => V(x - turn * 0.3f, 0, z) + V(-turn * 0.4f, 0, -1f) * (0.2f + t * (0.75f + 0.3f * Mathf.Sin(x * 11f))), t => 0.055f * (1f - t), Thin, Thin);
        }
    });

    static Mesh Smeared => Stain("Gore Smear", kit =>
    {
        // Wiped along the floor: solid at the start, broken lines at the end
        for (int i = 0; i < 9; i++)
        {
            float x = -0.72f + 0.18f * i, far = 0.75f + 0.6f * Mathf.Abs(Mathf.Sin(i * 2.9f)), from = -0.75f + 0.18f * Mathf.Abs(Mathf.Sin(i * 1.7f));
            kit.Strip(9, t => V(x + 0.04f * Mathf.Sin(t * 6f + i), 0, from + t * far), t => 0.115f * Mathf.Sqrt(Mathf.Clamp01(t * 9f)) * (1f - t * t) * (0.8f + 0.3f * Mathf.Sin(t * 14f + i * 2f)), Thin, Thin);
        }
        Blot(kit, V(0, 0, -0.5f), 0.7f, 0.3f, 24, 5f, 0.25f);
    });

    static Mesh Get(string name, Action<Sculpt> build)
    {
        var kit = new Sculpt();
        build(kit);
        return kit.Save("Assets/Models/" + name + ".asset");
    }

    [MenuItem("VR Game/Make Gore")]
    public static string Make()
    {
        const string at = "Assets/Materials/Gym/Gore.mat", prefab = "Assets/Resources/Gore.prefab";
        var material = AssetDatabase.LoadAssetAtPath<Material>(at);
        var shader = Shader.Find("VR Game/Gore");
        if (!material) AssetDatabase.CreateAsset(material = new Material(shader), at);
        material.shader = shader;
        material.SetTexture("_Strokes", GymBuilder.Fur.GetTexture("_Strokes"));
        material.enableInstancing = true; // also keeps that part of the shader in the Quest build
        EditorUtility.SetDirty(material);

        var gore = new GameObject("Gore").AddComponent<Gore>();
        gore.material = material;
        gore.drop = Get("Gore Drop", kit => kit.Lathe(V(0, 0, -1f), V(0, 0, 1f), 7, t => Thin, 0f, (0f, 0f), (0.3f, 0.2f), (0.72f, 0.5f), (1f, 0.74f), (0.75f, 0.93f), (0f, 1f)));
        (gore.stump, gore.neck, gore.gash) = (Stump, Neck, Gash);
        gore.bits = new[] { Chunk(0), Chunk(1), Chunk(2), Lump, Shard };
        gore.stains = new[] { Pool(0), Pool(1), Splat(0), Splat(1), Splat(2), Streak(0), Streak(1), Run(0), Run(1), Print, Smeared };
        gore.gut = Get("Gore Gut", kit => kit.Lathe(V(0, 0, -0.62f), V(0, 0, 0.62f), 9, t => Mix(Gut, Mix(Vein, Thick, 0.6f), 0.3f + 0.3f * Mathf.Sin(t * 3.1f)), 0f, (0.8f, 0f), (0.98f, 0.12f), (1f, 0.5f), (0.98f, 0.88f), (0.8f, 1f)));
        gore.sinew = Get("Gore Sinew", kit => kit.Lathe(V(0, 0, -0.55f), V(0, 0, 0.55f), 5, t => Mix(Muscle, Thick, 0.6f * t), 0f, (0.95f, 0f), (1.05f, 0.5f), (0.85f, 1f)));
        PrefabUtility.SaveAsPrefabAsset(gore.gameObject, prefab);
        string report = "";
        foreach (Mesh mesh in new[] { gore.drop, gore.stump, gore.neck, gore.gash, gore.gut, gore.sinew }) report += mesh.name + " " + mesh.triangles.Length / 3 + ", ";
        foreach (Mesh mesh in gore.bits) report += mesh.name + " " + mesh.triangles.Length / 3 + ", ";
        foreach (Mesh mesh in gore.stains) report += mesh.name + " " + mesh.triangles.Length / 3 + ", ";
        UnityEngine.Object.DestroyImmediate(gore.gameObject);
        AssetDatabase.SaveAssets();
        return report;
    }

    // ---- What was there before you ----

    /// <summary>Dried blood about the map: a pool where somebody lay, the trail they were dragged along, hands on the wall.</summary>
    public static void Before(Vector3[] spots, Vector3 start)
    {
        var random = new System.Random(66);
        float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
        var marks = new System.Collections.Generic.List<Gore.Mark>();
        Physics.SyncTransforms();
        bool Solid(Vector3 from, Vector3 way, float far, out RaycastHit hit) => Physics.Raycast(from, way, out hit, far, 1, QueryTriggerInteraction.Ignore) && !hit.collider.GetComponentInParent<WeakWall>() && !hit.collider.GetComponentInParent<Shutter>() && !hit.collider.GetComponentInParent<Rigidbody>();
        void Add(int kind, RaycastHit hit, Vector3 along, float wide, float far)
        {
            along = Vector3.ProjectOnPlane(along, hit.normal);
            if (along.sqrMagnitude < 1e-4f) along = Vector3.Cross(hit.normal, Vector3.up);
            marks.Add(new Gore.Mark { kind = kind, at = hit.point + hit.normal * (0.0008f + marks.Count % 9 * 0.0001f), turn = Quaternion.LookRotation(along, hit.normal), size = new Vector3(wide, 0.003f, far) });
        }
        int n = 0;
        foreach (Vector3 spot in spots)
        {
            if (n++ % 2 == 1) continue; // not everywhere, or it stops being scary
            Vector3 at = spot + Vector3.up * 0.7f;
            float turn = R(0f, 360f);
            Vector3 way = Quaternion.Euler(0f, turn, 0f) * Vector3.forward;
            if (!Solid(at, Vector3.down, 1.5f, out RaycastHit floor) || floor.normal.y < 0.9f) continue;
            float wide = R(0.25f, 0.55f);
            Add(Gore.Pools + random.Next(2), floor, way, wide, wide);
            for (int i = 0; i < 3; i++) if (Solid(at + Quaternion.Euler(0f, R(0f, 360f), 0f) * Vector3.forward * R(0.4f, 1f), Vector3.down, 1.5f, out RaycastHit near) && near.normal.y > 0.9f) Add(Gore.Splats + random.Next(3), near, way, R(0.06f, 0.16f), R(0.06f, 0.16f));
            for (int i = 1; i < random.Next(3, 8); i++) // dragged off
            {
                way = Quaternion.Euler(0f, R(-16f, 16f), 0f) * way;
                Vector3 next = at + way * 0.5f;
                if (Physics.Linecast(at, next, 1, QueryTriggerInteraction.Ignore) || !Solid(next, Vector3.down, 1.5f, out RaycastHit drag) || drag.normal.y < 0.9f) break;
                Add(Gore.Smear, drag, way, R(0.12f, 0.2f), R(0.34f, 0.46f));
                at = next;
            }
            for (int side = 0; side < 8; side++) // the nearest wall got some too
            {
                Vector3 to = Quaternion.Euler(0f, turn + side * 45f, 0f) * Vector3.forward;
                if (!Solid(spot + Vector3.up * R(0.7f, 1.2f), to, 3.2f, out RaycastHit wall) || Mathf.Abs(wall.normal.y) > 0.2f) continue;
                Vector3 beside = Vector3.Cross(wall.normal, Vector3.up);
                for (int i = 0; i < 9; i++) // one hard hit, and what flew off it
                    if (Solid(wall.point + wall.normal * 0.2f + beside * (R(-0.3f, 0.3f) * (i > 1 ? 1f : 0.2f)) + Vector3.up * (R(-0.15f, 0.35f) * (i > 1 ? 1f : 0.2f)), -wall.normal, 0.3f, out RaycastHit spat))
                    {
                        float big = i < 2 ? R(0.13f, 0.19f) : R(0.025f, 0.085f);
                        Add(Gore.Splats + random.Next(3), spat, new Vector3(R(-1f, 1f), R(-1f, 1f), R(-1f, 1f)), big, big * R(0.8f, 1.3f));
                    }
                for (int i = 0; i < 4; i++) if (Solid(wall.point + wall.normal * 0.2f + beside * R(-0.2f, 0.2f), -wall.normal, 0.3f, out RaycastHit run)) Add(Gore.Runs + random.Next(2), run, Vector3.down, R(0.02f, 0.045f), R(0.25f, 0.7f));
                if (random.Next(2) == 0) for (int i = 0; i < 2; i++) if (Solid(wall.point + wall.normal * 0.2f + beside * (0.55f + 0.24f * i) + Vector3.up * R(-0.15f, 0.2f), -wall.normal, 0.3f, out RaycastHit palm)) Add(Gore.Print, palm, Vector3.up + beside * R(-0.4f, 0.4f), 0.1f, 0.1f);
                break;
            }
        }
        new GameObject("Old Blood").AddComponent<OldBlood>().marks = marks.ToArray();
    }
}
