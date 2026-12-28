using System.Linq;
using UnityEngine;

/// <summary>
/// The outer half of the big map: seven large places in a loop round the first six. Clockwise from the north: the Garden,
/// Night Street, the Offices, the Car Park, the Baths, the Freight Hall and the Boiler Works.
/// </summary>
public static partial class StaffFloorBuilder
{
    static readonly Color bathTile = ShapeKit.Hex("#C4D8D6"), water = ShapeKit.Hex("#2FA79C"), soil = ShapeKit.Hex("#54663A"), asphalt = ShapeKit.Hex("#3A3E44"), sooty = ShapeKit.Hex("#6E5A50"), office = ShapeKit.Hex("#B9B6A6"), partition = ShapeKit.Hex("#6F7F92"),
        nightBlue = ShapeKit.Hex("#141A33"), brass = ShapeKit.Hex("#B98A3A");

    static Skin Bare(float shade = 1f) => new Skin { high = ShapeKit.Hex("#87979F") * shade, ground = ShapeKit.Hex("#93A4B0") * shade, ground2 = ShapeKit.Hex("#8C9DA9") * shade, roof = ShapeKit.Hex("#5B6872") * shade, frame = ShapeKit.Hex("#5B6872") * shade, skirt = ShapeKit.Hex("#5B6872") * shade };

    static GameObject Block(string material, float x, float y, float z, float w, float h, float d, Color c, MoveSurface.Sound sound = MoveSurface.Sound.Stone, float yaw = 0f, bool grab = false)
    {
        GameObject body = kit.Box(material, new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0), new Vector3(w, h, d), c, true, 0.04f);
        ShapeKit.Feel(body, sound, grab);
        return body;
    }

    static void Outer()
    {
        Garden();
        NightStreet();
        Offices();
        CarPark();
        Baths();
        FreightHall();
        BoilerWorks();
        OuterWays();
    }

    // ---- The Garden: the roots' own room ----

    static void Garden()
    {
        Begin("Garden", new Color(0.13f, 0.20f, 0.15f), new Color(0.09f, 0.11f, 0.07f), 0.95f);
        Shell(-22, 22, 56.5f, 100.5f, 0, 15, new Skin { high = ShapeKit.Hex("#7E9184"), low = ShapeKit.Hex("#5E7A55"), lowTop = 2.4f, floor = "leaf", ground = soil, ground2 = soil * 1.12f, roof = darkWall, frame = darkWall, skirt = soil, step = MoveSurface.Sound.Soft },
            new Door(2, 0, 3.4f, 0, 3.2f), new Door(3, 65, 3.4f, 0, 3.4f), new Door(1, 78, 5, 0, 4));
        // The great tree in the middle, with shelves of wood going round it
        var middle = new Vector3(0, 0, 79);
        kit.Tube("bark", new[] { middle + new Vector3(0, -0.6f, 0), middle + new Vector3(0.3f, 4, 0.2f), middle + new Vector3(-0.2f, 9, 0), middle + new Vector3(0, 15.6f, 0) }, new[] { 3f, 2.1f, 1.8f, 2.5f }, 13, root, 0.1f, MoveSurface.Sound.Wood, true, 5);
        for (int i = 0; i < 9; i++)
        {
            float a = i * 47f;
            Vector3 at = middle + Quaternion.Euler(0, a, 0) * new Vector3(0, 0.9f + i * 1.15f, 3f);
            ShapeKit.Feel(kit.Spin("wood", at, Quaternion.Euler(0, a, 0), new[] { new Vector2(0.01f, -0.25f), new Vector2(1.1f, -0.12f), new Vector2(1.35f, 0f), new Vector2(0.01f, 0.05f) }, 9, k => kit.Vary(ShapeKit.Hex("#A87B4C"), 0.1f), 0.08f), MoveSurface.Sound.Wood, true);
        }
        // Roots arching from the tree to the walls: high paths
        foreach (var (turn, high, thick) in new[] { (20f, 7.5f, 0.55f), (88f, 6f, 0.6f), (160f, 8f, 0.5f), (214f, 6.2f, 0.6f), (300f, 7.2f, 0.55f) })
        {
            Vector3 P(float side, float r, float y) => middle + Quaternion.Euler(0, turn, 0) * new Vector3(side, y, r);
            kit.Tube("bark", new[] { P(0, 1.2f, high - 0.6f), P(0.6f, 5f, high + 0.6f), P(-0.6f, 10f, high - 0.8f), P(0.4f, 15f, high - 3f), P(0, 18.4f, 0.9f), P(0, 20f, -0.8f) }, new[] { thick * 1.3f, thick, thick * 0.9f, thick * 0.85f, thick * 0.8f, thick * 0.6f }, 8, root, 0.14f, MoveSurface.Sound.Wood, true, 4);
        }
        foreach (var (x, z, s) in new[] { (-14f, 62f, 1.5f), (-12.4f, 64f, 0.8f), (13f, 63f, 1.2f), (16f, 90f, 1.7f), (14f, 92.4f, 0.9f), (-15f, 94f, 1.4f), (-8f, 96f, 1f), (7f, 67f, 0.9f), (-17f, 80f, 1.1f), (5f, 95f, 1.2f), (18f, 72f, 0.8f) }) Mushroom(new Vector3(x, 0, z), s, kit.Rand(-7f, 7f));
        for (int i = 0; i < 16; i++) { var at = new Vector3(kit.Rand(-20f, 20f), 0, kit.Rand(59f, 98f)); if (Mathf.Abs(at.x) > 2.5f && (at - middle).magnitude > 6f) Mound(at, kit.Rand(1f, 2.4f), kit.Rand(0.15f, 0.4f)); }
        for (int i = 0; i < 46; i++) Tuft(new Vector3(kit.Rand(-21f, 21f), 0, kit.Rand(58f, 99.5f)), kit.Rand(0.3f, 0.8f));
        for (int i = 0; i < 22; i++) Vine(new Vector3(kit.Rand(-20f, 20f), 15f, kit.Rand(58f, 99f)), kit.Rand(1.5f, 4f));
        for (int i = 0; i < 18; i++) Bush(new Vector3(i % 2 == 0 ? -21.95f : 21.95f, kit.Rand(3f, 12f), kit.Rand(58f, 99f)), kit.Rand(0.6f, 1.3f));
        Color sick = ShapeKit.Hex("#D9FFE0");
        foreach (float x in new[] { -13f, 0f, 13f }) foreach (float z in new[] { 65f, 79f, 93f }) if (x != 0f || z != 79f) Panel(x, 15, z, 3f, 1.2f, sick, (x + z) % 4 == 0 ? 0f : 5.5f, 6.5f);
        foreach (var (x, z) in new[] { (-13f, 63f), (15f, 91f), (-16f, 80f) }) { kit.lamps.Add(new ShapeKit.Lamp { at = new Vector3(x, 1.6f, z), colour = new Color(1.6f, 0.5f, 0.35f), reach = 2.4f }); Halo(new Vector3(x, 1.4f, z), Vector3.right * 1.6f, Vector3.up * 1.6f, new Color(1f, 0.45f, 0.3f, 0.14f)); }
        Words("DO NOT WATER", new Vector3(0, 4.4f, 56.53f), 180, 0.06f, hazard.gamma);
    }

    // ---- Night Street: houses, indoors, always night ----

    static void House(float x, float z, float yaw, Color wall, bool lit, bool lit2)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0); // the front faces +z before turning
        Vector3 P(float a, float b, float c) => new Vector3(x, 0, z) + q * new Vector3(a, b, c);
        const float w = 8f, h = 4.2f, d = 7f, rise = 2.6f;
        ShapeKit.Feel(kit.Box("wood", P(0, h / 2f, 0), q, new Vector3(w, h, d), wall, true, 0.05f), MoveSurface.Sound.Wood);
        // A roof you can run along
        float slope = Mathf.Atan2(rise, w / 2f) * Mathf.Rad2Deg, along = Mathf.Sqrt(rise * rise + w * w / 4f) + 0.5f;
        Color tiles = ShapeKit.Hex("#5A4650");
        foreach (float s in new[] { -1f, 1f })
        {
            ShapeKit.Feel(kit.Box("bark", P(s * (w / 4f + 0.12f), h + rise / 2f + 0.02f, 0), q * Quaternion.Euler(0, 0, -s * slope), new Vector3(along, 0.22f, d + 0.9f), tiles, true, 0.04f), MoveSurface.Sound.Wood);
            kit.Triangle("wood", P(-w / 2f, h, s * d / 2f), P(w / 2f, h, s * d / 2f), P(0, h + rise, s * d / 2f), q * new Vector3(0, 0, s), wall);
        }
        kit.Box("bark", P(2.2f, h + 2.2f, -1.6f), q, new Vector3(0.8f, 2.4f, 0.8f), rust, true, 0.04f);
        void Window(float a, float b, bool on)
        {
            Vector3 l = P(a - 0.55f, b - 0.6f, d / 2f + 0.03f), r = P(a + 0.55f, b - 0.6f, d / 2f + 0.03f);
            kit.Quad("glow", l, r, r + Vector3.up * 1.2f, l + Vector3.up * 1.2f, q * Vector3.forward, on ? ShapeKit.Glow(ShapeKit.Hex("#FFC45A")) : ShapeKit.Glow(nightBlue * 0.8f));
            Bar("wood", P(a, b, d / 2f + 0.05f), q, new Vector3(0.06f, 1.2f, 0.04f), ivory); Bar("wood", P(a, b, d / 2f + 0.05f), q, new Vector3(1.1f, 0.06f, 0.04f), ivory);
            ShapeKit.Feel(kit.Box("wood", P(a, b - 0.68f, d / 2f + 0.1f), q, new Vector3(1.4f, 0.12f, 0.24f), ivory, true, 0.02f), MoveSurface.Sound.Wood, true);
            if (!on) return;
            kit.lamps.Add(new ShapeKit.Lamp { at = P(a, b, d / 2f + 0.8f), colour = new Color(1.5f, 0.95f, 0.35f), reach = 2.2f });
            Halo(P(a, b, d / 2f + 0.12f), q * Vector3.right * 1.1f, Vector3.up * 1.1f, new Color(1f, 0.7f, 0.25f, 0.25f));
        }
        Window(-2.5f, 1.7f, lit); Window(2.5f, 1.7f, lit2);
        kit.Box("wood", P(0, 1.15f, d / 2f + 0.04f), q, new Vector3(1.2f, 2.3f, 0.1f), lit ? redBox : tableBlue * 0.6f, false, 0.02f);
        kit.Box("wood", P(0, 0.12f, d / 2f + 0.8f), q, new Vector3(2.6f, 0.24f, 1.5f), ivory * 0.8f, true, 0.03f);
        ShapeKit.Feel(kit.Box("wood", P(0, 2.9f, d / 2f + 0.75f), q, new Vector3(3f, 0.16f, 1.6f), tiles * 1.2f, true, 0.03f), MoveSurface.Sound.Wood, true);
        foreach (float s in new[] { -1.3f, 1.3f }) ShapeKit.Feel(kit.Box("wood", P(s, 1.5f, d / 2f + 1.4f), q, new Vector3(0.14f, 2.7f, 0.14f), ivory, true, 0.02f), MoveSurface.Sound.Wood, true);
    }

    static void StreetLamp(float x, float z, float toward, float power = 3.6f)
    {
        ShapeKit.Feel(kit.Box("metal", new Vector3(x, 2.7f, z), Quaternion.identity, new Vector3(0.16f, 5.4f, 0.16f), steel * 0.6f, true, 0.03f), MoveSurface.Sound.Metal, true);
        Bar("metal", new Vector3(x + toward * 0.7f, 5.35f, z), Quaternion.identity, new Vector3(1.6f, 0.1f, 0.12f), steel * 0.6f);
        Bar("glow", new Vector3(x + toward * 1.35f, 5.26f, z), Quaternion.identity, new Vector3(0.6f, 0.08f, 0.26f), power > 0 ? ShapeKit.Glow(ShapeKit.Hex("#FFB45A")) : tar);
        if (power <= 0) return;
        kit.lamps.Add(new ShapeKit.Lamp { at = new Vector3(x + toward * 1.35f, 4.9f, z), colour = new Color(1f, 0.62f, 0.25f) * power, reach = 4f });
        Halo(new Vector3(x + toward * 1.35f, 5.15f, z), Vector3.right * 1.3f, Vector3.forward * 1.3f, new Color(1f, 0.65f, 0.3f, 0.45f));
    }

    static void Car(float x, float z, float yaw, Color c, bool lights = false)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        Vector3 P(float a, float b, float d) => new Vector3(x, 0, z) + q * new Vector3(a, b, d);
        ShapeKit.Feel(kit.Box("metal", P(0, 0.62f, 0), q, new Vector3(1.8f, 0.62f, 4.3f), c, true, 0.14f), MoveSurface.Sound.Metal);
        ShapeKit.Feel(kit.Box("metal", P(0, 1.18f, -0.25f), q, new Vector3(1.5f, 0.58f, 2.1f), c * 0.9f, true, 0.16f), MoveSurface.Sound.Metal);
        Bar("glow", P(0, 1.2f, -0.25f), q, new Vector3(1.53f, 0.34f, 1.7f), ShapeKit.Glow(nightBlue * 0.6f)); Bar("glow", P(0, 1.2f, -0.25f), q, new Vector3(1.2f, 0.34f, 2.14f), ShapeKit.Glow(nightBlue * 0.6f));
        foreach (float s in new[] { -1f, 1f })
        {
            foreach (float e in new[] { -1.35f, 1.35f })
                kit.Spin("metal", P(s * 0.86f, 0.34f, e), q * Quaternion.Euler(0, 0, 90f), new[] { new Vector2(0.01f, -0.12f), new Vector2(0.34f, -0.12f), new Vector2(0.34f, 0.12f), new Vector2(0.01f, 0.12f) }, 10, k => k == 1 ? tar : steel * 0.7f, 0f, false);
            Bar("glow", P(s * 0.62f, 0.7f, 2.16f), q, new Vector3(0.34f, 0.16f, 0.05f), lights ? ShapeKit.Glow(warm) : ivory * 0.5f);
            Bar("glow", P(s * 0.66f, 0.7f, -2.16f), q, new Vector3(0.3f, 0.14f, 0.05f), lights ? ShapeKit.Glow(party[0]) : redBox * 0.6f);
            if (!lights) continue;
            kit.lamps.Add(new ShapeKit.Lamp { at = P(s * 0.6f, 0.8f, 3.4f), colour = new Color(2.2f, 1.9f, 1.2f), reach = 3f });
            Halo(P(s * 0.62f, 0.7f, 2.25f), q * Vector3.right * 0.7f, Vector3.up * 0.7f, new Color(1f, 0.9f, 0.6f, 0.4f));
        }
        Bar("metal", P(0, 0.42f, 2.18f), q, new Vector3(1.7f, 0.16f, 0.1f), steel); Bar("metal", P(0, 0.42f, -2.18f), q, new Vector3(1.7f, 0.16f, 0.1f), steel);
    }

    static void NightStreet()
    {
        Begin("Night Street", new Color(0.07f, 0.09f, 0.17f), new Color(0.05f, 0.05f, 0.09f), 0.95f);
        Shell(76, 122, 0, 54, 0, 14, new Skin { high = nightBlue * 1.6f, floor = "leaf", ground = soil * 0.8f, ground2 = soil * 0.9f, roof = nightBlue, frame = darkWall, skirt = tar, step = MoveSurface.Sound.Soft },
            new Door(3, 5.9f, 3.4f, 0, 3.2f), new Door(3, 36, 3.4f, 0, 3.2f), new Door(2, 99, 3.4f, 0, 3.4f), new Door(0, 100, 5, 0, 4));
        // The road, its pavements and its lines
        void Strip(float x0, float x1, float y, Color c, string m = "plaster")
        {
            kit.Quad(m, new Vector3(x0, y, 0), new Vector3(x1, y, 0), new Vector3(x1, y, 54), new Vector3(x0, y, 54), Vector3.up, c);
        }
        Strip(95.4f, 103.6f, 0.012f, asphalt);
        foreach (float x in new[] { 94.2f, 104.8f }) ShapeKit.Feel(kit.Box("floortile", new Vector3(x, 0.02f, 27), Quaternion.identity, new Vector3(2.4f, 0.24f, 53.8f), paleTile, true, 0.05f), MoveSurface.Sound.Stone);
        for (float z = 2.5f; z < 53f; z += 4f) kit.Quad("plaster", new Vector3(99.38f, 0.02f, z), new Vector3(99.62f, 0.02f, z), new Vector3(99.62f, 0.02f, z + 1.8f), new Vector3(99.38f, 0.02f, z + 1.8f), Vector3.up, ivory);
        var paint = new[] { "#8FA6B8", "#B58A86", "#A7A87C", "#8E86A6", "#B7A27E", "#7FA090", "#A88798", "#98A0A8" };
        for (int i = 0; i < 4; i++)
        {
            float z = 11.5f + i * 11.4f;
            House(86.4f, z, 90, ShapeKit.Hex(paint[i]), i == 1, i == 2); House(112.6f, z, -90, ShapeKit.Hex(paint[i + 4]), i == 3, i == 0);
        }
        for (int i = 0; i < 4; i++) { StreetLamp(95.1f, 7f + i * 13f, 1, i == 2 ? 0 : 3.6f); StreetLamp(103.9f, 13.5f + i * 12f, -1, i == 1 ? 0 : 3.6f); }
        Car(97.2f, 21, 2, ShapeKit.Hex("#7A2D2D"), true); Car(101.9f, 38, 178, ShapeKit.Hex("#3D5A73"));
        // Lollipop trees, fences and letter boxes
        foreach (var (x, z) in new[] { (91.6f, 5.6f), (107.4f, 5.4f), (91.8f, 17.3f), (107.2f, 28.6f), (91.6f, 40.2f), (107.4f, 51f), (79f, 50f), (119.6f, 3.2f) })
        {
            kit.Tube("bark", new[] { new Vector3(x, -0.1f, z), new Vector3(x + 0.15f, 1.6f, z), new Vector3(x, 3f, z) }, new[] { 0.2f, 0.15f, 0.12f }, 6, root, 0.08f, MoveSurface.Sound.Wood, true, 2);
            ShapeKit.Feel(kit.Spin("leaf", new Vector3(x, 3.6f, z), Quaternion.identity, new[] { new Vector2(0.05f, -0.9f), new Vector2(1f, -0.55f), new Vector2(1.25f, 0.1f), new Vector2(0.85f, 0.8f), new Vector2(0.05f, 1.1f) }, 9, k => kit.Vary(leaf * 0.8f, 0.15f), 0.1f), MoveSurface.Sound.Soft, true);
        }
        for (int i = 0; i < 3; i++) foreach (float x in new[] { 91.4f, 107.8f }) Block("wood", x, 0.45f, 17.2f + i * 11.4f + (x > 100 ? 3f : 0f), 0.12f, 0.9f, 2.6f, ivory, MoveSurface.Sound.Wood);
        // Stars that are only painted lights, and one square moon
        for (int i = 0; i < 90; i++) { var at = new Vector3(kit.Rand(77f, 121f), 13.97f, kit.Rand(1f, 53f)); float s = kit.Rand(0.04f, 0.11f); kit.Quad("glow", at + new Vector3(-s, 0, -s), at + new Vector3(s, 0, -s), at + new Vector3(s, 0, s), at + new Vector3(-s, 0, s), Vector3.down, ShapeKit.Glow(ivory)); }
        Panel(108, 14, 40, 4.5f, 4.5f, ShapeKit.Hex("#CFE0FF"), 7f, 8f); Panel(88, 14, 14, 1f, 1f, ShapeKit.Hex("#CFE0FF"), 2.2f, 7f, false);
        Words("GOOD NIGHT", new Vector3(99, 7, 53.97f), 0, 0.12f, ivory.gamma);
    }

    // ---- The Offices ----

    static void Offices()
    {
        Begin("Offices", new Color(0.15f, 0.16f, 0.15f), new Color(0.11f, 0.11f, 0.10f), 0.95f);
        const float roof = 3.7f;
        Shell(76, 118, -46, -6, 0, roof, new Skin { high = office, low = partition, lowTop = 0.9f, floor = "carpet", ceiling = "ceilingtile", ground = ShapeKit.Hex("#5D6874"), ground2 = ShapeKit.Hex("#5D6874"), roof = office * 1.05f, frame = darkWall, skirt = darkWall, step = MoveSurface.Sound.Soft },
            new Door(3, -20, 3.4f, 0, 3.2f), new Door(0, 99, 3.4f, 0, 3.4f), new Door(2, 96, 3.4f, 0, 3.4f));
        for (int row = 0; row < 3; row++)
            for (int i = 0; i < 6; i++)
            {
                float x = 80.5f + i * 5.6f, z = -14f - row * 9.4f;
                if ((row == 1 && i == 2) || (row == 0 && i == 5) || (i == 3 && row == 2)) continue; // gaps to run through
                // Two desks back to back, with low screens round them
                Block("fabric", x, 0.8f, z, 4f, 1.6f, 0.12f, partition, MoveSurface.Sound.Soft);
                Block("fabric", x - 2f, 0.8f, z, 0.12f, 1.6f, 4.4f, partition, MoveSurface.Sound.Soft);
                foreach (float s in new[] { -1f, 1f })
                {
                    Block("wood", x + 0.1f, 0.78f, z + s * 0.62f, 3.4f, 0.08f, 1f, crate, MoveSurface.Sound.Wood);
                    Bar("metal", new Vector3(x + 1.6f, 0.38f, z + s * 0.62f), Quaternion.identity, new Vector3(0.08f, 0.76f, 0.8f), steel);
                    // A screen. Some are still on.
                    bool on = (i * 7 + row * 3 + (s > 0 ? 1 : 0)) % 4 == 0;
                    var q = Quaternion.Euler(0, (s > 0 ? 0 : 180) + kit.Rand(-15f, 15f), 0);
                    var at = new Vector3(x - 0.3f, 1.12f, z + s * 0.45f);
                    kit.Box("metal", at, q, new Vector3(0.7f, 0.5f, 0.12f), tar * 1.5f, false, 0.03f);
                    Vector3 a = at + q * new Vector3(-0.3f, -0.2f, 0.065f), b = at + q * new Vector3(0.3f, -0.2f, 0.065f);
                    kit.Quad("glow", a, b, b + Vector3.up * 0.4f, a + Vector3.up * 0.4f, q * Vector3.forward, ShapeKit.Glow(on ? ShapeKit.Hex("#4F8CFF") : tar * 0.6f));
                    if (on) { kit.lamps.Add(new ShapeKit.Lamp { at = at + q * new Vector3(0, 0.1f, 0.6f), colour = new Color(0.35f, 0.6f, 1.3f), reach = 1.6f }); Halo(at + q * new Vector3(0, 0, 0.1f), q * Vector3.right * 0.7f, Vector3.up * 0.6f, new Color(0.3f, 0.5f, 1f, 0.3f)); }
                    if (kit.Rand(0f, 1f) < 0.7f) Chair(new Vector3(x + kit.Rand(-0.6f, 0.6f), 0, z + s * 1.7f), Quaternion.Euler(0, (s > 0 ? 180 : 0) + kit.Rand(-50f, 50f), 0), 1.2f);
                }
            }
        // The boss's room, behind glass that isn't there any more
        foreach (var (x, z, w, d) in new[] { (112f, -36f, 12f, 0.4f), (106f, -43.6f, 0.4f, 4.8f) }) Block("plaster", x, roof / 2f, z, w, roof, d, office);
        Block("wood", 113.5f, 0.8f, -41.5f, 1.4f, 0.14f, 3.4f, mahogany, MoveSurface.Sound.Wood); foreach (float z in new[] { -43f, -40f }) Block("wood", 113.5f, 0.38f, z, 1.2f, 0.76f, 0.2f, mahogany, MoveSurface.Sound.Wood);
        Chair(new Vector3(115.6f, 0, -41.5f), Quaternion.Euler(0, -90, 0), 1.6f); Sofa(new Vector3(109f, 0, -37.4f), 180, slate);
        // Filing cabinets, a water cooler, a printer that has given up
        for (int i = 0; i < 7; i++) Block("metal", 117.4f, 0.75f, -10f - i * 1.05f, 0.9f, 1.5f, 1f, kit.Vary(galv, 0.08f), MoveSurface.Sound.Metal);
        foreach (float z in new[] { -31f, -8.5f }) Pillar(89f, z, 0, roof, 0.9f, "plaster", office, darkWall); foreach (float z in new[] { -28.5f }) Pillar(108f, z, 0, roof, 0.9f, "plaster", office, darkWall);
        Vending(new Vector3(76.7f, 0, -34f), 90, tableBlue * 0.5f, ShapeKit.Hex("#5AB8FF")); Block("metal", 77.2f, 0.6f, -9f, 1.4f, 1.2f, 1.1f, ivory, MoveSurface.Sound.Metal);
        for (int i = 0; i < 26; i++) Bar("snow", new Vector3(kit.Rand(77f, 117f), 0.012f, kit.Rand(-45f, -7f)), Quaternion.Euler(0, kit.Rand(0, 360), 0), new Vector3(0.3f, 0.006f, 0.42f), ivory);
        int n = 0;
        for (float x = 80f; x < 117f; x += 5.6f) for (float z = -42.5f; z < -7f; z += 5.4f) Panel(x, roof, z, 1.2f, 0.7f, cool, n++ % 5 == 3 ? 0f : 1.5f, 3f);
        Words("EMPLOYEE OF THE MONTH\n(nobody)", new Vector3(97, 2.3f, -6.03f), 0, 0.03f, new Color(0.15f, 0.17f, 0.2f));
    }

    // ---- The Car Park: the biggest and the darkest ----

    static void CarPark()
    {
        Begin("Car Park", new Color(0.075f, 0.085f, 0.10f), new Color(0.055f, 0.06f, 0.07f), 1.1f);
        const float roof = 4.6f;
        Shell(-34, 46, -120, -68, 0, roof, new Skin { high = ShapeKit.Hex("#7C8288"), low = hazard * 0.8f, lowTop = 0.7f, floor = "plaster", ground = asphalt * 1.5f, ground2 = asphalt * 1.42f, roof = ShapeKit.Hex("#5A6066"), frame = darkWall, skirt = tar },
            new Door(0, 12, 3.4f, 0, 3.2f), new Door(3, -73, 3.4f, 0, 3.4f), new Door(1, -90, 5, 0, 4));
        int number = 0;
        for (float x = -26f; x < 45f; x += 11f)
            for (float z = -112f; z < -70f; z += 12f)
            {
                Pillar(x, z, 0, roof, 0.9f, "plaster", ShapeKit.Hex("#8A9096"), tar);
                Bar("plaster", new Vector3(x, 1.1f, z), Quaternion.identity, new Vector3(0.93f, 0.5f, 0.93f), number % 3 == 0 ? redBox : hazard);
                number++;
            }
        foreach (float z in new[] { -112f, -100f, -88f, -76f }) kit.Box("plaster", new Vector3(6, roof - 0.25f, z), Quaternion.identity, new Vector3(79.8f, 0.5f, 0.6f), ShapeKit.Hex("#666C72"), true, 0.03f);
        // Bays, and the cars nobody came back for
        var paint = new[] { "#6E2A2A", "#2F4A63", "#7A7A72", "#3F5A44", "#8A6A2E", "#53506A", "#A09C90" };
        for (int row = 0; row < 4; row++)
        {
            float z = new[] { -116.4f, -106f, -94f, -82f }[row];
            for (int i = 0; i < 20; i++)
            {
                float x = -31f + i * 3.7f;
                kit.Quad("plaster", new Vector3(x - 0.06f, 0.012f, z - 2.5f), new Vector3(x + 0.06f, 0.012f, z - 2.5f), new Vector3(x + 0.06f, 0.012f, z + 2.5f), new Vector3(x - 0.06f, 0.012f, z + 2.5f), Vector3.up, ivory * 0.8f);
                if ((i * 5 + row * 7) % 9 < 3 && Mathf.Abs((x + 1.85f + 26f) % 11f - 5.5f) < 4.2f) Car(x + 1.85f, z, (i + row) % 2 == 0 ? 180f : kit.Rand(-4f, 4f), ShapeKit.Hex(paint[(i * 3 + row) % 7]), i * 5 + row * 7 == 47);
            }
        }
        // A ramp to an upper deck that was never finished: a high place to hide
        Ramp("plaster", new Vector3(-30.5f, 0, -83f), new Vector3(-30.5f, 2.2f, -89.5f), 4f, ShapeKit.Hex("#7C8288"), MoveSurface.Sound.Stone, 0f, false);
        Block("plaster", -30.5f, 1.1f, -94f, 6.6f, 2.2f, 9f, ShapeKit.Hex("#7C8288"));
        Stripes(new Vector3(-27.2f, 2.2f, -98.4f), new Vector3(-27.2f, 2.2f, -89.6f), 0.4f, Vector3.right);
        for (int i = 0; i < 16; i++) Patch("plaster", new Vector3(kit.Rand(-30f, 44f), 0.014f + i * 0.0005f, kit.Rand(-118f, -70f)), kit.Rand(0.7f, 2.2f), tar * 1.2f);
        // Few lights, far apart
        foreach (var (x, z, p) in new[] { (-20f, -74f, 3f), (6.5f, -73f, 3f), (34f, -79f, 3f), (-9f, -94f, 3f), (20f, -97f, 3f), (40f, -91f, 3f), (-22f, -110f, 0f), (4f, -114f, 3f), (28f, -115f, 0f), (12f, -83f, 0f), (-31f, -73f, 2f) }) Twin(x, roof, z, false, p, 4.6f);
        RedLamp(new Vector3(-33.6f, 3.4f, -112f), 2.6f, 5f); RedLamp(new Vector3(45.6f, 3.4f, -112f), 2.6f, 5f); RedLamp(new Vector3(20f, 3.9f, -119.6f), 2.2f, 4f);
        Words("LEVEL -5\nyou parked here", new Vector3(12, 3.6f, -119.97f), 180, 0.07f, ivory.gamma);
        Duct("metal", galv * 0.7f, 0.28f, new Vector3(-33.4f, 3.9f, -70f), new Vector3(-33.4f, 3.9f, -118f)); Duct("metal", rust, 0.15f, new Vector3(-33f, 4.1f, -119.5f), new Vector3(45f, 4.1f, -119.5f));
    }

    // ---- The Baths: tiles, arches, and pools with hardly any water ----

    static void Baths()
    {
        Begin("Baths", new Color(0.15f, 0.21f, 0.22f), new Color(0.11f, 0.17f, 0.17f), 0.95f);
        const float deck = 1.2f;
        Shell(-88, -50, -76, -34, 0, 9, new Skin { high = bathTile, wall = "floortile", low = water * 0.9f, lowTop = 2.6f, ground = water, ground2 = water, roof = bathTile * 0.9f, frame = bathTile, skirt = water * 0.6f },
            new Door(1, -38, 3.4f, 0, 3.4f), new Door(0, -75, 3.4f, 0, 3.4f), new Door(1, -73, 3.4f, 0, 3.4f));
        // The bottom of the pools is wet, so hands slide a little
        void Pool(float x0, float x1, float z0, float z1) { GameObject wet = Solid(new Vector3((x0 + x1) / 2f, 0.01f, (z0 + z1) / 2f), new Vector3(x1 - x0, 0.03f, z1 - z0), MoveSurface.Sound.Stone, null, false, 0.35f); wet.name = "Wet"; }
        void Deck_(float x0, float x1, float z0, float z1) => ShapeKit.Feel(kit.Box("floortile", new Vector3((x0 + x1) / 2f, deck / 2f, (z0 + z1) / 2f), Quaternion.identity, new Vector3(x1 - x0, deck, z1 - z0), bathTile, true, 0.05f), MoveSurface.Sound.Stone);
        Pool(-86, -70, -62, -46); Pool(-68, -53, -66, -44);
        // Walkways between the pools, higher than the water ever was
        Deck_(-88, -70, -44.5f, -40.5f); Deck_(-70, -66.5f, -70, -40.5f); Deck_(-66.5f, -54, -70, -66.5f); Deck_(-88, -70, -68, -64.5f);
        Ramp("floortile", new Vector3(-63.4f, 0, -42.5f), new Vector3(-66.6f, deck, -42.5f), 3.4f, bathTile, MoveSurface.Sound.Stone, 0f, false);
        Ramp("floortile", new Vector3(-78f, 0, -37.4f), new Vector3(-78f, deck, -40.6f), 3f, bathTile, MoveSurface.Sound.Stone, 0f, false);
        Ramp("floortile", new Vector3(-68.2f, 0, -73.2f), new Vector3(-68.2f, deck, -69.9f), 3f, bathTile, MoveSurface.Sound.Stone, 0f, false);
        Ramp("floortile", new Vector3(-84f, 0, -61.4f), new Vector3(-84f, deck, -64.6f), 3f, bathTile, MoveSurface.Sound.Stone, 0f, false);
        // Rows of arches
        foreach (float z in new[] { -42.5f, -66.2f })
            for (int i = 0; i < 5; i++)
            {
                float x = -85f + i * 7.2f;
                float foot = x < -70f || z < -60f && x < -54f || x < -66.5f ? deck : 0f;
                Pillar(x, z, foot, 6.4f, 0.8f, "floortile", bathTile, water * 0.8f);
                if (i == 4) continue;
                Block("floortile", x + 3.6f, 7.7f, z, 7.2f, 2.6f, 0.8f, bathTile);
                foreach (float s in new[] { -1f, 1f }) kit.Box("floortile", new Vector3(x + 3.6f + s * 2.65f, 6.15f, z), Quaternion.Euler(0, 0, -s * 45f), new Vector3(1.7f, 0.5f, 0.78f), bathTile, false, 0.03f);
            }
        // Two slides that end in nothing
        void Slide(Color c, params Vector3[] p) => kit.Tube("metal", p, p.Select(v => 0.62f).ToArray(), 10, c, 0f, MoveSurface.Sound.Metal, false, 4);
        Slide(ShapeKit.Hex("#E08FB0"), new Vector3(-86.5f, 6.8f, -58f), new Vector3(-82f, 5.6f, -55f), new Vector3(-78f, 3.8f, -58f), new Vector3(-75f, 2f, -54f), new Vector3(-73f, 0.9f, -50f));
        Slide(ShapeKit.Hex("#E8C64A"), new Vector3(-51f, 7.2f, -60f), new Vector3(-55f, 5.8f, -56f), new Vector3(-60f, 4f, -58f), new Vector3(-62f, 2.2f, -53f), new Vector3(-59f, 0.9f, -49f));
        foreach (var (x, z) in new[] { (-86.8f, -58f), (-50.9f, -60f) }) Block("floortile", x, 3.05f, z, 2f, 6.1f, 3f, bathTile);
        for (int i = 0; i < 9; i++) { Block("metal", -85.7f, 0.7f + i * 0.6f, -58f, 0.16f, 0.1f, 0.9f, galv, MoveSurface.Sound.Metal, 0, true); Block("metal", -52f, 0.7f + i * 0.6f, -60f, 0.16f, 0.1f, 0.9f, galv, MoveSurface.Sound.Metal, 0, true); }
        // Left behind
        foreach (var (x, z, c) in new[] { (-76f, -50f, 0), (-60f, -61f, 2), (-81f, -47.5f, 3) }) ShapeKit.Feel(kit.Spin("metal", new Vector3(x, 0.02f, z), Quaternion.identity, new[] { new Vector2(0.5f, 0.02f), new Vector2(0.9f, 0f), new Vector2(1.08f, 0.2f), new Vector2(0.9f, 0.4f), new Vector2(0.55f, 0.38f), new Vector2(0.5f, 0.02f) }, 14, k => k % 2 == 0 ? party[c] * 0.7f : ivory), MoveSurface.Sound.Soft, false, 1.35f);
        Chair(new Vector3(-73f, deck, -42.2f), Quaternion.Euler(0, 200, 0)); Chair(new Vector3(-61f, 0, -52f), Quaternion.Euler(-88, 40, 0));
        for (int i = 0; i < 18; i++) Patch("snow", new Vector3(kit.Rand(-86f, -52f), 0.03f + i * 0.0006f, kit.Rand(-62f, -46f)), kit.Rand(0.8f, 2.4f), water * 1.35f);
        foreach (float x in new[] { -82f, -74f, -62f, -54f }) foreach (float z in new[] { -38f, -51f, -60f, -72f }) Panel(x, 9, z, 1.6f, 1.6f, ShapeKit.Hex("#DFFFF8"), (x + z) % 5 == 0 ? 0f : 2.7f, 4.6f);
        // Light from under the water
        foreach (var (x, z) in new[] { (-78f, -54f), (-60f, -55f) }) kit.lamps.Add(new ShapeKit.Lamp { at = new Vector3(x, 0.7f, z), colour = new Color(0.2f, 1.5f, 1.3f), reach = 4f });
        Words("NO RUNNING", new Vector3(-69, 5, -34.03f), 0, 0.1f, water.gamma * 0.6f + Color.black);
    }

    // ---- Freight Hall ----

    static void Container(float x, float y, float z, float yaw, Color c, bool open = false)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        const float l = 6.4f, h = 2.6f, w = 2.6f;
        Vector3 P(float a, float b, float d) => new Vector3(x, y, z) + q * new Vector3(a, b, d);
        void B(float a, float b, float d, float sx, float sy, float sz, Color k) => ShapeKit.Feel(kit.Box("metal", P(a, b, d), q, new Vector3(sx, sy, sz), k, true, 0.03f), MoveSurface.Sound.Metal);
        if (!open) B(0, h / 2f, 0, l, h, w, c);
        else
        {
            B(0, 0.08f, 0, l, 0.16f, w, c * 0.6f); B(0, h - 0.06f, 0, l, 0.12f, w, c);
            B(0, h / 2f, w / 2f - 0.06f, l, h - 0.3f, 0.12f, c); B(0, h / 2f, -w / 2f + 0.06f, l, h - 0.3f, 0.12f, c);
        }
        for (int i = 0; i < 9; i++)
            foreach (float s in new[] { -1f, 1f }) Bar("metal", P(-l / 2f + 0.55f + i * 0.66f, h / 2f, s * (w / 2f + 0.02f)), q, new Vector3(0.26f, h - 0.34f, 0.06f), c * 0.82f);
        foreach (float s in new[] { -1f, 1f }) foreach (float t in new[] { -1f, 1f }) ShapeKit.Feel(kit.Box("metal", P(s * (l / 2f - 0.05f), h / 2f, t * (w / 2f - 0.02f)), q, new Vector3(0.16f, h, 0.16f), c * 0.7f, true, 0.02f), MoveSurface.Sound.Metal, true);
        if (!open) foreach (float t in new[] { -0.3f, 0.3f }) Bar("metal", P(l / 2f + 0.03f, h / 2f, t), q, new Vector3(0.05f, h - 0.3f, 0.06f), galv);
    }

    static void FreightHall()
    {
        Begin("Freight Hall", new Color(0.10f, 0.115f, 0.14f), new Color(0.075f, 0.08f, 0.095f), 1f);
        Shell(-112, -64, -26, 12, 0, 12, new Skin { high = ShapeKit.Hex("#8A8F92"), low = ShapeKit.Hex("#5E6B66"), lowTop = 3f, floor = "plaster", ground = ShapeKit.Hex("#7F868A"), ground2 = ShapeKit.Hex("#7A8185"), roof = darkWall * 0.8f, frame = darkWall, skirt = tar },
            new Door(1, -2, 3.4f, 0, 3.2f), new Door(0, -70, 3.4f, 0, 3.4f), new Door(2, -75, 3.4f, 0, 3.4f));
        Color[] c = { ShapeKit.Hex("#A8402E"), ShapeKit.Hex("#2E5F86"), ShapeKit.Hex("#C08A2C"), ShapeKit.Hex("#3E7355"), ShapeKit.Hex("#8C8F8E"), ShapeKit.Hex("#7A4E86") };
        // Stacks with lanes between them. Steps of one, two and three high, so you can climb.
        Container(-72, 0, -10, 0, c[0]); Container(-72, 0, -13.2f, 0, c[1], true); Container(-72.6f, 2.6f, -10.2f, 4, c[2]);
        Container(-82, 0, -9, 90, c[3]); Container(-85.4f, 0, -9, 90, c[4]); Container(-83.6f, 2.6f, -9.4f, 90, c[0]); Container(-83.8f, 5.2f, -9, 86, c[1]);
        Container(-82, 0, 4, 0, c[2], true); Container(-82, 2.6f, 4, 0, c[5]); Container(-75, 0, 6.6f, 12, c[4]);
        Container(-94, 0, 5, 90, c[1]); Container(-94, 2.6f, 5, 90, c[3], true); Container(-97.4f, 0, 5, 90, c[0]);
        Container(-95, 0, -7, 0, c[5]); Container(-95, 0, -10.4f, 0, c[2]); Container(-95.4f, 2.6f, -8.6f, 0, c[4]); Container(-102, 0, -8.6f, 90, c[3], true);
        Container(-92, 0, -20, 8, c[0]); Container(-83, 0, -21, -6, c[3]); Container(-106.6f, 0, 3, 90, c[2]); Container(-106.8f, 2.6f, 3.4f, 90, c[1]); Container(-107, 5.2f, 3, 92, c[5]);
        Container(-104, 0, -21, 0, c[4], true);
        // The crane, with something still on the hook
        foreach (float z in new[] { -24f, 10f }) ShapeKit.Feel(kit.Box("metal", new Vector3(-88, 10.6f, z), Quaternion.identity, new Vector3(47.6f, 0.6f, 0.5f), hazard, true, 0.04f), MoveSurface.Sound.Metal, true);
        ShapeKit.Feel(kit.Box("metal", new Vector3(-89, 11.2f, -7), Quaternion.identity, new Vector3(1.2f, 0.7f, 35f), hazard, true, 0.05f), MoveSurface.Sound.Metal, true);
        foreach (float x in new[] { -90.6f, -87.4f }) Bar("metal", new Vector3(x, 9.9f, -1), Quaternion.identity, new Vector3(0.06f, 2.4f, 0.06f), tar);
        Container(-89, 6.1f, -1, 0, c[2]);
        Pallets(new Vector3(-68f, 0, 8), 10, 6); Pallets(new Vector3(-67f, 0, -20f), 24, 4); Crate(new Vector3(-69f, 0, -22.4f), 12, 1.4f); Crate(new Vector3(-88.4f, 0, -3.4f), 30, 1.2f); Crate(new Vector3(-110f, 0, -12f), 5, 1.4f); Crate(new Vector3(-110f, 1.4f, -12f), 25, 1f);
        for (int i = 0; i < 10; i++) Patch("plaster", new Vector3(kit.Rand(-110f, -66f), 0.012f + i * 0.0006f, kit.Rand(-24f, 10f)), kit.Rand(0.8f, 2.2f), tar * 1.6f);
        foreach (float x in new[] { -106f, -94f, -82f, -70f }) foreach (float z in new[] { -18f, -3f, 8f }) Panel(x, 12, z, 1.6f, 0.8f, cool, (x + z * 3) % 7 == 0 ? 0f : 4.2f, 5.6f);
        RedLamp(new Vector3(-111.5f, 6f, -7), 3f, 5f); RedLamp(new Vector3(-88f, 9.9f, -23.6f), 2.6f, 5f);
        Words("BAY 13", new Vector3(-111.97f, 8f, -7), -90, 0.22f, hazard.gamma);
    }

    // ---- Boiler Works ----

    static void Boiler(float x, float z, float length, bool alight)
    {
        var at = new Vector3(x, 1.9f, z);
        Quaternion q = Quaternion.Euler(90, 0, 0); // lies along z
        float h = length / 2f;
        GameObject tank = kit.Spin("metal", at, q, new[] { new Vector2(0.01f, -h - 0.35f), new Vector2(1.1f, -h - 0.2f), new Vector2(1.65f, -h + 0.25f), new Vector2(1.65f, h - 0.25f), new Vector2(1.1f, h + 0.2f), new Vector2(0.01f, h + 0.35f) }, 16, k => k == 2 ? rust * 1.1f : rust * 0.8f);
        ShapeKit.Feel(tank, MoveSurface.Sound.Metal);
        for (int i = 0; i < 4; i++) kit.Spin("metal", at + new Vector3(0, 0, -h + 0.6f + i * (length - 1.2f) / 3f), q, new[] { new Vector2(1.66f, -0.1f), new Vector2(1.74f, -0.1f), new Vector2(1.74f, 0.1f), new Vector2(1.66f, 0.1f) }, 16, k => brass, 0f, false);
        foreach (float s in new[] { -1f, 1f }) Block("plaster", x, 0.3f, z + s * h * 0.6f, 3f, 0.6f, 0.8f, sooty);
        // The fire door
        Vector3 door = at + new Vector3(0, -0.1f, -h - 0.3f);
        kit.Box("metal", door, Quaternion.identity, new Vector3(1.3f, 1.1f, 0.14f), tar * 1.4f, false, 0.03f);
        for (int i = 0; i < 4; i++) Bar("glow", door + new Vector3(-0.4f + i * 0.27f, 0, -0.08f), Quaternion.identity, new Vector3(0.14f, 0.7f, 0.05f), alight ? ShapeKit.Glow(ShapeKit.Hex("#FF7A22")) : tar);
        if (!alight) return;
        kit.lamps.Add(new ShapeKit.Lamp { at = door + new Vector3(0, 0, -1f), colour = new Color(3.4f, 1.2f, 0.35f), reach = 3.6f });
        Halo(door + new Vector3(0, 0, -0.2f), Vector3.right * 1.5f, Vector3.up * 1.3f, new Color(1f, 0.45f, 0.12f, 0.4f));
    }

    static void BoilerWorks()
    {
        Begin("Boiler Works", new Color(0.14f, 0.09f, 0.075f), new Color(0.11f, 0.06f, 0.045f), 0.95f);
        Color wall = ShapeKit.Hex("#8A6A5C");
        Shell(-82, -48, 18, 70, 0, 11, new Skin { high = wall, low = sooty, lowTop = 1.8f, floor = "floortile", ground = ShapeKit.Hex("#6F6660"), ground2 = ShapeKit.Hex("#675E58"), roof = sooty * 0.7f, frame = darkWall, skirt = tar },
            new Door(1, 30, 3.4f, 0, 3.2f), new Door(1, 65, 3.4f, 0, 3.4f), new Door(2, -70, 3.4f, 0, 3.4f));
        for (int i = 0; i < 3; i++) { Boiler(-76f, 30f + i * 13.4f, 7.5f, i != 1); Boiler(-60.5f, 27f + i * 13.4f, 7.5f, i != 2); }
        // A catwalk down the middle, four metres up, with a way up at each end
        ShapeKit.Feel(kit.Box("metal", new Vector3(-68.2f, Up - 0.1f, 44), Quaternion.identity, new Vector3(3f, 0.2f, 34f), steel, true, 0.03f), MoveSurface.Sound.Metal);
        for (int i = 0; i < 17; i++) Bar("metal", new Vector3(-68.2f, Up + 0.012f, 28f + i * 2f), Quaternion.identity, new Vector3(2.9f, 0.02f, 0.08f), steel * 0.6f);
        foreach (float s in new[] { -1f, 1f })
        {
            ShapeKit.Feel(kit.Box("metal", new Vector3(-68.2f + s * 1.45f, Up + 0.95f, 44), Quaternion.identity, new Vector3(0.09f, 0.09f, 34f), hazard, true, 0.02f), MoveSurface.Sound.Metal, true);
            for (int i = 0; i <= 17; i++) Bar("metal", new Vector3(-68.2f + s * 1.45f, Up + 0.45f, 27f + i * 2f), Quaternion.identity, new Vector3(0.06f, 0.95f, 0.06f), hazard * 0.8f);
        }
        foreach (float z in new[] { 30f, 38f, 46f, 54f }) foreach (float s in new[] { -1.3f, 1.3f }) Bar("metal", new Vector3(-68.2f + s, (Up - 0.2f) / 2f, z), Quaternion.identity, new Vector3(0.16f, Up - 0.2f, 0.16f), steel * 0.7f);
        Ramp("metal", new Vector3(-68.2f, 0, 68.6f), new Vector3(-68.2f, Up, 60.9f), 2.6f, steel, MoveSurface.Sound.Metal);
        Ramp("metal", new Vector3(-68.2f, 0, 19.4f), new Vector3(-68.2f, Up, 27.1f), 2.6f, steel, MoveSurface.Sound.Metal);
        // Pipes everywhere: all of them can be held
        for (int i = 0; i < 6; i++)
        {
            float z = 26f + i * 7f;
            Duct("metal", i % 2 == 0 ? rust : galv * 0.8f, i % 3 == 0 ? 0.36f : 0.22f, new Vector3(-81.6f, 7.4f + i % 2, z), new Vector3(-48.4f, 7.4f + i % 2, z));
            Duct("metal", brass, 0.18f, new Vector3(-76f, 3.5f, z), new Vector3(-76f, 7.4f + i % 2, z)); Duct("metal", brass, 0.18f, new Vector3(-60.5f, 3.5f, z), new Vector3(-60.5f, 7.4f + i % 2, z));
        }
        Duct("metal", rust, 0.5f, new Vector3(-81.3f, 9.6f, 19f), new Vector3(-81.3f, 9.6f, 69f)); Duct("metal", rust, 0.5f, new Vector3(-48.7f, 9.6f, 19f), new Vector3(-48.7f, 9.6f, 69f));
        // Dials on the wall, all in the red
        for (int i = 0; i < 7; i++) { var at = new Vector3(-81.95f, 2.6f + i % 2 * 0.9f, 24f + i * 6.4f); kit.Spin("metal", at, Quaternion.Euler(0, 0, -90), new[] { new Vector2(0.42f, 0f), new Vector2(0.42f, 0.1f), new Vector2(0.36f, 0.1f), new Vector2(0.01f, 0.08f) }, 14, k => k < 2 ? brass : ivory, 0f, false); Bar("metal", at + new Vector3(0.12f, 0.08f, -0.08f), Quaternion.Euler(45, 0, 0), new Vector3(0.02f, 0.3f, 0.04f), redBox); }
        Pallets(new Vector3(-51f, 0, 22f), 14, 5); Crate(new Vector3(-50.2f, 0, 45f), 8, 1.2f); Crate(new Vector3(-50.4f, 0, 46.6f), -20, 1.2f); Crate(new Vector3(-50.2f, 1.2f, 45.8f), 12, 1f); Block("metal", -55f, 0.6f, 60f, 3f, 1.2f, 1.2f, redBox * 0.8f, MoveSurface.Sound.Metal, 20);
        for (int i = 0; i < 10; i++) Patch("plaster", new Vector3(kit.Rand(-80f, -50f), 0.012f + i * 0.0006f, kit.Rand(20f, 68f)), kit.Rand(0.8f, 2f), tar * 1.4f);
        foreach (float z in new[] { 24f, 38f, 52f, 65f }) { Panel(-54.5f, 11, z, 1.2f, 0.6f, warm, z == 38f ? 0f : 3f, 4.6f); Panel(-68.2f, 11, z, 1.2f, 0.6f, warm, z == 52f ? 0f : 3f, 4.6f); }
        RedLamp(new Vector3(-81.4f, 6.4f, 44f), 3.4f, 5.5f); RedLamp(new Vector3(-65f, 10.2f, 69.5f), 3f, 5.5f); RedLamp(new Vector3(-48.6f, 4.2f, 30f), 2f, 3.4f);
        Words("PRESSURE IS NORMAL", new Vector3(-65, 6f, 69.97f), 0, 0.08f, hazard.gamma);
    }

    // ---- Tunnels of the outer loop ----

    static void OuterWays()
    {
        var up = new Color(0.10f, 0.13f, 0.16f); var down = new Color(0.08f, 0.10f, 0.12f);
        void Sign(string text, float x, float z, float facing, float y = 2.9f) => Words(text, new Vector3(x, y, z), facing, 0.022f, hazard.gamma);
        // Short ways between the inner and the outer loop
        Begin("Garden Way", up, down, 0.8f);
        Shell(-1.7f, 1.7f, 50.5f, 56, 0, 3.2f, Bare(), new Door(0, 0, 3.4f, 0, 3.2f, true), new Door(2, 0, 3.4f, 0, 3.2f, true)); Twin(0, 3.2f, 53, false, 1.4f, 3f);
        Begin("Boiler Way", up, down, 0.8f);
        Shell(-47.5f, -42.2f, 28.3f, 31.7f, 0, 3.2f, Bare(), new Door(1, 30, 3.4f, 0, 3.2f, true), new Door(3, 30, 3.4f, 0, 3.2f, true)); Twin(-45, 3.2f, 30, true, 1.3f, 3f);
        Begin("Freight Way", up, down, 0.8f);
        Shell(-63.5f, -56.5f, -3.7f, -0.3f, 0, 3.2f, Bare(), new Door(1, -2, 3.4f, 0, 3.2f, true), new Door(3, -2, 3.4f, 0, 3.2f, true)); Twin(-60, 3.2f, -2, true, 1.4f, 3f);
        Begin("Baths Way", up, down, 0.8f);
        Shell(-49.5f, -42.2f, -39.7f, -36.3f, 0, 3.4f, Bare(), new Door(1, -38, 3.4f, 0, 3.4f, true), new Door(3, -38, 3.4f, 0, 3.4f, true)); Twin(-46, 3.4f, -38, true, 1.4f, 3f);
        Begin("Car Park Way", up, down, 0.8f);
        Shell(10.3f, 13.7f, -67.5f, -62.5f, 0, 3.2f, Bare(), new Door(0, 12, 3.4f, 0, 3.2f, true), new Door(2, 12, 3.4f, 0, 3.2f, true)); Panel(12, 3.2f, -65, 1f, 1f, warm, 1.1f, 2.6f);
        Begin("Office Way", up, down, 0.8f);
        Shell(70.5f, 75.5f, -21.7f, -18.3f, 0, 3.2f, Bare(), new Door(1, -20, 3.4f, 0, 3.2f, true), new Door(3, -20, 3.4f, 0, 3.2f, true)); Twin(73, 3.2f, -20, true, 1.4f, 3f);
        Begin("Street Way", up, down, 0.8f);
        Shell(70.5f, 75.5f, 4.2f, 7.6f, 0, 3.2f, Bare(), new Door(1, 5.9f, 3.4f, 0, 3.2f, true), new Door(3, 5.9f, 3.4f, 0, 3.2f, true)); Twin(73, 3.2f, 5.9f, true, 1.2f, 3f);

        Begin("Ring East", up, down, 1f);
        Shell(44.5f, 75.5f, 34.3f, 37.7f, 0, 3.4f, Bare(), new Door(1, 36, 3.4f, 0, 3.2f, true), new Door(3, 36, 3.4f, 0, 3.2f, true));
        foreach (float x in new[] { 49f, 57f, 65f, 73f }) Twin(x, 3.4f, 36, true, x == 65f ? 0f : 1.7f, 3.4f);
        for (int i = 0; i < 6; i++) Patch("snow", new Vector3(45.5f + i * 1.3f, 0.012f + i * 0.0006f, kit.Rand(35f, 37f)), kit.Rand(0.4f, 1f), snowWhite);
        RedLamp(new Vector3(65f, 2.9f, 34.7f), 1.6f, 3f); Crate(new Vector3(60f, 0, 37f), 12, 1f); Pallets(new Vector3(69f, 0, 35.2f), 5, 3);
        Begin("Street Office Way", up, down, 0.8f);
        Shell(97.3f, 100.7f, -5.5f, -0.5f, 0, 3.4f, Bare(), new Door(0, 99, 3.4f, 0, 3.4f, true), new Door(2, 99, 3.4f, 0, 3.4f, true)); Twin(99, 3.4f, -3, false, 1.4f, 3f);

        Begin("Ring North East", up, down, 1.1f);
        Shell(22.5f, 103, 75, 81, 0, 4.4f, Bare(), new Door(3, 78, 5, 0, 4, true), new Door(2, 100, 5, 0, 4));
        Shell(97, 103, 54.5f, 74.5f, 0, 4.4f, Bare(), new Door(0, 100, 5, 0, 4, true), new Door(2, 100, 5, 0, 4, true));
        for (int i = 0; i < 8; i++) Twin(28f + i * 9.6f, 4.4f, 78, true, i % 4 == 2 ? 0f : 2.6f, 4f); foreach (float z in new[] { 58f, 68f }) Twin(100, 4.4f, z, false, 2.4f, 4f);
        RedLamp(new Vector3(47f, 3.6f, 80.6f), 2.2f, 4f); RedLamp(new Vector3(85.6f, 3.6f, 75.4f), 2.2f, 4f);
        Duct("metal", rust, 0.3f, new Vector3(23f, 3.9f, 80.5f), new Vector3(102.5f, 3.9f, 80.5f)); Duct("metal", galv, 0.18f, new Vector3(23f, 3.4f, 80.7f), new Vector3(102.5f, 3.4f, 80.7f));
        Car(62f, 79f, 84, ShapeKit.Hex("#7A7A72")); Block("plaster", 38f, 0.5f, 76.6f, 3f, 1f, 0.7f, hazard * 0.9f); Block("plaster", 41.6f, 0.5f, 79.4f, 3f, 1f, 0.7f, hazard * 0.9f); Crate(new Vector3(78f, 0, 76.4f), 20, 1.4f); Crate(new Vector3(79.6f, 0, 76.6f), -8, 1.2f); Pallets(new Vector3(98.6f, 0, 64f), 10, 5);
        for (int i = 0; i < 9; i++) Tuft(new Vector3(23f + i * i * 0.35f, 0, i % 2 == 0 ? 75.5f : 80.4f), kit.Rand(0.4f, 0.8f));

        Begin("Ring South East", up, down, 1.1f);
        Shell(46.5f, 99, -93, -87, 0, 4.4f, Bare(0.9f), new Door(3, -90, 5, 0, 4, true), new Door(0, 96, 5, 0, 4));
        Shell(93, 99, -86.5f, -46.5f, 0, 4.4f, Bare(0.9f), new Door(2, 96, 5, 0, 4, true), new Door(0, 96, 3.4f, 0, 3.4f, true));
        for (int i = 0; i < 5; i++) Twin(52f + i * 10.4f, 4.4f, -90, true, i == 2 ? 0f : 2.6f, 4f); foreach (float z in new[] { -80f, -69f, -59f, -50f }) Twin(96, 4.4f, z, false, z == -69f ? 0f : 2.6f, 4f);
        RedLamp(new Vector3(73f, 3.6f, -87.4f), 2.2f, 4f); RedLamp(new Vector3(98.6f, 3.6f, -69f), 2.2f, 4f);
        Duct("metal", rust, 0.3f, new Vector3(47f, 3.9f, -92.5f), new Vector3(98.5f, 3.9f, -92.5f), new Vector3(98.5f, 3.9f, -47f));
        Block("plaster", 58f, 0.5f, -91.4f, 3f, 1f, 0.7f, hazard * 0.9f); Block("plaster", 61.6f, 0.5f, -88.6f, 3f, 1f, 0.7f, hazard * 0.9f); Car(82f, -91.2f, 96, ShapeKit.Hex("#53506A"), true); Crate(new Vector3(94.4f, 0, -63f), 14, 1.4f); Pallets(new Vector3(97.6f, 0, -55f), 0, 6);

        Begin("Ring West", up, down, 1f);
        Shell(-47.5f, -22.5f, 63.3f, 66.7f, 0, 3.4f, Bare(), new Door(1, 65, 3.4f, 0, 3.4f, true), new Door(3, 65, 3.4f, 0, 3.4f, true));
        foreach (float x in new[] { -43f, -35f, -27f }) Twin(x, 3.4f, 65, true, x == -35f ? 0f : 1.7f, 3.4f); RedLamp(new Vector3(-35, 2.9f, 66.4f), 1.6f, 3f); Crate(new Vector3(-31f, 0, 64f), 10, 1f);
        Begin("Boiler Freight Way", up, down, 0.8f);
        Shell(-71.7f, -68.3f, 12.5f, 17.5f, 0, 3.4f, Bare(), new Door(0, -70, 3.4f, 0, 3.4f, true), new Door(2, -70, 3.4f, 0, 3.4f, true)); Twin(-70, 3.4f, 15, false, 1.4f, 3f);
        Begin("Freight Baths Way", up, down, 0.8f);
        Shell(-76.7f, -73.3f, -33.5f, -26.5f, 0, 3.4f, Bare(), new Door(0, -75, 3.4f, 0, 3.4f, true), new Door(2, -75, 3.4f, 0, 3.4f, true)); Twin(-75, 3.4f, -30, false, 1.4f, 3f);
        Begin("Baths Car Park Way", up, down, 0.8f);
        Shell(-49.5f, -34.5f, -74.7f, -71.3f, 0, 3.4f, Bare(), new Door(1, -73, 3.4f, 0, 3.4f, true), new Door(3, -73, 3.4f, 0, 3.4f, true)); Twin(-45, 3.4f, -73, true, 1.5f, 3.2f); Twin(-38, 3.4f, -73, true, 1.5f, 3.2f);

        // Where each way leads
        Sign("GARDEN", 0, 49.97f, 0, 3.42f); Sign("BOILER WORKS", -41.68f, 30, -90, 3.3f); Sign("FREIGHT HALL", -55.97f, -2, -90, 3.5f); Sign("BATHS", -41.68f, -38, -90, 3.3f);
        Sign("CAR PARK", 12, -61.97f, 180, 3.42f); Sign("OFFICES", 69.98f, -20, 90, 3.3f); Sign("NIGHT STREET", 69.98f, 5.9f, 90, 3.3f); Sign("NIGHT STREET", 43.97f, 36, 90, 3.5f);
    }

    static readonly Vector3[] OuterSpots =
    {
        new Vector3(-10, 0, 60), new Vector3(10, 0, 74), new Vector3(-9, 0, 88), new Vector3(9, 0, 88), new Vector3(-19, 0, 70), new Vector3(19, 0, 97), // Garden
        new Vector3(99.5f, 0, 8), new Vector3(99.5f, 0, 28), new Vector3(99.5f, 0, 48), new Vector3(79.5f, 0, 22), new Vector3(119.4f, 0, 34), new Vector3(79.5f, 0, 42), // Night Street
        new Vector3(83, 0, -9), new Vector3(100, 0, -19), new Vector3(83, 0, -28), new Vector3(100, 0, -28.2f), new Vector3(90, 0, -43), new Vector3(115, 0, -20), // Offices
        new Vector3(-10, 0, -72), new Vector3(24, 0, -76), new Vector3(43, 0, -100), new Vector3(16, 0, -100), new Vector3(-9, 0, -100), new Vector3(-22, 0, -100), new Vector3(2, 0, -88), new Vector3(-28, 0, -78), // Car Park
        new Vector3(-55, 0, -38), new Vector3(-80, 0, -52), new Vector3(-58, 0, -53), new Vector3(-84, 0, -72), new Vector3(-56, 0, -73), new Vector3(-68.2f, 1.2f, -55), // Baths
        new Vector3(-68, 0, 0), new Vector3(-88.5f, 0, 8), new Vector3(-89, 0, -14), new Vector3(-102, 0, -2), new Vector3(-108, 0, -16), new Vector3(-76, 0, -18), // Freight Hall
        new Vector3(-52, 0, 30), new Vector3(-72, 0, 36), new Vector3(-54, 0, 55), new Vector3(-79.8f, 0, 64), new Vector3(-68.2f, Up, 44), new Vector3(-64.6f, 0, 48), // Boiler Works
        new Vector3(60, 0, 35.6f), new Vector3(50, 0, 78), new Vector3(90, 0, 78), new Vector3(70, 0, -90), new Vector3(96, 0, -75), new Vector3(-35, 0, 65)
    };

    static readonly Vector3[] OuterCores =
    {
        new Vector3(-18f, 0.14f, 97f), new Vector3(17f, 0.14f, 60f), new Vector3(118.8f, 0.14f, 51.6f), new Vector3(79f, 0.14f, 30.5f), new Vector3(110f, 0.14f, -43.8f), new Vector3(79f, 0.14f, -44f),
        new Vector3(42f, 0.14f, -117.6f), new Vector3(-30.5f, 2.34f, -95f), new Vector3(-86f, 0.14f, -74f), new Vector3(-79f, 0.14f, -55f), new Vector3(-109.6f, 0.14f, 9.6f), new Vector3(-99f, 0.14f, -14f), new Vector3(-80f, 0.14f, 21f), new Vector3(-68.2f, Up + 0.14f, 50f)
    };
}
