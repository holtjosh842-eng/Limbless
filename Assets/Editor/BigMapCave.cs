using System.Linq;
using UnityEngine;

/// <summary>The Diggings: rock caves between the Cold Store and the Yellow Rooms, and the shutters that close off the tunnels.</summary>
public static partial class StaffFloorBuilder
{
    // ---- The Diggings ----

    const float DigX0 = 25.55f, DigX1 = 66.35f, DigZ0 = -34.15f, DigZ1 = -9.15f;

    // The ways in: middle, direction out, half as wide
    static readonly (Vector3 at, Vector3 out_)[] Mouths =
    {
        (new Vector3(66, 0, -13), Vector3.right), (new Vector3(34, 0, -33.8f), Vector3.back), (new Vector3(57, 0, -33.8f), Vector3.back), (new Vector3(28.4f, 0, -9.5f), Vector3.forward)
    };
    static float MouthWide(int i) => i == 3 ? 1.2f : 1.3f;

    /// <summary>How far a point is from the rock. Less than zero is open air.</summary>
    public static float DigAir(Vector3 p)
    {
        Vector3 F(float x, float z, float y = 1f) => new Vector3(x, y, z);
        float d = Sculpt.Egg(p, F(46, -20.5f, 1.1f), new Vector3(8.2f, 4.4f, 5.6f));
        d = Sculpt.Join(d, Sculpt.Egg(p, F(58.6f, -15.5f), new Vector3(4.6f, 3.3f, 3.9f)), 0.8f);
        d = Sculpt.Join(d, Sculpt.Egg(p, F(34, -27), new Vector3(4.3f, 3.1f, 4f)), 0.8f);
        void Way(float r, params Vector3[] path) { for (int i = 0; i + 1 < path.Length; i++) d = Sculpt.Join(d, Sculpt.Stick(p, path[i], path[i + 1], r, r), 0.7f); }
        Way(1.7f, F(65, -13), F(61.5f, -14.5f));
        Way(1.8f, F(56, -17), F(51, -19));
        Way(1.7f, F(40, -22.5f), F(36, -25.5f));
        Way(1.65f, F(34, -29), F(34, -32.8f));
        Way(1.55f, F(28.5f, -10.6f), F(28.8f, -14.5f), F(33, -18.3f), F(40, -19.8f));
        Way(1.75f, F(60, -18), F(61.8f, -23.5f), F(57, -28.3f), F(57, -32.8f));
        Way(1.7f, F(57, -28.3f), F(50, -29.8f), F(42.5f, -29.7f), F(37, -28));
        Way(1.6f, F(47.5f, -24.5f), F(48.5f, -29.6f));
        Way(0.85f, F(33, -18.3f, 0.75f), F(34.4f, -24, 0.75f)); // a crawl hole
        // Pillars left standing, and a shelf to climb on
        d = Sculpt.Carve(d, Sculpt.Stick(p, F(42.4f, -21.4f, -1), F(42.8f, -21.1f, 7), 0.75f, 1f), 1.1f);
        d = Sculpt.Carve(d, Sculpt.Stick(p, F(49.6f, -22.2f, -1), F(49.2f, -22.4f, 7), 0.85f, 1.1f), 1.1f);
        d = Sculpt.Carve(d, Mathf.Max(Mathf.Max(Mathf.Abs(p.x - 47.5f) - 3.4f, Mathf.Abs(p.z + 15.6f) - 1.5f), p.y - 1.5f), 0.5f);

        // Rough, but calm near the ways in, where it has to meet a wall
        float calm = 1f;
        foreach (var (at, _) in Mouths) calm = Mathf.Min(calm, Mathf.InverseLerp(1.4f, 3f, new Vector2(p.x - at.x, p.z - at.z).magnitude));
        float bump = Mathf.PerlinNoise(p.x * 0.42f + 11f, p.z * 0.42f + p.y * 0.5f + 3f) + Mathf.PerlinNoise(p.z * 0.5f + 70f, p.y * 0.6f + p.x * 0.23f + 9f) - 1f, small = Mathf.PerlinNoise(p.x * 1.3f + p.y * 0.7f + 40f, p.z * 1.3f + 5f + p.y * 0.6f) - 0.5f;
        d += (bump * 0.75f + small * 0.4f) * calm;
        // Never right up to the edge, except at the ways in
        d = Mathf.Max(d, Mathf.Max(Mathf.Max(27.05f - p.x, p.x - 65.7f), Mathf.Max(Mathf.Max(-33.5f - p.z, p.z + 9.85f), p.y - 6.2f)));
        for (int i = 0; i < Mouths.Length; i++)
        {
            var (at, out_) = Mouths[i];
            Vector3 q = p - at;
            float along = Vector3.Dot(q, out_), side = Mathf.Abs(Vector3.Dot(q, Vector3.Cross(Vector3.up, out_)));
            d = Mathf.Min(d, Mathf.Max(Mathf.Max(side - MouthWide(i) - 0.3f, p.y - 2.9f), Mathf.Max(-along - 2f, along - 0.6f)));
        }
        float ground = -0.02f + calm * 0.3f * (Mathf.PerlinNoise(p.x * 0.33f + 20f, p.z * 0.33f + 8f) - 0.35f) + calm * 0.08f * small;
        return Sculpt.Carve(d, p.y - ground, 0.25f);
    }

    static void WorkLamp(float x, float z, float yaw, float power = 6f, bool halo = true)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        Vector3 foot = new Vector3(x, 0, z), top = foot + Vector3.up * 1.75f;
        for (int i = 0; i < 3; i++)
        {
            Vector3 leg = foot + q * Quaternion.Euler(0, i * 120f, 0) * new Vector3(0, -0.1f, 0.5f), knee = foot + Vector3.up * 1.05f;
            Bar("metal", (leg + knee) / 2f, Quaternion.LookRotation(knee - leg), new Vector3(0.035f, 0.035f, (knee - leg).magnitude), tar);
        }
        Bar("metal", foot + Vector3.up * 1.35f, Quaternion.identity, new Vector3(0.04f, 0.8f, 0.04f), tar);
        Quaternion tilt = q * Quaternion.Euler(12f, 0, 0);
        kit.Box("metal", top, tilt, new Vector3(0.46f, 0.3f, 0.12f), hazard, false, 0.03f);
        Vector3 a = top + tilt * new Vector3(-0.19f, -0.11f, 0.066f), b = top + tilt * new Vector3(0.19f, -0.11f, 0.066f), up = tilt * Vector3.up * 0.22f;
        kit.Quad("glow", a, b, b + up, a + up, tilt * Vector3.forward, ShapeKit.Glow(warm));
        Solid(foot + Vector3.up * 0.95f, new Vector3(0.16f, 1.9f, 0.16f), MoveSurface.Sound.Metal);
        kit.lamps.Add(new ShapeKit.Lamp { at = top + tilt * Vector3.forward * 0.7f, colour = new Color(1f, 0.82f, 0.55f) * (power * 0.5f), reach = 2.8f });
        if (halo) Halo(top + tilt * Vector3.forward * 0.1f, tilt * Vector3.right * 1.2f, tilt * Vector3.up * 1.1f, new Color(1f, 0.85f, 0.6f, 0.5f));
    }

    static void Timber(float x, float z, float yaw, float wide, float high)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        Color c = kit.Vary(ShapeKit.Hex("#5A3E26"), 0.12f);
        foreach (float s in new[] { -1f, 1f })
        {
            ShapeKit.Feel(kit.Box("wood", new Vector3(x, high / 2f - 0.1f, z) + q * new Vector3(s * wide / 2f, 0, 0), q * Quaternion.Euler(0, 0, s * 2f), new Vector3(0.24f, high + 0.2f, 0.26f), c, true, 0.03f), MoveSurface.Sound.Wood, true);
            Bar("wood", new Vector3(x, high - 0.32f, z) + q * new Vector3(s * (wide / 2f - 0.3f), 0, 0), q * Quaternion.Euler(0, 0, s * 45f), new Vector3(0.12f, 0.8f, 0.14f), c * 0.85f);
        }
        ShapeKit.Feel(kit.Box("wood", new Vector3(x, high + 0.08f, z), q * Quaternion.Euler(0, 0, kit.Rand(-1.5f, 1.5f)), new Vector3(wide + 0.7f, 0.26f, 0.3f), c, true, 0.03f), MoveSurface.Sound.Wood, true);
    }

    static void Diggings()
    {
        Begin("The Diggings", new Color(0.085f, 0.07f, 0.055f), new Color(0.06f, 0.045f, 0.035f), 0.8f);
        var box = new Bounds();
        box.SetMinMax(new Vector3(DigX0, -0.6f, -33.9f), new Vector3(66.05f, 6.8f, -9.4f));
        zone.boxes.Add(box);
        Color wall = ShapeKit.Hex("#8A7560"), sand = ShapeKit.Hex("#A8957A"), dark = ShapeKit.Hex("#5E4A34");
        GameObject rock = kit.Cave("rock", DigAir, (p, n) =>
        {
            float m = Mathf.PerlinNoise(p.x * 0.8f + p.y, p.z * 0.8f + p.y * 0.6f + 13f);
            return Color.Lerp(Color.Lerp(wall, dark, Mathf.InverseLerp(0.35f, 0.75f, m)), sand, Mathf.InverseLerp(0.45f, 0.9f, n.y) * 0.85f);
        }, new Vector3(DigX0, -0.75f, DigZ0), new Vector3(DigX1, 6.75f, DigZ1), 0.5f);
        ShapeKit.Feel(rock, MoveSurface.Sound.Stone);
        Solid(new Vector3(46.4f, -1.4f, -21.6f), new Vector3(39f, 1f, 24.4f)); // just in case

        for (int i = 0; i < Mouths.Length; i++)
        {
            // A concrete collar where the rock meets the wall
            var (at, out_) = Mouths[i];
            Quaternion q = Quaternion.LookRotation(out_);
            float half = MouthWide(i);
            foreach (float s in new[] { -1f, 1f }) ShapeKit.Feel(kit.Box("plaster", at + q * new Vector3(s * (half + 0.3f), 1.4f, -0.08f), q, new Vector3(0.6f, 3.2f, 0.3f), ShapeKit.Hex("#8E979C"), true, 0.03f), MoveSurface.Sound.Stone);
            ShapeKit.Feel(kit.Box("plaster", at + q * new Vector3(0, 2.85f, -0.08f), q, new Vector3(half * 2f + 1.2f, 0.5f, 0.32f), ShapeKit.Hex("#8E979C"), true, 0.03f), MoveSurface.Sound.Stone);
        }
        Timber(64.2f, -13.3f, 90, 2.5f, 2.3f); Timber(61f, -14.8f, 70, 2.8f, 2.4f); Timber(53.4f, -18f, 65, 2.9f, 2.4f); Timber(38.2f, -23.9f, 53, 2.7f, 2.35f); Timber(34, -31.6f, 0, 2.5f, 2.3f); Timber(28.5f, -12f, 0, 2.3f, 2.25f); Timber(35.6f, -18.8f, 100, 2.5f, 2.3f);
        Timber(61.6f, -23f, 12, 2.7f, 2.35f); Timber(57f, -31f, 0, 2.5f, 2.3f); Timber(53.5f, -29.1f, 102, 2.7f, 2.3f); Timber(45.5f, -29.8f, 90, 2.7f, 2.3f); Timber(48.1f, -26.8f, 10, 2.5f, 2.3f);
        WorkLamp(40.6f, -17.7f, 125); WorkLamp(52.3f, -23.6f, -60, 6.5f); WorkLamp(60.9f, -12.9f, 215, 5f); WorkLamp(29.6f, -15.6f, 25, 4f); WorkLamp(58.8f, -26.8f, 215, 4.5f); WorkLamp(43f, -30.7f, 70, 4f);
        // The red place at the end
        RedLamp(new Vector3(31.2f, 2.3f, -26.6f), 1.9f, 3.2f); RedLamp(new Vector3(36f, 2.6f, -29f), 1.5f, 3f);
        kit.lamps.Add(new ShapeKit.Lamp { at = new Vector3(34, 1.3f, -25.6f), colour = new Color(0.8f, 0.05f, 0.03f), reach = 3f });
        // Rails, and a cart that nobody pushed back
        Vector3[] line = { new Vector3(41.5f, 0.1f, -23.4f), new Vector3(45.6f, 0.1f, -22.8f), new Vector3(47.6f, 0.1f, -25f), new Vector3(48.4f, 0.1f, -29f) };
        for (int i = 0; i + 1 < line.Length; i++)
        {
            Vector3 way = line[i + 1] - line[i];
            Quaternion q = Quaternion.LookRotation(way);
            foreach (float s in new[] { -0.4f, 0.4f }) Bar("metal", (line[i] + line[i + 1]) / 2f + q * new Vector3(s, 0.08f, 0), q, new Vector3(0.06f, 0.09f, way.magnitude + 0.2f), rust);
            for (float t = 0.3f; t < way.magnitude; t += 0.7f) Bar("wood", line[i] + way.normalized * t, q, new Vector3(1.15f, 0.09f, 0.16f), dark);
        }
        var cart = Quaternion.LookRotation(line[1] - line[0]);
        Vector3 C(float a, float b, float d) => new Vector3(43.8f, 0, -23.05f) + cart * new Vector3(a, b, d);
        ShapeKit.Feel(kit.Box("metal", C(0, 0.72f, 0), cart, new Vector3(1f, 0.62f, 1.5f), rust, true, 0.06f), MoveSurface.Sound.Metal);
        kit.Spin("rock", C(0, 1f, 0), cart, new[] { new Vector2(0.62f, 0), new Vector2(0.42f, 0.2f), new Vector2(0.02f, 0.32f) }, 9, k => dark, 0.2f, false);
        foreach (float s in new[] { -0.45f, 0.45f }) foreach (float e in new[] { -0.45f, 0.45f }) kit.Spin("metal", C(s, 0.32f, e), cart * Quaternion.Euler(0, 0, 90), new[] { new Vector2(0.01f, -0.05f), new Vector2(0.17f, -0.05f), new Vector2(0.17f, 0.05f), new Vector2(0.01f, 0.05f) }, 10, k => tar, 0f, false);
        Crate(new Vector3(45.6f, 1.45f, -15.8f), 14, 0.8f); Crate(new Vector3(56f, 0f, -13.9f), 20, 1f); Crate(new Vector3(52.6f, 0f, -20.6f), -15, 0.9f); Crate(new Vector3(36.6f, 0f, -25.2f), 35, 0.8f);
        foreach (var (x, z, c) in new[] { (57.1f, -13.2f, tableBlue * 0.7f), (39.9f, -20.9f, rust), (61.9f, -16.8f, tableBlue * 0.7f), (31.4f, -28.4f, redBox) })
            ShapeKit.Feel(kit.Spin("metal", new Vector3(x, -0.03f, z), Quaternion.identity, new[] { new Vector2(0.3f, 0), new Vector2(0.32f, 0.02f), new Vector2(0.3f, 0.3f), new Vector2(0.32f, 0.32f), new Vector2(0.3f, 0.6f), new Vector2(0.32f, 0.62f), new Vector2(0.31f, 0.92f), new Vector2(0.02f, 0.9f) }, 14, k => c), MoveSurface.Sound.Metal);
        Words("THE DIGGINGS", new Vector3(66.52f, 2.95f, -13), -90, 0.022f, hazard.gamma); Words("THE DIGGINGS", new Vector3(34, 2.95f, -34.33f), 0, 0.022f, hazard.gamma); Words("THE DIGGINGS", new Vector3(57, 2.95f, -34.33f), 0, 0.022f, hazard.gamma); Words("THE DIGGINGS", new Vector3(28.4f, 2.95f, -8.97f), 180, 0.022f, hazard.gamma);
    }

    // ---- Shutters ----

    static void Shutters()
    {
        int id = 0;
        var picker = Object.FindAnyObjectByType<MonsterPicker>();
        void Gate(float x, float z, bool alongX, float high, float wide)
        {
            var root = new GameObject("Shutter " + id).AddComponent<Shutter>();
            root.transform.SetPositionAndRotation(new Vector3(x, 0, z), alongX ? Quaternion.Euler(0, 90, 0) : Quaternion.identity);
            root.id = id++;
            root.wide = wide;
            root.high = high - 0.4f;
            root.body = picker.body;
            root.picker = picker;
            root.go = SwitchMesh("Go", ShapeKit.Hex("#19E33A")); root.stop = SwitchMesh("Stop", ShapeKit.Hex("#FF1A12")); root.dead = SwitchMesh("Dead", Color.black);
            var solid = new GameObject("Solid");
            solid.transform.SetParent(root.transform, false);
            solid.transform.localPosition = new Vector3(0, root.high / 2f, 0);
            solid.AddComponent<BoxCollider>().size = new Vector3(wide, root.high, 0.14f);
            solid.AddComponent<MoveSurface>().sound = MoveSurface.Sound.Metal;
            root.solid = solid.GetComponent<Collider>();
            root.panel = Look(root.transform, "Panel", PanelMesh(wide, root.high));
            root.panel.localPosition = new Vector3(0, root.high, 0);
            root.buttons = new MeshFilter[2];
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f; // on your right, whichever way you come
                Transform button = Look(root.transform, "Button", root.go);
                button.localPosition = new Vector3(s * (wide / 2f - 0.13f), 0.85f, -s * 0.2f);
                button.localRotation = Quaternion.Euler(0, s > 0 ? 0 : 180, 0);
                root.buttons[i] = button.GetComponent<MeshFilter>();
            }
        }
        foreach (var (_, x, z, alongX, high, wide) in Frames) Gate(x, z, alongX, high, wide);
    }

    // The part that never moves is part of the map, so it gets the map's light
    static readonly (string place, float x, float z, bool alongX, float high, float wide)[] Frames =
    {
        ("Hub East", 14.2f, 0, true, 3f, 3.4f), ("Hub West", -14.2f, 0, true, 3f, 3.4f), ("Hub South", 0, -14f, false, 3f, 3.4f), ("Hub North", 0, 21f, false, 3f, 3f),
        ("North Ways", 15f, 37, true, 3f, 3.4f), ("Snow Way", 38, 11.2f, false, 3f, 3.4f), ("West Way", -40, 13.2f, false, 3.4f, 3.4f), ("South West Way", -40, -13.2f, false, 3.4f, 3.4f),
        ("East Way", 68.25f, -6.6f, false, 3.4f, 3.5f), ("Garden Way", 0, 51.4f, false, 3.2f, 3.4f), ("Boiler Way", -46.7f, 30, true, 3.2f, 3.4f), ("Freight Way", -57.6f, -2, true, 3.2f, 3.4f),
        ("Baths Way", -48.5f, -38, true, 3.4f, 3.4f), ("Car Park Way", 12, -63.4f, false, 3.2f, 3.4f), ("Office Way", 71.5f, -20, true, 3.2f, 3.4f), ("Street Way", 71.5f, 5.9f, true, 3.2f, 3.4f)
    };

    static void ShutterFrames()
    {
        foreach (var (place, x, z, alongX, high, wide) in Frames)
        {
            zone = zones.First(o => o.name == place);
            kit = zone.kit;
            Quaternion q = alongX ? Quaternion.Euler(0, 90, 0) : Quaternion.identity;
            Vector3 P(float a, float b, float c) => new Vector3(x, 0, z) + q * new Vector3(a, b, c);
            foreach (float s in new[] { -1f, 1f }) ShapeKit.Feel(kit.Box("metal", P(s * (wide / 2f - 0.12f), (high - 0.4f) / 2f, 0), q, new Vector3(0.26f, high - 0.4f, 0.32f), tar * 1.3f, true, 0.02f), MoveSurface.Sound.Metal);
            ShapeKit.Feel(kit.Box("metal", P(0, high - 0.2f, 0), q, new Vector3(wide, 0.42f, 0.4f), tar * 1.3f, true, 0.02f), MoveSurface.Sound.Metal);
            foreach (float s in new[] { -1f, 1f }) Stripes(P(-wide / 2f, high - 0.06f, s * 0.2f), P(wide / 2f, high - 0.06f, s * 0.2f), 0.28f, q * new Vector3(0, 0, s));
        }
    }

    static Transform Look(Transform parent, string name, Mesh mesh)
    {
        var look = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)).transform;
        look.SetParent(parent, false);
        look.GetComponent<MeshFilter>().sharedMesh = mesh;
        look.GetComponent<Renderer>().sharedMaterial = GymBuilder.Fur;
        return look;
    }

    static Mesh PanelMesh(float wide, float high)
    {
        var made = new Sculpt();
        Color grey = Sculpt.Paint("#7E8890"), low = Sculpt.Paint("#E3B21F");
        int n = Mathf.RoundToInt(high / 0.2f);
        float w = wide - 0.46f, h = high / n;
        for (int i = 0; i < n; i++) made.Box(new Vector3(0, -(i + 0.5f) * h, 0), Quaternion.Euler(9f, 0, 0), new Vector3(w, h * 0.97f, 0.05f), i == n - 1 ? low : grey * (i % 2 == 0 ? 1f : 0.86f));
        return made.Save("Assets/Models/Shutter " + wide.ToString("0.0") + "x" + high.ToString("0.0") + ".asset");
    }

    static Mesh SwitchMesh(string name, Color lit)
    {
        var made = new Sculpt();
        made.Box(Vector3.zero, Quaternion.identity, new Vector3(0.2f, 0.38f, 0.07f), Sculpt.Paint("#0B0B0E"));
        made.Box(new Vector3(0, 0, -0.04f), Quaternion.identity, new Vector3(0.13f, 0.28f, 0.04f), lit, 1f);
        return made.Save("Assets/Models/Switch " + name + ".asset");
    }
}
