using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Builds the big map: thirteen places in two loops. This file has the inner six and the building blocks; BigMapOuter.cs has the rest. The Pit (with the lift) is in the middle, the Cold Store is east, the
/// Snow Lounge north-east, the Chair Room north, the Long Hall west and the Yellow Rooms south.
/// Every place is its own set of meshes, so the headset can skip the ones you can't see.
/// Running it again rebuilds it from scratch, so change this file and never the scene.
/// </summary>
public static partial class StaffFloorBuilder
{
    public const string BigScenePath = "Assets/Scenes/BigMap.unity";
    const string BigLevel = "Assets/Levels/Big Map ";
    const float Dim = 0.62f; // all ceiling lights together: higher is brighter and less scary
    const float Up = 4f, HubRoof = 9f; // height of the upper level, and of the Pit's ceiling

    // Colours
    static readonly Color bluegrey = ShapeKit.Hex("#9DB0BC"), paleTile = ShapeKit.Hex("#93A1AD"), coldWall = ShapeKit.Hex("#A8B4BE"), darkWall = ShapeKit.Hex("#6B757E"), tar = ShapeKit.Hex("#1C1E22"),
        hazard = ShapeKit.Hex("#E3B21F"), tableBlue = ShapeKit.Hex("#3E8AA8"), redBox = ShapeKit.Hex("#B5161B"), galv = ShapeKit.Hex("#9AA6B0"), pine = ShapeKit.Hex("#A8763E"),
        paper = ShapeKit.Hex("#D8C261"), paperDark = ShapeKit.Hex("#B89E45"), carpet = ShapeKit.Hex("#B9A45A"), ceilingYellow = ShapeKit.Hex("#D6C87E"),
        ochre = ShapeKit.Hex("#C79A3E"), ochreFloor = ShapeKit.Hex("#A8853F"), mahogany = ShapeKit.Hex("#5E2716"), slate = ShapeKit.Hex("#2A3A3C"), lilac = ShapeKit.Hex("#8E8FA8"),
        lemon = ShapeKit.Hex("#DCC560"), snowWhite = ShapeKit.Hex("#F2F6FA"), orangeWood = ShapeKit.Hex("#B8621F"), cool = ShapeKit.Hex("#E6F6FF"), warm = ShapeKit.Hex("#FFF3B8");
    static readonly Color[] party = { ShapeKit.Hex("#FF3226"), ShapeKit.Hex("#38E04A"), ShapeKit.Hex("#FFC41F"), ShapeKit.Hex("#2F62FF"), ShapeKit.Hex("#D43CFF") };

    class Zone
    {
        public string name;
        public ShapeKit kit;
        public Color up, down;
        public float skyRadius;
        public readonly List<Bounds> boxes = new List<Bounds>();
        public readonly List<(Vector3 at, Vector3 u, Vector3 v, Color c)> halos = new List<(Vector3, Vector3, Vector3, Color)>();
    }

    static readonly List<Zone> zones = new List<Zone>();
    static Zone zone;

    static void Begin(string name, Color ambientUp, Color ambientDown, float cell = 0.8f, float skyRadius = 0f)
    {
        var root = new GameObject(name) { isStatic = true };
        root.transform.SetParent(GameObject.Find("Room").transform, false);
        kit = new ShapeKit(root.transform) { cell = cell };
        zones.Add(zone = new Zone { name = name, kit = kit, up = ambientUp * 0.8f, down = ambientDown * 0.8f, skyRadius = skyRadius });
    }

    [MenuItem("VR Game/Rebuild Big Map")]
    public static void BuildBig()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildBigNow();
    }

    public static string BuildBigNow()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Random.InitState(5);
        GymBuilder.weakWalls = 0;
        zones.Clear();
        var room = new GameObject("Room") { isStatic = true };
        var place = room.AddComponent<Place>();
        place.radius = 200f;

        Pit(out ShapeKit deck);
        Canteen();
        ColdStore();
        SnowLounge();
        ChairRoom();
        LongHall();
        YellowRooms();
        Tunnels();
        Outer();
        Diggings();
        ShutterFrames();

        var allLamps = zones.SelectMany(z => z.kit.lamps).ToList();
        int corners = 0;
        string report = "shapes " + watch.ElapsedMilliseconds + " ms; ";
        var day = new Color(2.3f, 2.6f, 2.9f);
        foreach (Zone z in zones)
        {
            z.kit.lamps.Clear();
            var whole = z.boxes[0];
            foreach (Bounds box in z.boxes) whole.Encapsulate(box);
            z.kit.lamps.AddRange(allLamps.Where(l => whole.SqrDistance(l.at) < l.reach * l.reach * 16f)); // the ones that can reach it
            z.kit.Bake(new Vector3(0, Top - 0.3f, 0), z.skyRadius, day, z.up, z.down);
            z.kit.Place(BigLevel + z.name + ".asset", Surface);
            Halos(z);
            corners += z.kit.Corners;
            report += z.name + " " + z.kit.Corners + ", ";
        }
        deck.lamps.AddRange(allLamps);
        deck.Bake(new Vector3(0, Top - 0.3f, 0), 4.2f, day, zones[0].up, zones[0].down);
        deck.Place("Assets/Levels/Lift.asset", Surface);
        foreach (Transform part in lift.GetComponentsInChildren<Transform>(true)) part.gameObject.isStatic = false; // it moves
        report += "light " + watch.ElapsedMilliseconds + " ms; ";

        Scenery();
        Object.FindAnyObjectByType<MirrorTwin>().mirrorZ = -12f;
        Object.FindAnyObjectByType<MirrorTwin>().showWithin = 7.5f;
        walkingPath = "Assets/Levels/Big Map Walking.asset";
        walkingBounds = new Bounds(new Vector3(5, 3.5f, -10), new Vector3(238, 9f, 224));
        HuntParts();
        var hunt = Object.FindAnyObjectByType<Hunt>();
        hunt.coreSpots = CoreSpots.Concat(OuterCores).ToArray();
        hunt.playTime = 600f; // a longer way to carry things
        hunt.liftTime = 45f;
        foreach (HuntBot one in hunt.bots)
        {
            one.sight = 18f;
            one.hearing = 15f;
            one.travelSpeed = 4f;
        }
        foreach (Runner worker in Object.FindObjectsByType<Runner>()) worker.jogSpeed = 3.3f; // further to go
        HatShopParts();
        Shutters();
        place.spots = Spots.Concat(OuterSpots).ToArray();
        GoreShapes.Make();
        GoreShapes.Before(place.spots, Vector3.zero);
        Moods();
        zones[0].boxes.Add(new Bounds(new Vector3(0, 18f, 0), new Vector3(12, 19, 12))); // the shaft
        zones[0].boxes.Add(new Bounds(new Vector3(0, -4.5f, 0), new Vector3(9, 5, 9))); // the waiting room
        report += Seen();
        report += CheckSpots(hunt);

        EditorSceneManager.SaveScene(scene, BigScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BigScenePath, true) };
        AssetDatabase.SaveAssets();
        kit = null;
        report += "corners " + corners + "; all " + watch.ElapsedMilliseconds + " ms";
        Debug.Log("Big map: " + report);
        return report;
    }

    // ---- Building blocks ----

    struct Door
    {
        public int side; // 0 north, 1 east, 2 south, 3 west
        public float at, wide, low, high;
        public bool open; // the neighbour draws the sides
        public Door(int side, float at, float wide, float low, float high, bool open = false) { this.side = side; this.at = at; this.wide = wide; this.low = low; this.high = high; this.open = open; }
    }

    class Skin
    {
        public string wall = "plaster", floor = "floortile", ceiling = "plaster";
        public Color high = coldWall, low = coldWall, skirt = darkWall, ground = paleTile, ground2 = paleTile, roof = darkWall, frame = darkWall;
        public float lowTop = 0f;
        public MoveSurface.Sound step = MoveSurface.Sound.Stone;
        public bool hasFloor = true, hasRoof = true;
    }

    static GameObject Solid(Vector3 at, Vector3 size, MoveSurface.Sound sound = MoveSurface.Sound.Stone, Quaternion? turn = null, bool grab = false, float slip = 0f)
    {
        var body = new GameObject("Solid") { isStatic = true };
        body.transform.SetParent(GameObject.Find("Room").transform, false);
        body.transform.SetPositionAndRotation(at, turn ?? Quaternion.identity);
        body.AddComponent<BoxCollider>().size = size;
        ShapeKit.Feel(body, sound, grab, 1f, slip);
        return body;
    }

    /// <summary>A box without cut edges, for thin or far-off parts: a quarter of the corners.</summary>
    static void Bar(string material, Vector3 at, Quaternion turn, Vector3 size, Color c)
    {
        Vector3 h = size * 0.5f;
        for (int i = 0; i < 3; i++)
            for (int s = -1; s <= 1; s += 2)
            {
                int j = (i + 1) % 3, k = (i + 2) % 3;
                Vector3 P(float a, float b) { Vector3 p = default; p[i] = h[i] * s; p[j] = h[j] * a; p[k] = h[k] * b; return at + turn * p; }
                Vector3 n = default; n[i] = s;
                kit.Quad(material, P(-1, -1), P(1, -1), P(1, 1), P(-1, 1), turn * n, c);
            }
    }

    static void Floor(string material, float x0, float x1, float z0, float z1, float y, Color a, Color b, MoveSurface.Sound sound, float thick = 1f, float over = 0.5f)
    {
        if (a == b) kit.Quad(material, new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x0, y, z1), Vector3.up, a);
        else
            for (float x = Mathf.Floor(x0 / 2f) * 2f; x < x1; x += 2f)
                for (float z = Mathf.Floor(z0 / 2f) * 2f; z < z1; z += 2f)
                {
                    float xa = Mathf.Max(x, x0), xb = Mathf.Min(x + 2f, x1), za = Mathf.Max(z, z0), zb = Mathf.Min(z + 2f, z1);
                    kit.Quad(material, new Vector3(xa, y, za), new Vector3(xb, y, za), new Vector3(xb, y, zb), new Vector3(xa, y, zb), Vector3.up, kit.Vary(((int)(x / 2f) + (int)(z / 2f)) % 2 == 0 ? a : b, 0.03f));
                }
        Solid(new Vector3((x0 + x1) / 2f, y - thick / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0 + over * 2f, thick, z1 - z0 + over * 2f), sound);
    }

    static void Roof_(string material, float x0, float x1, float z0, float z1, float y, Color c, float thick = 0.5f)
    {
        kit.Quad(material, new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x0, y, z1), Vector3.down, c);
        Solid(new Vector3((x0 + x1) / 2f, y + thick / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0 + 1f, thick, z1 - z0 + 1f));
    }

    /// <summary>A room seen from inside: floor, ceiling, and four walls half a metre thick with openings in them.</summary>
    static void Shell(float x0, float x1, float z0, float z1, float y0, float y1, Skin s, params Door[] doors)
    {
        var box = new Bounds();
        box.SetMinMax(new Vector3(x0 - 0.5f, y0 - 0.5f, z0 - 0.5f), new Vector3(x1 + 0.5f, y1 + 0.5f, z1 + 0.5f));
        zone.boxes.Add(box);
        if (s.hasFloor) Floor(s.floor, x0, x1, z0, z1, y0, s.ground, s.ground2, s.step);
        if (s.hasRoof) Roof_(s.ceiling, x0, x1, z0, z1, y1, s.roof);
        for (int side = 0; side < 4; side++)
        {
            bool alongX = side % 2 == 0;
            float from = alongX ? x0 : z0, to = alongX ? x1 : z1, plane = side == 0 ? z1 : side == 1 ? x1 : side == 2 ? z0 : x0, outward = side < 2 ? 1f : -1f;
            Vector3 P(float a, float y, float deep) => alongX ? new Vector3(a, y, plane + outward * deep) : new Vector3(plane + outward * deep, y, a);
            Vector3 inward = alongX ? new Vector3(0, 0, -outward) : new Vector3(-outward, 0, 0), along = alongX ? Vector3.right : Vector3.forward;
            Door[] mine = doors.Where(d => d.side == side).ToArray();
            var cuts = new SortedSet<float> { from, to };
            foreach (Door d in mine) { cuts.Add(d.at - d.wide / 2f); cuts.Add(d.at + d.wide / 2f); }
            float[] edge = cuts.ToArray();
            for (int i = 0; i + 1 < edge.Length; i++)
            {
                float a = edge[i], b = edge[i + 1], mid = (a + b) / 2f, y = y0;
                if (b - a < 0.01f) continue;
                foreach (Door d in mine.Where(d => Mathf.Abs(mid - d.at) < d.wide / 2f).OrderBy(d => d.low))
                {
                    Piece(a, b, y, d.low);
                    y = d.high;
                }
                Piece(a, b, y, y1);
            }
            void Piece(float a, float b, float low, float high)
            {
                if (high - low < 0.01f) return;
                // Walls run on past the corners, so there is no gap where two tunnels meet
                float a2 = a == from ? a - 0.5f : a, b2 = b == to ? b + 0.5f : b;
                Solid(P((a2 + b2) / 2f, (low + high) / 2f, 0.25f), alongX ? new Vector3(b2 - a2, high - low, 0.5f) : new Vector3(0.5f, high - low, b2 - a2));
                void Band(float ya, float yb, Color c)
                {
                    ya = Mathf.Max(ya, low); yb = Mathf.Min(yb, high);
                    if (yb - ya > 0.005f) kit.Quad(s.wall, P(a, ya, 0), P(b, ya, 0), P(b, yb, 0), P(a, yb, 0), inward, c);
                }
                Band(y0, y0 + s.lowTop, s.low);
                Band(y0 + s.lowTop, y1, s.high);
                if (low > y0 + 0.01f) return;
                Vector3 foot = P((a + b) / 2f, y0 + 0.09f, -0.02f);
                Bar("wood", foot, Quaternion.identity, alongX ? new Vector3(b - a, 0.18f, 0.05f) : new Vector3(0.05f, 0.18f, b - a), s.skirt);
            }
            foreach (Door d in mine.Where(d => !d.open))
            {
                float a = d.at - d.wide / 2f, b = d.at + d.wide / 2f;
                kit.Quad(s.wall, P(a, d.low, 0), P(a, d.low, 0.5f), P(a, d.high, 0.5f), P(a, d.high, 0), along, s.frame);
                kit.Quad(s.wall, P(b, d.low, 0), P(b, d.low, 0.5f), P(b, d.high, 0.5f), P(b, d.high, 0), -along, s.frame);
                kit.Quad(s.wall, P(a, d.high, 0), P(b, d.high, 0), P(b, d.high, 0.5f), P(a, d.high, 0.5f), Vector3.down, s.frame);
                kit.Quad(d.low < y0 + 0.01f ? s.floor : s.wall, P(a, d.low, 0), P(b, d.low, 0), P(b, d.low, 0.5f), P(a, d.low, 0.5f), Vector3.up, d.low < y0 + 0.01f ? s.ground : s.frame);
            }
        }
    }

    // ---- Light ----

    static void Halo(Vector3 at, Vector3 u, Vector3 v, Color c) => zone.halos.Add((at, u, v, c));

    static void Halos(Zone z)
    {
        if (z.halos.Count == 0) return;
        var at = new List<Vector3>(); var normal = new List<Vector3>(); var uv = new List<Vector2>(); var colour = new List<Color>(); var triangles = new List<int>();
        foreach (var (p, u, v, c) in z.halos)
        {
            int i = at.Count;
            at.AddRange(new[] { p - u - v, p + u - v, p + u + v, p - u + v });
            uv.AddRange(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
            for (int k = 0; k < 4; k++) { normal.Add(Vector3.Cross(u, v).normalized); colour.Add(c); }
            triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }
        var mesh = new Mesh { name = "Halos" };
        mesh.SetVertices(at); mesh.SetNormals(normal); mesh.SetUVs(0, uv); mesh.SetColors(colour); mesh.SetTriangles(triangles, 0);
        AssetDatabase.AddObjectToAsset(mesh, BigLevel + z.name + ".asset");
        var shown = new GameObject("Halos", typeof(MeshFilter), typeof(MeshRenderer));
        shown.transform.SetParent(GameObject.Find("Room").transform.Find(z.name), false);
        shown.GetComponent<MeshFilter>().sharedMesh = mesh;
        var look = shown.GetComponent<MeshRenderer>();
        look.sharedMaterial = GlowMaterial("Air", 0f);
        look.shadowCastingMode = ShadowCastingMode.Off;
    }

    static Color Bright(Color c, float by) => new Color(c.r * by, c.g * by, c.b * by, 1f);

    /// <summary>A light panel in a ceiling. "power" 0 is a dead one.</summary>
    static void Panel(float x, float y, float z, float wide, float deep, Color c, float power, float reach, bool halo = true)
    {
        var at = new Vector3(x, y, z);
        Bar("metal", at - Vector3.up * 0.02f, Quaternion.identity, new Vector3(wide + 0.14f, 0.06f, deep + 0.14f), darkWall);
        Vector3 a = at + new Vector3(-wide / 2, -0.055f, -deep / 2), b = at + new Vector3(wide / 2, -0.055f, -deep / 2);
        kit.Quad("glow", a, b, b + Vector3.forward * deep, a + Vector3.forward * deep, Vector3.down, power > 0f ? ShapeKit.Glow(c) : darkWall * 0.8f);
        if (power <= 0f) return;
        kit.lamps.Add(new ShapeKit.Lamp { at = at - Vector3.up * 0.3f, colour = Bright(c, power * Dim), reach = reach });
        if (halo) Halo(at - Vector3.up * 0.1f, Vector3.right * (wide * 0.5f + 0.55f), Vector3.forward * (deep * 0.5f + 0.55f), new Color(c.r, c.g, c.b, 0.4f));
    }

    /// <summary>Two tubes side by side behind bars, as in the tunnels.</summary>
    static void Twin(float x, float y, float z, bool alongX, float power, float reach)
    {
        Vector3 across = alongX ? Vector3.forward : Vector3.right;
        Bar("metal", new Vector3(x, y - 0.04f, z), Quaternion.identity, alongX ? new Vector3(1.2f, 0.1f, 1.5f) : new Vector3(1.5f, 0.1f, 1.2f), galv * 0.6f);
        foreach (float s in new[] { -0.36f, 0.36f })
        {
            Vector3 at = new Vector3(x, y - 0.1f, z) + across * s;
            Bar("glow", at, Quaternion.identity, new Vector3(0.52f, 0.05f, 0.52f), power > 0 ? ShapeKit.Glow(cool) : darkWall);
        }
        if (power <= 0f) return;
        kit.lamps.Add(new ShapeKit.Lamp { at = new Vector3(x, y - 0.4f, z), colour = new Color(0.86f, 0.93f, 0.97f) * (power * Dim), reach = reach });
        Halo(new Vector3(x, y - 0.15f, z), Vector3.right * 1.35f, Vector3.forward * 1.35f, new Color(0.7f, 0.95f, 1f, 0.45f));
    }

    static void RedLamp(Vector3 at, float power = 2.2f, float reach = 4f)
    {
        kit.Box("glow", at, Quaternion.identity, new Vector3(0.34f, 0.2f, 0.34f), ShapeKit.Glow(party[0]), false, 0.05f);
        Bar("metal", at + Vector3.up * 0.13f, Quaternion.identity, new Vector3(0.42f, 0.06f, 0.42f), tar);
        kit.lamps.Add(new ShapeKit.Lamp { at = at - Vector3.up * 0.2f, colour = new Color(1f, 0.07f, 0.05f) * power, reach = reach });
        Halo(at, new Vector3(0.6f, 0, 0.6f), Vector3.up * 0.75f, new Color(1f, 0.1f, 0.05f, 0.35f));
        Halo(at, new Vector3(0.6f, 0, -0.6f), Vector3.up * 0.75f, new Color(1f, 0.1f, 0.05f, 0.35f));
    }

    /// <summary>A string of coloured bulbs that hangs between points.</summary>
    static void Fairy(float sag, params Vector3[] hooks)
    {
        int bulb = kit.lamps.Count;
        for (int h = 0; h + 1 < hooks.Length; h++)
        {
            Vector3 a = hooks[h], b = hooks[h + 1];
            const int cuts = 8;
            Vector3 At(float t) => Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4f * t * (1f - t));
            for (int i = 0; i < cuts; i++)
            {
                Vector3 p = At(i / (float)cuts), q = At((i + 1f) / cuts), m = At((i + 0.5f) / cuts);
                Bar("metal", (p + q) / 2f, Quaternion.LookRotation(q - p), new Vector3(0.022f, 0.022f, (q - p).magnitude + 0.01f), tar * 0.6f);
                Color c = party[bulb++ % party.Length];
                Bar("metal", m - Vector3.up * 0.045f, Quaternion.identity, new Vector3(0.05f, 0.07f, 0.05f), tar);
                kit.Spin("glow", m - Vector3.up * 0.08f, Quaternion.identity, new[] { new Vector2(0.03f, 0f), new Vector2(0.062f, -0.06f), new Vector2(0.056f, -0.13f), new Vector2(0.004f, -0.2f) }, 5, k => ShapeKit.Glow(k == 0 ? c * 0.7f : c), 0f, false);
                if (i % 3 != 1) continue;
                kit.lamps.Add(new ShapeKit.Lamp { at = m - Vector3.up * 0.3f, colour = Bright(c, 0.9f), reach = 1.5f });
                Halo(m - Vector3.up * 0.17f, new Vector3(0.22f, 0, 0), Vector3.up * 0.26f, new Color(c.r, c.g, c.b, 0.5f));
                Halo(m - Vector3.up * 0.17f, new Vector3(0, 0, 0.22f), Vector3.up * 0.26f, new Color(c.r, c.g, c.b, 0.5f));
            }
        }
    }

    // ---- Things ----

    /// <summary>The name of the game, in blood, above the hanging sign: the first thing you see when you start.</summary>
    static void NameBoard()
    {
        const float middle = 7.7f, size = 0.14f;
        var blood = new Color(0.78f, 0.05f, 0.04f);
        kit.Box("metal", new Vector3(0, 7.76f, 12.2f), Quaternion.identity, new Vector3(8.4f, 1.5f, 0.2f), tar * 2f, true, 0.06f);
        Words("LIMBLESS", new Vector3(0, middle, 12.07f), 0, size, new Color(0.6f, 0.02f, 0.015f));
        // Drips run down from the feet of the letters. A dot of a letter is "dot" wide, and a letter with its gap is six dots
        const float dot = size * PixelLetters.Scale * 0.1f, left = -23.5f * dot;
        foreach (var (letter, column, dots) in new[] { (0, 1, 1.6f), (0, 4, 0.7f), (1, 2, 2.4f), (2, 0, 1.1f), (3, 3, 2.0f), (4, 1, 0.8f), (4, 3, 2.6f), (5, 2, 1.3f), (6, 1, 2.3f), (7, 3, 1.5f) })
            kit.Box("metal", new Vector3(left + (letter * 6 + column + 0.5f) * dot, middle - (3.4f + dots * 0.5f) * dot, 12.075f), Quaternion.identity, new Vector3(dot * 0.55f, dots * dot, 0.02f), blood.linear, false);
    }

    static void Words(string text, Vector3 at, float facing, float size, Color c)
    {
        TextMesh label = GymBuilder.Label(GameObject.Find("Room").transform, text, at, size);
        label.transform.rotation = Quaternion.Euler(0, facing, 0);
        label.color = c;
    }

    static void Chair(Vector3 at, Quaternion turn, float size = 1.3f)
    {
        void B(float x, float y, float z, float w, float h, float d, Color c, float lean = 0f) => Bar("wood", at + turn * (new Vector3(x, y, z) * size), turn * Quaternion.Euler(lean, 0, 0), new Vector3(w, h, d) * size, c);
        Color wood = kit.Vary(mahogany, 0.12f);
        kit.Box("wood", at + turn * (new Vector3(0, 0.46f, 0) * size), turn, new Vector3(0.44f, 0.07f, 0.42f) * size, slate, false, 0.02f);
        B(0, 0.41f, 0, 0.42f, 0.05f, 0.4f, wood);
        foreach (float x in new[] { -0.19f, 0.19f })
        {
            B(x, 0.2f, 0.18f, 0.045f, 0.42f, 0.045f, wood);
            B(x, 0.2f, -0.19f, 0.045f, 0.42f, 0.045f, wood);
            B(x, 0.74f, -0.225f, 0.045f, 0.66f, 0.04f, wood, 6f);
            B(x, 0.14f, 0f, 0.025f, 0.03f, 0.36f, wood);
        }
        for (int i = 0; i < 4; i++) B(0, 0.6f + i * 0.13f, -0.21f - i * 0.013f, 0.36f, i == 3 ? 0.09f : 0.045f, 0.025f, wood, 6f);
        Solid(at + turn * (new Vector3(0, 0.44f, 0) * size), new Vector3(0.46f, 0.12f, 0.44f) * size, MoveSurface.Sound.Wood, turn, true);
        Solid(at + turn * (new Vector3(0, 0.78f, -0.225f) * size), new Vector3(0.44f, 0.62f, 0.08f) * size, MoveSurface.Sound.Wood, turn, true);
    }

    static void Sofa(Vector3 at, float yaw, Color c)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        void B(float x, float y, float z, float w, float h, float d, float v = 0.05f) => ShapeKit.Feel(kit.Box("fabric", at + q * new Vector3(x, y, z), q, new Vector3(w, h, d), kit.Vary(c, v), true, 0.09f), MoveSurface.Sound.Soft, false, 1.15f);
        B(0, 0.24f, 0, 2.3f, 0.32f, 1f);
        B(0, 0.66f, -0.4f, 2.3f, 0.7f, 0.28f);
        B(-1.18f, 0.42f, 0, 0.26f, 0.68f, 1f); B(1.18f, 0.42f, 0, 0.26f, 0.68f, 1f);
        B(-0.53f, 0.47f, 0.08f, 1.02f, 0.2f, 0.78f, 0.1f); B(0.53f, 0.47f, 0.08f, 1.02f, 0.2f, 0.78f, 0.1f);
    }

    static void Dresser(Vector3 at, float yaw, bool lampOn)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        ShapeKit.Feel(kit.Box("wood", at + q * new Vector3(0, 0.5f, 0), q, new Vector3(1.5f, 0.92f, 0.62f), mahogany, true, 0.03f), MoveSurface.Sound.Wood);
        kit.Box("wood", at + q * new Vector3(0, 0.98f, 0), q, new Vector3(1.6f, 0.07f, 0.7f), mahogany * 1.3f, false, 0.02f);
        for (int x = -1; x <= 1; x += 2)
            for (int y = 0; y < 3; y++)
            {
                kit.Box("wood", at + q * new Vector3(x * 0.36f, 0.24f + y * 0.27f, 0.32f), q, new Vector3(0.66f, 0.23f, 0.03f), mahogany * 1.25f, false, 0.012f);
                Bar("metal", at + q * new Vector3(x * 0.36f, 0.24f + y * 0.27f, 0.35f), q, new Vector3(0.12f, 0.025f, 0.03f), hazard * 0.7f);
            }
        if (!lampOn) return;
        Vector3 l = at + Vector3.up * 1.02f;
        kit.Spin("metal", l, Quaternion.identity, new[] { new Vector2(0.12f, 0), new Vector2(0.03f, 0.05f), new Vector2(0.05f, 0.18f), new Vector2(0.02f, 0.3f) }, 8, k => tar * 2f, 0f, false);
        kit.Spin("glow", l, Quaternion.identity, new[] { new Vector2(0.2f, 0.24f), new Vector2(0.12f, 0.46f), new Vector2(0.01f, 0.46f) }, 10, k => ShapeKit.Glow(warm), 0f, false);
        kit.lamps.Add(new ShapeKit.Lamp { at = l + Vector3.up * 0.55f, colour = new Color(2.6f, 2f, 1.1f), reach = 2.2f });
        Halo(l + Vector3.up * 0.35f, new Vector3(0.6f, 0, 0), Vector3.up * 0.6f, new Color(1f, 0.85f, 0.5f, 0.3f));
        Halo(l + Vector3.up * 0.35f, new Vector3(0, 0, 0.6f), Vector3.up * 0.6f, new Color(1f, 0.85f, 0.5f, 0.3f));
    }

    static void PicnicTable(Vector3 at, float yaw)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        void B(float x, float y, float z, float w, float h, float d) => ShapeKit.Feel(kit.Box("metal", at + q * new Vector3(x, y, z), q, new Vector3(w, h, d), tableBlue, true, 0.03f), MoveSurface.Sound.Metal);
        B(0, 0.78f, 0, 2.4f, 0.09f, 0.85f);
        B(0, 0.45f, 0.82f, 2.4f, 0.08f, 0.32f); B(0, 0.45f, -0.82f, 2.4f, 0.08f, 0.32f);
        foreach (float x in new[] { -0.85f, 0.85f })
        {
            Bar("metal", at + q * new Vector3(x, 0.38f, 0), q, new Vector3(0.1f, 0.76f, 0.1f), steel * 0.6f);
            Bar("metal", at + q * new Vector3(x, 0.38f, 0), q, new Vector3(0.08f, 0.08f, 1.7f), steel * 0.6f);
            Bar("metal", at + q * new Vector3(x, 0.04f, 0), q, new Vector3(0.1f, 0.08f, 1.5f), steel * 0.6f);
        }
    }

    static void Vending(Vector3 at, float yaw, Color shell, Color light)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        Vector3 P(float x, float y, float z) => at + q * new Vector3(x, y, z);
        ShapeKit.Feel(kit.Box("metal", P(0, 1.15f, 0), q, new Vector3(1.25f, 2.3f, 0.95f), shell, true, 0.05f), MoveSurface.Sound.Metal);
        void Lit(float x, float y, float w, float h, Color c)
        {
            Vector3 a = P(x - w / 2, y - h / 2, 0.485f), b = P(x + w / 2, y - h / 2, 0.485f);
            kit.Quad("glow", a, b, b + Vector3.up * h, a + Vector3.up * h, q * Vector3.forward, ShapeKit.Glow(c));
        }
        Lit(-0.14f, 1.32f, 0.82f, 1.5f, light);
        for (int r = 0; r < 4; r++)
            for (int k = 0; k < 4; k++)
                kit.Spin("glow", P(-0.44f + k * 0.2f, 0.72f + r * 0.36f, 0.5f), q, new[] { new Vector2(0.06f, 0f), new Vector2(0.06f, 0.2f), new Vector2(0.01f, 0.22f) }, 6, c => ShapeKit.Glow(party[(r * 3 + k) % 5] * 0.6f), 0f, false);
        for (int i = 0; i < 4; i++) Lit(0.45f, 1.75f - i * 0.17f, 0.16f, 0.1f, party[i] * 0.8f);
        kit.Box("metal", P(-0.14f, 0.32f, 0.48f), q, new Vector3(0.7f, 0.24f, 0.04f), tar, false, 0.02f);
        kit.lamps.Add(new ShapeKit.Lamp { at = P(-0.1f, 1.3f, 0.9f), colour = Bright(light, 1.7f), reach = 1.9f });
        Halo(P(-0.14f, 1.32f, 0.55f), q * Vector3.right * 1f, Vector3.up * 1.3f, new Color(light.r, light.g, light.b, 0.22f));
    }

    static void Pallets(Vector3 at, float yaw, int layers)
    {
        for (int l = 0; l < layers; l++)
        {
            Quaternion q = Quaternion.Euler(0, yaw + kit.Rand(-5f, 5f), 0);
            Vector3 b = at + Vector3.up * (l * 0.2f);
            Color c = kit.Vary(pine, 0.15f);
            for (int i = 0; i < 5; i++) Bar("wood", b + q * new Vector3(-0.56f + i * 0.28f, 0.17f, 0), q, new Vector3(0.2f, 0.035f, 1.3f), kit.Vary(c, 0.12f));
            for (int i = -1; i <= 1; i++) Bar("wood", b + q * new Vector3(0, 0.08f, i * 0.55f), q, new Vector3(1.3f, 0.13f, 0.12f), c * 0.7f);
        }
        Solid(at + Vector3.up * (layers * 0.1f), new Vector3(1.35f, layers * 0.2f, 1.35f), MoveSurface.Sound.Wood, Quaternion.Euler(0, yaw, 0));
    }

    static void Crate(Vector3 foot, float yaw, float size)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        Vector3 at = foot + Vector3.up * size * 0.5f;
        Color c = kit.Vary(pine, 0.1f);
        ShapeKit.Feel(kit.Box("wood", at, q, Vector3.one * size, c, true, 0.02f), MoveSurface.Sound.Wood);
        for (int s = -1; s <= 1; s += 2)
        {
            Bar("wood", at + q * new Vector3(0, s * size * 0.43f, 0), q, new Vector3(size * 1.03f, size * 0.12f, size * 1.03f), c * 0.75f);
            foreach (float x in new[] { -0.46f, 0.46f }) Bar("wood", at + q * new Vector3(x * size, 0, s * size * 0.46f), q, new Vector3(size * 0.12f, size * 0.75f, size * 0.12f), c * 0.75f);
        }
    }

    /// <summary>Steel shelves full of crates, three high. Along the x direction.</summary>
    static void Rack(Vector3 foot, float length, int shelves = 3, float empty = 0.12f)
    {
        const float deep = 1.9f, tall = 1.75f;
        float high = shelves * tall - 0.35f;
        Color metal = kit.Vary(galv, 0.06f);
        void Post(float x, float z)
        {
            Vector3 at = foot + new Vector3(x, high / 2f, z);
            ShapeKit.Feel(kit.Box("metal", at, Quaternion.identity, new Vector3(0.2f, high, 0.2f), metal, true, 0.02f), MoveSurface.Sound.Metal, true);
        }
        foreach (float x in new[] { -length / 2f, length / 2f })
        {
            Post(x, -deep / 2f); Post(x, deep / 2f);
            // the big X at each end
            for (int l = 0; l < shelves; l++)
                foreach (float s in new[] { -1f, 1f })
                {
                    float h = Mathf.Min(tall, high - l * tall);
                    float angle = Mathf.Atan2(h, deep) * Mathf.Rad2Deg * s;
                    Bar("metal", foot + new Vector3(x, l * tall + h / 2f, 0), Quaternion.Euler(angle, 0, 0), new Vector3(0.07f, 0.13f, Mathf.Sqrt(deep * deep + h * h)), metal * 0.9f);
                }
        }
        for (int l = 0; l < shelves; l++)
        {
            float y = l * tall + 0.25f;
            ShapeKit.Feel(kit.Box("metal", foot + new Vector3(0, y, 0), Quaternion.identity, new Vector3(length + 0.2f, 0.12f, deep + 0.1f), metal, true, 0.02f), MoveSurface.Sound.Metal, true);
            if (l == shelves - 1) break; // the top is a path
            int n = Mathf.FloorToInt(length / 1.35f);
            for (int i = 0; i < n; i++)
                if (kit.Rand(0f, 1f) > empty) Crate(foot + new Vector3((i - (n - 1) / 2f) * length / n, y + 0.06f, kit.Rand(-0.12f, 0.12f)), kit.Rand(-4f, 4f), 1.2f);
        }
    }

    static void Pillar(float x, float z, float y0, float y1, float wide, string material, Color c, Color foot)
    {
        Vector3 at = new Vector3(x, (y0 + y1) / 2f, z);
        ShapeKit.Feel(kit.Box(material, at, Quaternion.identity, new Vector3(wide, y1 - y0, wide), c, true, 0.03f), MoveSurface.Sound.Stone);
        Bar(material, new Vector3(x, y0 + 0.1f, z), Quaternion.identity, new Vector3(wide + 0.08f, 0.2f, wide + 0.08f), foot);
    }

    /// <summary>A slope between two points on its middle line.</summary>
    static void Ramp(string material, Vector3 low, Vector3 high, float wide, Color c, MoveSurface.Sound sound, float slip = 0f, bool cleats = true)
    {
        Vector3 along = high - low;
        Quaternion q = Quaternion.LookRotation(along);
        ShapeKit.Feel(kit.Box(material, (low + high) / 2f - q * Vector3.up * 0.12f, q, new Vector3(wide, 0.24f, along.magnitude + 0.12f), c, true, 0.03f), sound, false, 1f, slip);
        if (!cleats) return;
        int n = Mathf.RoundToInt(along.magnitude / 0.7f);
        for (int i = 1; i < n; i++) Bar("metal", Vector3.Lerp(low, high, i / (float)n) + q * Vector3.up * 0.012f, q, new Vector3(wide * 0.94f, 0.035f, 0.08f), hazard * 0.8f);
        foreach (float s in new[] { -1f, 1f }) Bar("metal", (low + high) / 2f + q * new Vector3(s * (wide / 2f), 0f, 0), q, new Vector3(0.08f, 0.12f, along.magnitude + 0.1f), hazard);
    }

    /// <summary>Yellow and black stripes along an edge, from a to b, facing "out".</summary>
    static void Stripes(Vector3 a, Vector3 b, float tall, Vector3 out_)
    {
        Vector3 along = (b - a).normalized, down = Vector3.down * tall;
        float length = (b - a).magnitude;
        const float step = 0.45f;
        int n = Mathf.RoundToInt(length / step);
        float w = length / n, lean = tall * 0.8f;
        float C(float v) => Mathf.Clamp(v, 0f, length);
        for (int i = -1; i <= n; i++)
        {
            float s = i * w;
            kit.Quad("metal", a + along * C(s + lean) + out_ * 0.01f, a + along * C(s + w + lean) + out_ * 0.01f, a + along * C(s + w) + down + out_ * 0.01f, a + along * C(s) + down + out_ * 0.01f, out_, (i & 1) == 0 ? hazard : tar);
        }
        // the top edge, flat
        Vector3 back = -out_ * 0.4f, lift_ = Vector3.up * 0.006f;
        for (int i = -1; i <= n; i++)
        {
            float s = i * w;
            kit.Quad("metal", a + along * C(s + lean) + lift_, a + along * C(s + w + lean) + lift_, a + along * C(s + w + lean * 1.8f) + back + lift_, a + along * C(s + lean * 1.8f) + back + lift_, Vector3.up, (i & 1) == 0 ? hazard : tar);
        }
    }

    /// <summary>A flat patch with a wobbly edge: frost, snow, a damp stain.</summary>
    static void Patch(string material, Vector3 at, float size, Color c, float hump = 0f, float stretch = 1f)
    {
        const int n = 22;
        float seed = kit.Rand(0f, 100f), yaw = kit.Rand(0f, 360f);
        Vector3 P(int i, float k)
        {
            float a = i % n * Mathf.PI * 2f / n, r = size * k * (0.55f + 0.75f * Mathf.PerlinNoise(seed + Mathf.Cos(a) * 1.9f + 3f, Mathf.Sin(a) * 1.9f + 3f));
            return at + Quaternion.Euler(0, yaw, 0) * new Vector3(Mathf.Cos(a) * r * stretch, k < 0.9f ? hump : 0f, Mathf.Sin(a) * r);
        }
        for (int i = 0; i < n; i++)
        {
            kit.Triangle(material, at + Vector3.up * hump, P(i, 0.6f), P(i + 1, 0.6f), Vector3.up, c);
            kit.Quad(material, P(i, 0.6f), P(i + 1, 0.6f), P(i + 1, 1f), P(i, 1f), Vector3.up, c);
        }
    }

    static void SnowHeap(Vector3 at, float wide, float tall)
    {
        GameObject body = kit.Spin("snow", at, Quaternion.Euler(0, kit.Rand(0, 360), 0), new[] { new Vector2(wide, -0.05f), new Vector2(wide * 0.86f, tall * 0.35f), new Vector2(wide * 0.6f, tall * 0.75f), new Vector2(wide * 0.3f, tall * 0.96f), new Vector2(0.02f, tall) }, 14, k => snowWhite, 0.06f);
        ShapeKit.Feel(body, MoveSurface.Sound.Soft, false, 1f, 0.25f);
    }

    static void Duct(string material, Color c, float radius, params Vector3[] path)
    {
        kit.Tube(material, path, path.Select(p => radius).ToArray(), 8, c, 0f, MoveSurface.Sound.Metal, true, 1);
    }

    // ---- The Pit: the middle of everything ----

    static readonly Skin pitSkin = new Skin { high = coldWall, low = coldWall, ground = paleTile, ground2 = bluegrey * 0.92f, skirt = darkWall };

    static void Pit(out ShapeKit deck)
    {
        Begin("Pit", new Color(0.13f, 0.15f, 0.19f), new Color(0.10f, 0.10f, 0.12f), 0.6f, 4.2f);
        // Lower level
        Shell(-12, 12, -12, 12, 0, 3.5f, new Skin { high = coldWall, ground = paleTile, ground2 = bluegrey * 0.92f, hasRoof = false },
            new Door(0, 0, 3, 0, 3), new Door(0, -5, 3.2f, 0.9f, 2.7f), new Door(0, 5, 3.2f, 0.9f, 2.7f), new Door(0, -9.4f, 2.6f, 0.9f, 2.7f), new Door(0, 9.4f, 2.6f, 0.9f, 2.7f),
            new Door(1, 0, 3.4f, 0, 3), new Door(3, 0, 3.4f, 0, 3), new Door(2, 0, 3.4f, 0, 3), new Door(2, 7, 4, 0, 3));
        // The mirror window, and the small room behind it
        Solid(new Vector3(7, 1.5f, -12.25f), new Vector3(4, 3, 0.5f));
        Shell(3.2f, 11, -20, -12.5f, 0, 3.5f, new Skin { high = tableBlue * 0.6f, ground = darkWall, ground2 = darkWall, roof = tar }, new Door(0, 7, 4, 0, 3, true));
        kit.lamps.Add(new ShapeKit.Lamp { at = new Vector3(7, 3f, -15), colour = new Color(1.4f, 1.5f, 1.6f), reach = 3f });
        foreach (float s in new[] { -1f, 1f }) kit.Box("metal", new Vector3(7 + s * 2.05f, 1.5f, -11.97f), Quaternion.identity, new Vector3(0.16f, 3.1f, 0.16f), hazard, false);
        kit.Box("metal", new Vector3(7, 3.05f, -11.97f), Quaternion.identity, new Vector3(4.3f, 0.16f, 0.16f), hazard, false);

        // Upper level: a ring you can fall off
        foreach (var (x0, x1, z0, z1) in new[] { (-20f, 20f, 12f, 20f), (-20f, 20f, -20f, -12f), (-20f, -12f, -12f, 12f), (12f, 20f, -12f, 12f) })
            Floor("floortile", x0, x1, z0, z1, Up, paleTile, bluegrey * 0.92f, MoveSurface.Sound.Stone, 0.5f, 0f);
        Stripes(new Vector3(-12, Up, 12), new Vector3(12, Up, 12), 0.5f, Vector3.back);
        Stripes(new Vector3(-12, Up, -12), new Vector3(12, Up, -12), 0.5f, Vector3.forward);
        Stripes(new Vector3(-12, Up, -12), new Vector3(-12, Up, 12), 0.5f, Vector3.right);
        Stripes(new Vector3(12, Up, -12), new Vector3(12, Up, 12), 0.5f, Vector3.left);
        Shell(-20, 20, -20, 20, Up, HubRoof, new Skin { high = coldWall * 0.95f, hasFloor = false, hasRoof = false },
            new Door(0, 0, 3.4f, Up, 7), new Door(1, 0, 3.4f, Up, 7), new Door(3, 0, 3.4f, Up, 7));
        const float h = 4.6f;
        foreach (var (x0, x1, z0, z1) in new[] { (-20f, 20f, h, 20f), (-20f, 20f, -20f, -h), (-20f, -h, -h, h), (h, 20f, -h, h) })
        {
            kit.Quad("plaster", new Vector3(x0, HubRoof, z0), new Vector3(x1, HubRoof, z0), new Vector3(x1, HubRoof, z1), new Vector3(x0, HubRoof, z1), Vector3.down, darkWall);
            Solid(new Vector3((x0 + x1) / 2f, HubRoof + 0.4f, (z0 + z1) / 2f), new Vector3(x1 - x0, 0.8f, z1 - z0));
        }
        foreach (float s in new[] { -1f, 1f })
        {
            foreach (float t in new[] { -1f, 1f }) Pillar(s * 12.4f, t * 12.4f, 0, HubRoof, 0.9f, "plaster", coldWall, darkWall);
            Pillar(s * 12.4f, 4.6f * s, Up, HubRoof, 0.7f, "plaster", coldWall, darkWall);
            // beams
            ShapeKit.Feel(kit.Box("plaster", new Vector3(0, HubRoof - 0.3f, s * 12.4f), Quaternion.identity, new Vector3(40, 0.6f, 0.7f), darkWall * 1.1f), MoveSurface.Sound.Stone);
            ShapeKit.Feel(kit.Box("plaster", new Vector3(s * 12.4f, HubRoof - 0.3f, 0), Quaternion.identity, new Vector3(0.7f, 0.6f, 40), darkWall * 1.1f), MoveSurface.Sound.Stone);
        }

        // The lift, its shaft, and roots that found their way down
        shaftFrom = HubRoof;
        Shaft();
        foreach (float s in new[] { -1f, 1f }) // the corners between the round shaft and the square hole
            foreach (float t in new[] { -1f, 1f })
                kit.Triangle("plaster", new Vector3(s * h, HubRoof + 0.02f, t * h), new Vector3(s * h, HubRoof + 0.02f, t * 1.6f), new Vector3(s * 1.6f, HubRoof + 0.02f, t * h), Vector3.down, tar);
        foreach (float turn in new[] { 45f, 135f, 225f, 315f }) Solid(Quaternion.Euler(0, turn, 0) * new Vector3(0, HubRoof + 0.45f, 5.75f), new Vector3(4.4f, 0.8f, 2f), MoveSurface.Sound.Stone, Quaternion.Euler(0, turn, 0));
        for (int s = 0; s < Sides * 2; s++)
        {
            float a = s * 0.5f - 0.25f, b = a + 0.5f;
            kit.Quad("metal", Out(a, 4.1f, 0.012f), Out(b, 4.1f, 0.012f), Out(b, 4.7f, 0.012f), Out(a, 4.7f, 0.012f), Vector3.up, s % 2 == 0 ? hazard : tar);
            kit.Quad("metal", Out(a, Deck2, 0.012f), Out(b, Deck2, 0.012f), Out(b, 4.1f, 0.012f), Out(a, 4.1f, 0.012f), Vector3.up, kit.Vary(steel, 0.08f));
            kit.Triangle("metal", new Vector3(0, 0.012f, 0), Out(a, Deck2, 0.012f), Out(b, Deck2, 0.012f), Vector3.up, tar);
        }
        ShapeKit main = kit;
        deck = LiftDeck();
        kit = main;
        LiftSockets();
        WaitingRoom();
        Vector3[] R_(float turn, params Vector3[] p) => p.Select(v => Quaternion.Euler(0, turn, 0) * v).ToArray();
        foreach (var (turn, thick) in new[] { (28f, 0.42f), (152f, 0.36f), (263f, 0.4f) })
            kit.Tube("bark", R_(turn, new Vector3(0, 27.5f, 3.9f), new Vector3(0.8f, 20f, 3.7f), new Vector3(-0.4f, 13f, 3.8f), new Vector3(0, 9.3f, 3.8f), new Vector3(0.2f, 7.9f, 5.6f), new Vector3(0.8f, 8.3f, 9f), new Vector3(1.2f, 7.6f, 12.4f), new Vector3(1.4f, 5.6f, 14.6f), new Vector3(1.8f, 3.6f, 15.4f)),
                new[] { thick, thick, thick, thick, thick * 0.9f, thick * 0.8f, thick * 0.7f, thick * 0.6f, thick * 0.4f }, 8, root, 0.14f, MoveSurface.Sound.Wood, true, 4);

        // Ways up
        Ramp("metal", new Vector3(10.7f, 0, -11.9f), new Vector3(10.7f, Up, -4f), 2.3f, steel, MoveSurface.Sound.Metal);
        Ramp("metal", new Vector3(-10.7f, 0, 11.9f), new Vector3(-10.7f, Up, 4f), 2.3f, steel, MoveSurface.Sound.Metal);
        foreach (float s in new[] { -1f, 1f })
        {
            ShapeKit.Feel(kit.Box("metal", new Vector3(s * 10.75f, Up - 0.12f, -s * 3f), Quaternion.identity, new Vector3(2.5f, 0.24f, 2.1f), steel), MoveSurface.Sound.Metal);
            foreach (float z in new[] { -2.1f, -3.9f }) Bar("metal", new Vector3(s * 9.7f, Up / 2f, s * z), Quaternion.identity, new Vector3(0.14f, Up, 0.14f), steel * 0.7f);
        }
        Rack(new Vector3(-8.2f, 0, -10.6f), 5.2f, 2);
        Rack(new Vector3(8.4f, 0, 10.4f), 4f, 2);
        Crate(new Vector3(-4.6f, 0, -10.8f), 12, 1.2f); Crate(new Vector3(-4.5f, 1.2f, -10.8f), -8, 0.9f);

        // Upstairs furniture
        Vending(new Vector3(-6f, Up, 19.4f), 180, redBox, party[0]); Vending(new Vector3(-4.5f, Up, 19.4f), 180, tableBlue * 0.5f, ShapeKit.Hex("#5AB8FF"));
        Vending(new Vector3(19.4f, Up, 9f), -90, tableBlue * 0.5f, ShapeKit.Hex("#5AB8FF"));
        PicnicTable(new Vector3(-16.4f, Up, 15.5f), 20); PicnicTable(new Vector3(-10.5f, Up, 16.6f), -8); PicnicTable(new Vector3(15.8f, Up, -8.5f), 85);
        Pallets(new Vector3(9f, Up, 17.6f), 10, 5); Pallets(new Vector3(11.6f, Up, 18f), -14, 7); Pallets(new Vector3(-17.8f, Up, -9f), 30, 6);
        kit.Box("metal", new Vector3(-17.6f, Up + 0.7f, -17.6f), Quaternion.Euler(0, 45, 0), new Vector3(2.6f, 1.4f, 1.5f), redBox, true, 0.06f);
        kit.Box("metal", new Vector3(-17.6f, Up + 1.45f, -17.6f), Quaternion.Euler(0, 45, 0), new Vector3(1.1f, 0.14f, 0.5f), redBox * 0.6f, true, 0.03f);
        for (int i = 0; i < 5; i++) kit.Box("metal", new Vector3(6f + i * 0.72f, Up + 1.1f, -19.6f), Quaternion.identity, new Vector3(0.68f, 2.2f, 0.7f), i == 3 ? redBox : tableBlue * 0.7f, true, 0.03f);
        Sofa(new Vector3(-3f, Up, -18.6f), 0, slate);

        // Light: a few cold panels, and red where it says keep out
        foreach (float s in new[] { -1f, 1f })
        {
            Panel(s * 16f, HubRoof, 16f, 1.4f, 0.6f, cool, 2.4f, 3.6f); Panel(s * 16f, HubRoof, -4f * s, 1.4f, 0.6f, cool, 2.2f, 3.6f);
            Panel(s * 7f, HubRoof, 16f, 1.4f, 0.6f, cool, 2.2f, 3.6f); Panel(s * 7f, HubRoof, 8f, 1.4f, 0.6f, cool, 2.0f, 4.2f); Panel(s * 7f, HubRoof, -8f, 1.4f, 0.6f, cool, 2.0f, 4.2f);
        }
        Panel(16f, HubRoof, -16f, 1.4f, 0.6f, cool, 2.2f, 3.6f); Panel(4, HubRoof, -16f, 1.4f, 0.6f, cool, 0, 0);
        RedLamp(new Vector3(-15f, HubRoof - 0.7f, -15f), 2.6f, 4.5f); RedLamp(new Vector3(11.7f, 3.1f, 2.4f), 2.4f, 3f); RedLamp(new Vector3(-11.7f, 3.1f, -2.4f), 2.4f, 3f); RedLamp(new Vector3(19.7f, 7.6f, 0), 1.8f, 3f);

        // Signs over the ways out
        Words("SNOW LOUNGE\nCHAIR ROOM", new Vector3(0, 3.27f, 11.98f), 0, 0.022f, hazard.gamma); Words("COLD STORE", new Vector3(11.98f, 3.25f, 0), 90, 0.03f, hazard.gamma);
        Words("LONG HALL", new Vector3(-11.98f, 3.25f, 0), -90, 0.03f, hazard.gamma); Words("YELLOW ROOMS", new Vector3(0, 3.25f, -11.98f), 180, 0.03f, hazard.gamma);
        Words("CHAIR ROOM", new Vector3(0, 7.5f, 19.97f), 0, 0.05f, hazard.gamma); Words("COLD STORE", new Vector3(19.97f, 7.35f, 2.2f), 90, 0.05f, hazard.gamma); Words("LONG HALL", new Vector3(-19.97f, 7.5f, 0), -90, 0.05f, hazard.gamma);
        BoardCase();
        HatStall();
        NameBoard();
        // The hanging sign
        kit.Box("metal", new Vector3(0, 5.75f, 12.2f), Quaternion.identity, new Vector3(8.4f, 2.3f, 0.2f), tar * 2f, true, 0.06f);
        foreach (float y in new[] { 4.56f, 6.94f }) kit.Box("metal", new Vector3(0, y, 12.15f), Quaternion.identity, new Vector3(8.5f, 0.12f, 0.34f), hazard, false);
        foreach (float x in new[] { -3.6f, 3.6f }) Bar("metal", new Vector3(x, 7.9f, 12.2f), Quaternion.identity, new Vector3(0.08f, 2f, 0.08f), tar);
        Duct("metal", galv, 0.3f, new Vector3(-19.4f, 8.1f, -19.4f), new Vector3(-19.4f, 8.1f, 19.4f), new Vector3(19.4f, 8.1f, 19.4f));
    }

    static void Canteen()
    {
        Begin("Canteen", new Color(0.12f, 0.14f, 0.17f), new Color(0.10f, 0.10f, 0.12f), 0.6f);
        Shell(-12, 12, 12.5f, 20, 0, 3.5f, new Skin { high = ivory * 0.9f, low = tableBlue * 0.75f, lowTop = 1.1f, ground = paleTile, ground2 = tableBlue * 0.7f, roof = coldWall },
            new Door(2, 0, 3, 0, 3, true), new Door(2, -5, 3.2f, 0.9f, 2.7f, true), new Door(2, 5, 3.2f, 0.9f, 2.7f, true), new Door(2, -9.4f, 2.6f, 0.9f, 2.7f, true), new Door(2, 9.4f, 2.6f, 0.9f, 2.7f, true),
            new Door(0, 0, 3, 0, 3), new Door(1, 16, 1.5f, 0, 1.5f));
        PicnicTable(new Vector3(-8.6f, 0, 16.6f), 90); PicnicTable(new Vector3(-4.6f, 0, 16.4f), 84); PicnicTable(new Vector3(5f, 0, 16.6f), 95);
        Vending(new Vector3(-11.4f, 0, 13.8f), 90, redBox, party[0]);
        // A counter with nobody behind it
        ShapeKit.Feel(kit.Box("metal", new Vector3(8.8f, 0.55f, 18.9f), Quaternion.identity, new Vector3(5f, 1.1f, 0.8f), galv, true, 0.03f), MoveSurface.Sound.Metal);
        for (int i = 0; i < 6; i++) kit.Spin("metal", new Vector3(6.9f + i * 0.7f, 1.1f, 18.9f), Quaternion.identity, new[] { new Vector2(0.12f, 0), new Vector2(0.2f, 0.07f), new Vector2(0.05f, 0.03f) }, 9, k => i == 4 ? party[0] * 0.6f : ivory, 0f, false);
        foreach (float x in new[] { -8.5f, -3.5f, 3.5f, 8.5f }) Panel(x, 3.5f, 16.2f, 1.3f, 0.6f, cool, x == 3.5f ? 0f : 1.7f, 2.8f);
        Words("LUNCH IS OVER", new Vector3(8.8f, 2.5f, 19.97f), 0, 0.03f, new Color(0.8f, 0.2f, 0.15f));
    }

    // ---- Cold Store: shelves, crates and party lights ----

    static void ColdStore()
    {
        Begin("Cold Store", new Color(0.13f, 0.17f, 0.23f), new Color(0.10f, 0.12f, 0.16f), 0.7f);
        Color wall = ShapeKit.Hex("#9FB6CA"), ground = ShapeKit.Hex("#9FB4C8");
        Shell(24, 66, -9, 9, 0, 8, new Skin { high = wall, ground = ground, ground2 = ground * 0.94f, roof = wall * 0.85f, frame = darkWall },
            new Door(3, 0, 3.4f, 0, 3), new Door(3, 0, 3.4f, Up, 7), new Door(0, 38, 3.4f, 0, 3), new Door(0, 29, 1.5f, 0, 1.5f), new Door(1, 0, 3.4f, 0, 3.2f), new Door(2, 28.4f, 2.4f, 0, 2.6f));
        // Sloping sides under the ceiling
        foreach (float s in new[] { -1f, 1f })
        {
            Quaternion q = Quaternion.LookRotation(new Vector3(0, 2.6f, -s * 3.4f)) ;
            Vector3 middle = new Vector3(45, 6.7f, s * 7.3f);
            kit.Quad("plaster", new Vector3(24, 5.4f, s * 9), new Vector3(66, 5.4f, s * 9), new Vector3(66, 8, s * 5.6f), new Vector3(24, 8, s * 5.6f), new Vector3(0, -1, -s), wall * 0.95f);
            Solid(middle + new Vector3(0, 0.2f, s * 0.15f), new Vector3(42, 0.5f, 4.3f), MoveSurface.Sound.Stone, q);
        }
        // Balcony at the end nearest the Pit, with a ramp down
        ShapeKit.Feel(kit.Box("metal", new Vector3(25.6f, Up - 0.2f, 0), Quaternion.identity, new Vector3(3.2f, 0.4f, 17.9f), steel), MoveSurface.Sound.Metal);
        Stripes(new Vector3(27.2f, Up, -8.9f), new Vector3(27.2f, Up, 6.3f), 0.4f, Vector3.right);
        foreach (float z in new[] { -8.4f, -3f, 3f }) Pillar(27f, z, 0, Up - 0.4f, 0.3f, "metal", steel, hazard);
        Ramp("metal", new Vector3(35.2f, 0, 7.7f), new Vector3(27.1f, Up, 7.7f), 2.2f, steel, MoveSurface.Sound.Metal);

        for (int i = 0; i < 6; i++) Rack(new Vector3(32.2f + i * 5.7f, 0, -7.4f), 4.8f, 3);
        for (int i = 0; i < 4; i++) Rack(new Vector3(43.4f + i * 5.7f, 0, 7.4f), 4.8f, 3);
        Pallets(new Vector3(44, 0, 1.6f), 12, 4); Pallets(new Vector3(52.5f, 0, -2f), -20, 5); Crate(new Vector3(36f, 0, -2.6f), 20, 1.2f); Crate(new Vector3(37.3f, 0, -2.3f), -10, 1.2f); Crate(new Vector3(36.6f, 1.2f, -2.4f), 40, 1f);
        Crate(new Vector3(58f, 0, 2.6f), 15, 1.2f); Crate(new Vector3(59f, 0, 1.4f), -25, 0.9f);
        for (int i = 0; i < 26; i++) Patch("snow", new Vector3(kit.Rand(28f, 65f), 0.012f + i * 0.0006f, kit.Rand(-5.5f, 5.5f)), kit.Rand(0.5f, 1.7f), Color.Lerp(ground, snowWhite, 0.55f), 0f, 1.6f);
        for (int i = 0; i < 9; i++) SnowHeap(new Vector3(kit.Rand(30f, 65f), 0, (i % 2 * 2 - 1) * kit.Rand(8.4f, 8.8f)), kit.Rand(0.5f, 1f), kit.Rand(0.15f, 0.4f));

        for (int i = 0; i < 7; i++)
        {
            float x = 29.5f + i * 5.7f;
            Fairy(0.7f, new Vector3(x, 6.9f, -7f), new Vector3(x + 0.4f, 7.7f, 0f), new Vector3(x, 6.9f, 7f));
        }
        for (int i = 0; i < 4; i++) Panel(33f + i * 9.6f, 8f, 0, 0.7f, 2.4f, cool, i == 2 ? 0f : 3.2f, 4.6f);
        Panel(25.6f, 8f, 0, 0.7f, 1.6f, cool, 1.8f, 3.2f);
        kit.lamps.Add(new ShapeKit.Lamp { at = new Vector3(64, 3.5f, 0), colour = new Color(1.6f, 0.9f, 0.5f), reach = 3f });
        Words("KEEP FROZEN", new Vector3(45, 4.9f, 8.97f), 0, 0.06f, new Color(0.15f, 0.3f, 0.5f));
        // A cage in the corner: only Tonne gets in the quick way
        Material weak = GymBuilder.Mat("Brick", new Color(0.62f, 0.68f, 0.76f));
        weak.SetTexture("_BaseMap", Bricks());
        GymBuilder.Weak(new Vector3(66.25f, 1.5f, 6.5f), new Vector3(0.4f, 3f, 2.6f), weak);
    }

    // ---- Snow Lounge: it snowed indoors ----

    static void SnowLounge()
    {
        Begin("Snow Lounge", new Color(0.21f, 0.20f, 0.12f), new Color(0.16f, 0.15f, 0.08f), 0.7f);
        Color ground = ShapeKit.Hex("#C6B050");
        Shell(18, 44, 26, 48, 0, 9, new Skin { wall = "plaster", high = lemon, floor = "carpet", ceiling = "ceilingtile", ground = ground, ground2 = ground, roof = lemon * 1.05f, skirt = orangeWood, frame = lemon * 0.9f, step = MoveSurface.Sound.Soft },
            new Door(3, 37, 3.4f, 0, 3), new Door(3, 37, 3.4f, Up, 7), new Door(2, 38, 3.4f, 0, 3), new Door(1, 36, 3.4f, 0, 3.2f));
        // The high ledge, and the snow slide off it
        Floor("carpet", 18, 24, 26, 48, Up, ground, ground, MoveSurface.Sound.Soft, 0.5f, 0f);
        kit.Quad("plaster", new Vector3(18, Up - 0.5f, 26), new Vector3(24, Up - 0.5f, 26), new Vector3(24, Up - 0.5f, 48), new Vector3(18, Up - 0.5f, 48), Vector3.down, lemon);
        void Parapet(float z0, float z1)
        {
            ShapeKit.Feel(kit.Box("plaster", new Vector3(23.85f, Up + 0.1f, (z0 + z1) / 2f), Quaternion.identity, new Vector3(0.36f, 1.3f, z1 - z0), lemon, true, 0.02f), MoveSurface.Sound.Stone);
            ShapeKit.Feel(kit.Box("wood", new Vector3(23.85f, Up + 0.8f, (z0 + z1) / 2f), Quaternion.identity, new Vector3(0.7f, 0.12f, z1 - z0), orangeWood, true, 0.03f), MoveSurface.Sound.Wood);
            for (float z = z0 + 0.6f; z < z1 - 0.4f; z += 2.3f) kit.Spin("snow", new Vector3(23.85f + kit.Rand(-0.1f, 0.1f), Up + 0.83f, z), Quaternion.identity, new[] { new Vector2(0.42f, 0), new Vector2(0.34f, 0.12f), new Vector2(0.03f, 0.2f) }, 9, k => snowWhite, 0.12f, false);
        }
        Parapet(32.2f, 48f);
        Parapet(26f, 28f);
        foreach (float z in new[] { 32f, 40f, 47f }) Pillar(23.6f, z, 0, Up - 0.5f, 0.6f, "plaster", lemon, orangeWood);
        Ramp("snow", new Vector3(33.2f, 0, 30.1f), new Vector3(24.1f, Up, 30.1f), 3.8f, snowWhite, MoveSurface.Sound.Soft, 0.55f, false);
        SnowHeap(new Vector3(34, 0, 30.1f), 2.2f, 0.5f);
        for (int i = 0; i < 12; i++) SnowHeap(new Vector3(i % 3 == 0 ? 25f + i : kit.Rand(40f, 43.5f), 0, i % 3 == 0 ? kit.Rand(46f, 47.8f) : i % 3 == 1 ? kit.Rand(27f, 31.5f) : kit.Rand(41f, 47f)), kit.Rand(0.8f, 2f), kit.Rand(0.3f, 0.9f));
        for (int i = 0; i < 34; i++) Patch("snow", new Vector3(kit.Rand(25f, 43f), 0.012f + i * 0.0005f, kit.Rand(27f, 47f)), kit.Rand(0.5f, 1.7f), snowWhite, 0.03f);
        for (int i = 0; i < 8; i++) Patch("snow", new Vector3(kit.Rand(19f, 22.6f), Up + 0.012f + i * 0.0006f, kit.Rand(27f, 47f)), kit.Rand(0.5f, 1.4f), snowWhite, 0.03f);

        Sofa(new Vector3(30f, 0, 44.5f), 160, ShapeKit.Hex("#A9A58C")); Dresser(new Vector3(27f, 0, 46.8f), 180, true);
        // A door that goes nowhere
        var way = Quaternion.Euler(0, 24, 0);
        ShapeKit.Feel(kit.Box("wood", new Vector3(37.4f, 1.35f, 38.5f), way, new Vector3(1.3f, 2.7f, 0.1f), orangeWood, true, 0.02f), MoveSurface.Sound.Wood);
        foreach (float y in new[] { 0.75f, 1.95f }) kit.Box("wood", new Vector3(37.4f, y, 38.5f), way, new Vector3(0.9f, 0.9f, 0.14f), orangeWood * 1.25f, false, 0.03f);
        kit.Spin("metal", new Vector3(37.4f, 1.3f, 38.5f) + way * new Vector3(0.5f, 0, -0.12f), way * Quaternion.Euler(90, 0, 0), new[] { new Vector2(0.06f, -0.04f), new Vector2(0.06f, 0.03f), new Vector2(0.01f, 0.05f) }, 8, k => hazard, 0f, false);
        foreach (var (x, z, yaw) in new[] { (33f, 40.5f, 30f), (34.6f, 42.4f, 200f), (32.2f, 42.6f, 120f), (41f, 34f, -60f), (40.2f, 43f, 170f) }) Chair(new Vector3(x, 0, z), Quaternion.Euler(0, yaw, 0));
        Chair(new Vector3(28.6f, 0.2f, 36f), Quaternion.Euler(-70, 40, 10));
        SnowApe(new Vector3(40f, 0, 39.4f), 215);

        Fairy(1f, new Vector3(18.3f, 8.3f, 29), new Vector3(27, 8.7f, 30.5f), new Vector3(35.5f, 8.7f, 29), new Vector3(43.7f, 8.2f, 31));
        Fairy(1f, new Vector3(18.3f, 8.3f, 36), new Vector3(27, 8.7f, 37.5f), new Vector3(35.5f, 8.7f, 36), new Vector3(43.7f, 8.2f, 38));
        Fairy(1f, new Vector3(18.3f, 8.3f, 44), new Vector3(27, 8.7f, 43.5f), new Vector3(35.5f, 8.7f, 45), new Vector3(43.7f, 8.2f, 44));
        foreach (float x in new[] { 22f, 30f, 38.5f }) foreach (float z in new[] { 30.5f, 37f, 43.5f }) Panel(x, 9, z, 1.2f, 1.2f, cool, 2.3f, 4.2f);
        Panel(21, 3.5f, 33, 1f, 1f, warm, 1.1f, 2.4f); Panel(21, 3.5f, 43, 1f, 1f, warm, 0f, 0f);
    }

    /// <summary>Somebody built an ape out of snow.</summary>
    static void SnowApe(Vector3 at, float yaw)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        GameObject Ball(Vector3 p, Vector3 r, Color c, string m = "snow", bool solid = true)
        {
            var outline = Enumerable.Range(0, 8).Select(i => new Vector2(Mathf.Max(0.01f, Mathf.Sin(i / 7f * Mathf.PI)), -Mathf.Cos(i / 7f * Mathf.PI))).Select(v => new Vector2(v.x * r.x, v.y * r.y)).ToArray();
            return kit.Spin(m, at + q * p, q, outline, 12, k => c, 0.02f, solid);
        }
        ShapeKit.Feel(Ball(new Vector3(0, 0.65f, 0), new Vector3(0.75f, 0.72f, 1), snowWhite), MoveSurface.Sound.Soft);
        ShapeKit.Feel(Ball(new Vector3(0, 1.62f, 0.05f), new Vector3(0.5f, 0.5f, 1), snowWhite), MoveSurface.Sound.Soft);
        foreach (float s in new[] { -1f, 1f })
        {
            Ball(new Vector3(s * 0.52f, 1.68f, 0), new Vector3(0.15f, 0.17f, 1), snowWhite, "snow", false);
            Ball(new Vector3(s * 0.17f, 1.72f, 0.5f), new Vector3(0.06f, 0.07f, 1), tar, "metal", false);
            kit.Tube("snow", new[] { at + q * new Vector3(s * 0.6f, 1.05f, 0.1f), at + q * new Vector3(s * 1.05f, 0.75f, 0.35f), at + q * new Vector3(s * 0.95f, 0.05f, 0.6f) }, new[] { 0.2f, 0.18f, 0.2f }, 8, snowWhite, 0.05f, MoveSurface.Sound.Soft, false, 3);
        }
        for (int i = -3; i <= 3; i++) Ball(new Vector3(i * 0.075f, 1.44f + i * i * 0.008f, 0.52f - i * i * 0.006f), new Vector3(0.03f, 0.03f, 1), tar, "metal", false);
    }

    // ---- Chair Room: the chairs got up ----

    static void ChairRoom()
    {
        Begin("Chair Room", new Color(0.17f, 0.13f, 0.06f), new Color(0.13f, 0.10f, 0.05f), 0.6f);
        Shell(-14, 14, 24, 50, 0, 11, new Skin { wall = "wallpaper2", high = ochre, floor = "carpet", ceiling = "ceilingtile", ground = ochreFloor, ground2 = ochreFloor, roof = ochre * 0.8f, skirt = ochre * 1.35f, frame = ochre * 0.8f, step = MoveSurface.Sound.Soft },
            new Door(2, 0, 3, 0, 3), new Door(2, 0, 3.4f, Up, 7), new Door(1, 37, 3.4f, 0, 3), new Door(1, 37, 3.4f, Up, 7), new Door(3, 42, 3.4f, 0, 3.2f), new Door(0, 0, 3.4f, 0, 3.2f));
        // Balcony all the way round
        const float inX = 11f, inZ0 = 27f, inZ1 = 47f;
        foreach (var (x0, x1, z0, z1) in new[] { (-14f, 14f, 24f, inZ0), (-14f, 14f, inZ1, 50f), (-14f, -inX, inZ0, inZ1), (inX, 14f, inZ0, inZ1) })
        {
            Floor("carpet", x0, x1, z0, z1, Up, ochreFloor, ochreFloor, MoveSurface.Sound.Soft, 0.4f, 0f);
            kit.Quad("plaster", new Vector3(x0, Up - 0.4f, z0), new Vector3(x1, Up - 0.4f, z0), new Vector3(x1, Up - 0.4f, z1), new Vector3(x0, Up - 0.4f, z1), Vector3.down, ochre * 0.8f);
        }
        void Edge(Vector3 a, Vector3 b, Vector3 out_, bool rail)
        {
            Quaternion q = Quaternion.LookRotation(b - a);
            float length = (b - a).magnitude;
            Bar("plaster", (a + b) / 2f + Vector3.up * (Up - 0.2f) + out_ * 0.03f, q, new Vector3(0.08f, 0.44f, length), ochre * 1.4f);
            if (!rail) return;
            ShapeKit.Feel(kit.Box("wood", (a + b) / 2f + Vector3.up * (Up + 0.95f) - out_ * 0.12f, q, new Vector3(0.1f, 0.09f, length), mahogany * 1.4f, true, 0.02f), MoveSurface.Sound.Wood, true);
            int n = Mathf.RoundToInt(length / 2f);
            for (int i = 0; i <= n; i++) Bar("wood", Vector3.Lerp(a, b, i / (float)n) + Vector3.up * (Up + 0.48f) - out_ * 0.12f, q, new Vector3(0.07f, 0.95f, 0.07f), mahogany * 1.2f);
        }
        Edge(new Vector3(-inX, 0, inZ0), new Vector3(-1.7f, 0, inZ0), Vector3.forward, true); Edge(new Vector3(1.7f, 0, inZ0), new Vector3(inX, 0, inZ0), Vector3.forward, true);
        Edge(new Vector3(-1.7f, 0, inZ0), new Vector3(1.7f, 0, inZ0), Vector3.forward, false); // a gap to jump from
        Edge(new Vector3(-inX, 0, inZ1), new Vector3(inX, 0, inZ1), Vector3.back, true);
        Edge(new Vector3(inX, 0, inZ0), new Vector3(inX, 0, inZ1), Vector3.left, true);
        Edge(new Vector3(-inX, 0, inZ0), new Vector3(-inX, 0, 37.8f), Vector3.right, true); Edge(new Vector3(-inX, 0, 40f), new Vector3(-inX, 0, inZ1), Vector3.right, true); Edge(new Vector3(-inX, 0, 37.8f), new Vector3(-inX, 0, 40f), Vector3.right, false);
        foreach (float x in new[] { -inX - 0.3f, inX + 0.3f }) foreach (float z in new[] { inZ0 - 0.3f, 33.5f, inZ1 + 0.3f }) Pillar(x, z, 0, Up - 0.4f, 0.5f, "wallpaper2", ochre, ochre * 1.35f);
        // Stairs' ramp
        Ramp("wood", new Vector3(-9.8f, 0, 29.6f), new Vector3(-9.8f, Up, 37.8f), 2.1f, mahogany * 1.3f, MoveSurface.Sound.Wood, 0f, false);
        ShapeKit.Feel(kit.Box("wood", new Vector3(-9.85f, Up - 0.12f, 38.9f), Quaternion.identity, new Vector3(2.2f, 0.24f, 2.2f), mahogany * 1.3f), MoveSurface.Sound.Wood);

        // Our own twist on it: the chairs fly in a spiral you can climb, up to something at the top
        for (int i = 0; i < 26; i++)
        {
            float t = i / 25f, a = t * 3.1f * Mathf.PI * 2f + 0.6f, r = Mathf.Lerp(6.2f, 3.1f, t);
            var at = new Vector3(1f + Mathf.Cos(a) * r, 0.9f + t * 7.6f, 37f + Mathf.Sin(a) * r * 0.95f);
            Chair(at, Quaternion.Euler(kit.Rand(-28f, 28f), -a * Mathf.Rad2Deg + 90f + kit.Rand(-30f, 30f), kit.Rand(-28f, 28f)), 1.35f);
        }
        // The throne: one chair hangs from the ceiling, the right way up, in gold
        var top = new Vector3(1f, 8.6f, 37f);
        ShapeKit.Feel(kit.Spin("wood", top, Quaternion.identity, new[] { new Vector2(0.01f, -0.22f), new Vector2(1.5f, -0.16f), new Vector2(1.6f, 0f), new Vector2(0.01f, 0f) }, 14, k => mahogany * 1.3f), MoveSurface.Sound.Wood);
        for (int i = 0; i < 4; i++) { float a = i * 90f + 45f; Vector3 o = Quaternion.Euler(0, a, 0) * Vector3.forward * 1.4f; kit.Tube("metal", new[] { top + o, new Vector3(top.x + o.x * 0.4f, 11f, top.z + o.z * 0.4f) }, new[] { 0.03f, 0.03f }, 5, tar * 2f, 0f, MoveSurface.Sound.Metal, true, 1); }
        for (int i = 0; i < 1; i++)
        {
            Color gold = ShapeKit.Hex("#E8B93A");
            void G(float x, float y, float z, float w, float h, float d) => kit.Box("metal", top + new Vector3(x, y, z) * 1.3f, Quaternion.identity, new Vector3(w, h, d) * 1.3f, gold, y > 0.4f, 0.03f);
            G(0, 0.44f, 0, 0.5f, 0.12f, 0.46f); G(0, 0.85f, 0.24f, 0.5f, 0.8f, 0.07f);
            foreach (float x in new[] { -0.2f, 0.2f }) foreach (float z in new[] { -0.18f, 0.2f }) G(x, 0.2f, z, 0.07f, 0.4f, 0.07f);
            for (int k = -1; k <= 1; k++) G(k * 0.18f, 1.32f + (k == 0 ? 0.06f : 0), 0.24f, 0.07f, 0.16f, 0.06f);
        }
        kit.lamps.Add(new ShapeKit.Lamp { at = top + Vector3.up * 1.9f, colour = new Color(2.4f, 1.8f, 0.7f), reach = 2.2f });

        foreach (var (x, z, yaw) in new[] { (5.6f, 30.5f, -40f), (-3.8f, 45f, 160f), (7.6f, 44.2f, 230f), (-6.4f, 32.4f, 80f) }) Chair(new Vector3(x, 0, z), Quaternion.Euler(0, yaw, 0));
        Chair(new Vector3(-6f, 0.25f, 43.5f), Quaternion.Euler(-85, 20, 0));
        foreach (var (x, z, yaw) in new[] { (-12.6f, 46.4f, 120f), (12.7f, 30f, -90f), (6f, 48.8f, 180f), (12.6f, 45f, -110f) }) Chair(new Vector3(x, Up, z), Quaternion.Euler(0, yaw, 0));
        Sofa(new Vector3(-1.2f, 0, 40.6f), 165, lilac); Dresser(new Vector3(2.4f, 0, 31.6f), 180, true);
        foreach (float x in new[] { -7.5f, 0f, 7.5f }) foreach (float z in new[] { 29f, 37f, 45f }) if (x != 0f || z != 37f) Panel(x, 11, z, 1f, 0.6f, warm, (x + z) % 2 == 0 ? 3f : 2.5f, 4.6f);
        foreach (float z in new[] { 30f, 42f }) { Panel(12.5f, 3.6f, z, 0.7f, 0.7f, warm, 1f, 2f); Panel(-12.5f, 3.6f, z, 0.7f, 0.7f, warm, z > 40f ? 1f : 0f, 2f); }
        Words("PLEASE STAY SEATED", new Vector3(0, 8.6f, 49.97f), 0, 0.09f, new Color(0.25f, 0.12f, 0.05f));
    }

    // ---- Long Hall: bare concrete, too big ----

    static void LongHall()
    {
        Begin("Long Hall", new Color(0.12f, 0.16f, 0.19f), new Color(0.09f, 0.11f, 0.13f), 0.75f);
        Color c = ShapeKit.Hex("#8A9AA6"), dark = ShapeKit.Hex("#5B6872");
        Shell(-56, -24, -11, 11, 0, 8, new Skin { high = c, ground = ShapeKit.Hex("#93A4B0"), ground2 = ShapeKit.Hex("#8C9DA9"), roof = dark, frame = dark, skirt = dark },
            new Door(1, 0, 3.4f, 0, 3), new Door(1, 0, 3.4f, Up, 7), new Door(0, -40, 3.4f, 0, 3.4f), new Door(2, -40, 3.4f, 0, 3.4f), new Door(3, -2, 3.4f, 0, 3.2f));
        void Block(float x, float y, float z, float w, float h, float d, Color k) => ShapeKit.Feel(kit.Box("plaster", new Vector3(x, y, z), Quaternion.identity, new Vector3(w, h, d), k, true, 0.05f), MoveSurface.Sound.Stone);
        // Ledge and ramp on the Pit's side
        Block(-25.4f, Up - 0.2f, 0, 2.8f, 0.4f, 21.9f, c);
        Stripes(new Vector3(-26.8f, Up, 10.9f), new Vector3(-26.8f, Up, -8.2f), 0.4f, Vector3.left);
        Ramp("plaster", new Vector3(-35f, 0, -9.6f), new Vector3(-26.7f, Up, -9.6f), 2.5f, c, MoveSurface.Sound.Stone, 0f, false);
        // Huge blocks hanging from the ceiling, and one great arch
        Block(-34f, 6.6f, 4.5f, 6f, 2.8f, 5f, dark); Block(-46f, 6.2f, -3.5f, 5f, 3.6f, 6f, dark); Block(-52f, 7f, 7f, 5f, 2f, 5f, dark);
        foreach (float s in new[] { -1f, 1f }) Block(-43f, 3f, s * 4.6f, 1.6f, 6f, 1.6f, c);
        Block(-43f, 6.6f, 0, 1.7f, 1.4f, 11f, c);
        // Low walls to hide behind, and slots to climb between
        Block(-33f, 0.7f, 3.4f, 5f, 1.4f, 0.6f, c); Block(-49.5f, 0.7f, 1.8f, 0.6f, 1.4f, 5f, c); Block(-36.4f, 0.55f, -4.4f, 1.6f, 1.1f, 1.6f, c);
        Block(-53.6f, 2.9f, -8.2f, 0.7f, 5.8f, 3.6f, c); Block(-51.6f, 2.9f, -8.2f, 0.7f, 5.8f, 3.6f, c); Block(-48.8f, 5.55f, -9.2f, 4.9f, 0.5f, 3f, c);
        for (int i = 0; i < 8; i++) ShapeKit.Feel(kit.Box("metal", new Vector3(-55.8f, 0.9f + i * 0.6f, 3f + (i % 2 - 0.5f)), Quaternion.identity, new Vector3(0.3f, 0.13f, 0.62f), hazard, true, 0.03f), MoveSurface.Sound.Metal, true);
        Block(-54.6f, 5.7f, 3f, 2.8f, 0.35f, 5f, c);
        Duct("metal", rust, 0.24f, new Vector3(-55.5f, 7.2f, 10.5f), new Vector3(-24.5f, 7.2f, 10.5f)); Duct("metal", galv, 0.16f, new Vector3(-55.5f, 6.6f, 10.6f), new Vector3(-24.5f, 6.6f, 10.6f));
        for (int i = 0; i < 9; i++) Patch("plaster", new Vector3(kit.Rand(-54f, -28f), 0.012f + i * 0.0006f, kit.Rand(-9f, 9f)), kit.Rand(0.8f, 2.2f), dark * 0.7f);
        Pallets(new Vector3(-29.4f, 0, 8.6f), 15, 5); Crate(new Vector3(-31.4f, 0, 8.8f), -12, 1.2f);
        foreach (var (x, z, p) in new[] { (-30f, -3f, 3.4f), (-38.6f, 6.5f, 3.2f), (-38.6f, -5.5f, 3.4f), (-50f, 2.6f, 3.4f), (-52.5f, -4.5f, 0f), (-30f, 8f, 2.4f) }) Twin(x, 8, z, false, p, 4.4f);
        Words("LEVEL -4", new Vector3(-55.97f, 4.6f, -2f), -90, 0.16f, new Color(0.25f, 0.3f, 0.34f));
    }

    // ---- Yellow Rooms: wallpaper that goes on for ever ----

    static void YellowRooms()
    {
        Begin("Yellow Rooms", new Color(0.24f, 0.22f, 0.09f), new Color(0.20f, 0.18f, 0.08f), 0.85f);
        const float roof = 3.7f;
        Shell(-24, 26, -62, -24, 0, roof, new Skin { wall = "wallpaper", high = paper, floor = "carpet", ceiling = "ceilingtile", ground = carpet, ground2 = carpet, roof = ceilingYellow, skirt = paperDark, frame = paperDark, step = MoveSurface.Sound.Soft },
            new Door(0, 0, 3.4f, 0, 3), new Door(1, -36, 3.4f, 0, 3.4f), new Door(3, -44, 3.4f, 0, 3.4f), new Door(2, 12, 3.4f, 0, 3.2f));
        void Wall_(float x0, float z0, float x1, float z1)
        {
            var at = new Vector3((x0 + x1) / 2f, roof / 2f, (z0 + z1) / 2f);
            var size = new Vector3(Mathf.Max(0.5f, Mathf.Abs(x1 - x0)), roof, Mathf.Max(0.5f, Mathf.Abs(z1 - z0)));
            ShapeKit.Feel(kit.Box("wallpaper", at, Quaternion.identity, size, kit.Vary(paper, 0.03f), true, 0.02f), MoveSurface.Sound.Stone);
            Bar("wood", new Vector3(at.x, 0.09f, at.z), Quaternion.identity, new Vector3(size.x + 0.06f, 0.18f, size.z + 0.06f), paperDark);
        }
        // Loose rooms, always with two ways out
        Wall_(-24, -32, -15, -32); Wall_(-11, -32, -4.5f, -32); Wall_(-4.5f, -32, -4.5f, -28); Wall_(5, -24, 5, -31); Wall_(5, -34.5f, 5, -40); Wall_(5, -40, 11, -40);
        Wall_(14.5f, -40, 19, -40); Wall_(19, -40, 19, -46); Wall_(12, -28.5f, 21, -28.5f); Wall_(12, -28.5f, 12, -33);
        Wall_(-17, -36, -17, -41.5f); Wall_(-17, -36, -9, -36); Wall_(-9, -39.5f, -9, -47); Wall_(-19, -48, -9, -48); Wall_(-19, -48, -19, -56);
        Wall_(-3.5f, -46, 4, -46); Wall_(4, -46, 4, -52); Wall_(-3.5f, -49.5f, -3.5f, -56); Wall_(-13, -53, -8, -53); Wall_(-13, -53, -13, -58.5f);
        Wall_(9.5f, -46, 9.5f, -56); Wall_(9.5f, -51, 15, -51); Wall_(20, -50.5f, 20, -58); Wall_(14, -56, 20, -56); Wall_(0.5f, -56, 5.5f, -56);
        foreach (var (x, z) in new[] { (-0.5f, -37.5f), (0.5f, -41.5f), (-13f, -28f), (-20.5f, -28f), (16f, -34.5f), (22f, -33f), (22.5f, -44f), (-5.5f, -52f), (14.5f, -45.5f), (-21f, -52f), (0f, -59f), (23f, -56f), (-13f, -44.5f), (8.6f, -28f) }) Pillar(x, z, 0, roof, 1.1f, "wallpaper", paper, paperDark);
        // Tonne's short cuts
        Material weak = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Gym/Weak.mat") ?? GymBuilder.Mat("Weak", Color.white);
        weak.SetTexture("_BaseMap", null);
        weak.SetColor("_BaseColor", new Color(0.72f, 0.60f, 0.28f));
        EditorUtility.SetDirty(weak);
        GymBuilder.Weak(new Vector3(-13f, roof / 2f, -32f), new Vector3(4f, roof, 0.35f), weak);
        GymBuilder.Weak(new Vector3(17.2f, roof / 2f, -51f), new Vector3(4.4f, roof, 0.35f), weak);

        Physics.SyncTransforms();
        int lamp = 0;
        for (float x = -21.5f; x < 25f; x += 4.7f)
            for (float z = -59.5f; z < -25f; z += 4.7f)
            {
                // Some have died, most of them in one dark corner
                bool corner = x < -8f && z < -47f;
                bool dead = corner ? lamp % 3 != 0 : lamp % 11 == 5;
                lamp++;
                if (Physics.CheckBox(new Vector3(x, roof - 0.4f, z), new Vector3(0.7f, 0.2f, 0.7f))) continue; // inside a wall
                Panel(x, roof, z, 1.2f, 1.2f, warm, dead ? 0f : 1.55f, 2.9f);
            }
        for (int i = 0; i < 14; i++) Patch("carpet", new Vector3(kit.Rand(-22f, 24f), 0.012f + i * 0.0006f, kit.Rand(-60f, -26f)), kit.Rand(0.5f, 1.6f), carpet * 0.6f);
        // Things that don't belong
        Chair(new Vector3(-21.5f, 0, -58.8f), Quaternion.Euler(0, 45, 0)); Chair(new Vector3(22.8f, 0, -60f), Quaternion.Euler(0, -30, 0)); Sofa(new Vector3(2f, 0, -61.2f), 0, paperDark);
        Dresser(new Vector3(-15.6f, 0, -37f), 180, false); Pallets(new Vector3(24.4f, 0, -26f), 8, 4); Vending(new Vector3(-23.3f, 0, -38f), 90, paperDark, ShapeKit.Hex("#FFF08A"));
        Words("you were here", new Vector3(-21f, 1.6f, -61.97f), 180, 0.03f, new Color(0.35f, 0.25f, 0.08f));
        RedLamp(new Vector3(-23.7f, 3f, -60f), 1.6f, 3f);
    }

    // ---- Tunnels ----

    static void Tunnels()
    {
        Color c = ShapeKit.Hex("#B4BABD"), dark = ShapeKit.Hex("#5B6872");
        Skin S(Color? wall = null) => new Skin { high = wall ?? c, ground = ShapeKit.Hex("#93A4B0"), ground2 = ShapeKit.Hex("#8C9DA9"), roof = ShapeKit.Hex("#8E979C"), frame = dark, skirt = tar };
        var up = new Color(0.10f, 0.13f, 0.16f); var down = new Color(0.08f, 0.10f, 0.12f);

        Begin("Hub East", up, down, 0.7f);
        Shell(12.5f, 23.5f, -1.7f, 1.7f, 0, 3, S(), new Door(1, 0, 3.4f, 0, 3, true), new Door(3, 0, 3.4f, 0, 3, true)); Twin(18, 3, 0, true, 1.4f, 3f);
        Begin("Hub West", up, down, 0.7f);
        Shell(-23.5f, -12.5f, -1.7f, 1.7f, 0, 3, S(), new Door(1, 0, 3.4f, 0, 3, true), new Door(3, 0, 3.4f, 0, 3, true)); Twin(-18, 3, 0, true, 1.4f, 3f);
        Begin("Hub South", up, down, 0.7f);
        Shell(-1.7f, 1.7f, -23.5f, -12.5f, 0, 3, S(), new Door(0, 0, 3.4f, 0, 3, true), new Door(2, 0, 3.4f, 0, 3, true)); Twin(0, 3, -16, false, 1.2f, 2.8f); Panel(0, 3, -21, 1.2f, 1.2f, warm, 1.3f, 2.6f);
        Begin("Hub North", up, down, 0.7f);
        Shell(-1.5f, 1.5f, 20.5f, 23.5f, 0, 3, S(), new Door(0, 0, 3, 0, 3, true), new Door(2, 0, 3, 0, 3, true)); Panel(0, 3, 22, 0.8f, 0.8f, warm, 1.1f, 2.2f);
        Shell(-1.7f, 1.7f, 20.5f, 23.5f, Up, 7, S(), new Door(0, 0, 3.4f, Up, 7, true), new Door(2, 0, 3.4f, Up, 7, true)); Panel(0, 7, 22, 0.8f, 0.8f, warm, 1.1f, 2.4f);
        Begin("Hub Upper East", up, down, 0.7f);
        Shell(20.5f, 23.5f, -1.7f, 1.7f, Up, 7, S(), new Door(1, 0, 3.4f, Up, 7, true), new Door(3, 0, 3.4f, Up, 7, true));
        Begin("Hub Upper West", up, down, 0.7f);
        Shell(-23.5f, -20.5f, -1.7f, 1.7f, Up, 7, S(), new Door(1, 0, 3.4f, Up, 7, true), new Door(3, 0, 3.4f, Up, 7, true)); Twin(-22, 7, 0, true, 1f, 2.6f);
        // A crawl space from the canteen to the Cold Store
        Begin("Crawl Space", up, down, 0.7f);
        Skin vent = new Skin { wall = "metal", floor = "metal", ceiling = "metal", high = galv, ground = galv, ground2 = galv, roof = galv, frame = galv, skirt = galv * 0.8f, step = MoveSurface.Sound.Metal };
        Shell(12.5f, 29.75f, 15.25f, 16.75f, 0, 1.5f, vent, new Door(3, 16, 1.5f, 0, 1.5f, true), new Door(2, 29, 1.5f, 0, 1.5f));
        Shell(28.25f, 29.75f, 9.5f, 14.75f, 0, 1.5f, vent, new Door(0, 29, 1.5f, 0, 1.5f, true), new Door(2, 29, 1.5f, 0, 1.5f, true));
        kit.lamps.Add(new ShapeKit.Lamp { at = new Vector3(21, 1.2f, 16), colour = new Color(0.9f, 0.5f, 0.2f), reach = 1.6f }); kit.lamps.Add(new ShapeKit.Lamp { at = new Vector3(29, 1.2f, 13), colour = new Color(0.4f, 0.6f, 0.9f), reach = 1.6f });

        Begin("North Ways", up, down, 0.7f);
        Shell(14.5f, 17.5f, 35.3f, 38.7f, 0, 3, S(ochre), new Door(1, 37, 3.4f, 0, 3, true), new Door(3, 37, 3.4f, 0, 3, true)); Panel(16, 3, 37, 0.8f, 0.8f, warm, 1.2f, 2.2f);
        Shell(14.5f, 17.5f, 35.3f, 38.7f, Up, 7, S(ochre), new Door(1, 37, 3.4f, Up, 7, true), new Door(3, 37, 3.4f, Up, 7, true)); Panel(16, 7, 37, 0.8f, 0.8f, warm, 1.2f, 2.2f);
        Begin("Snow Way", up, down, 0.7f);
        Shell(36.3f, 39.7f, 9.5f, 25.5f, 0, 3, S(), new Door(0, 38, 3.4f, 0, 3, true), new Door(2, 38, 3.4f, 0, 3, true)); Twin(38, 3, 14, false, 1.5f, 3f); Twin(38, 3, 21, false, 1.5f, 3f);
        for (int i = 0; i < 9; i++) Patch("snow", new Vector3(kit.Rand(37f, 39f), 0.012f + i * 0.0006f, kit.Rand(13f, 25f)), kit.Rand(0.4f, 0.9f), snowWhite);
        Fairy(0.35f, new Vector3(36.4f, 2.9f, 12), new Vector3(39.6f, 2.9f, 17), new Vector3(36.4f, 2.9f, 22), new Vector3(39.6f, 2.9f, 25));

        Begin("West Way", up, down, 0.75f);
        Shell(-41.7f, -38.3f, 11.5f, 43.7f, 0, 3.4f, S(), new Door(2, -40, 3.4f, 0, 3.4f, true), new Door(1, 42, 3.4f, 0, 3.2f), new Door(3, 30, 3.4f, 0, 3.2f));
        Shell(-37.8f, -14.5f, 40.3f, 43.7f, 0, 3.2f, S(), new Door(3, 42, 3.4f, 0, 3.2f, true), new Door(1, 42, 3.4f, 0, 3.2f, true));
        foreach (float z in new[] { 16f, 24f, 32f, 40.5f }) Twin(-40, 3.4f, z, false, z == 24f ? 0f : 1.7f, 3.2f);
        foreach (float x in new[] { -32f, -25f, -18f }) Twin(x, 3.2f, 42, true, x == -25f ? 0.0f : 1.6f, 3.2f);
        RedLamp(new Vector3(-41.4f, 2.8f, 24), 1.6f, 3f);
        Duct("metal", rust, 0.16f, new Vector3(-41.45f, 2.7f, 12), new Vector3(-41.45f, 2.7f, 43.4f), new Vector3(-15f, 2.7f, 43.4f));
        Pallets(new Vector3(-39.2f, 0, 28), 6, 3); Crate(new Vector3(-28.6f, 0, 40.95f), 10, 1f);

        Begin("South West Way", up, down, 0.75f);
        Shell(-41.7f, -38.3f, -45.7f, -11.5f, 0, 3.4f, S(), new Door(0, -40, 3.4f, 0, 3.4f, true), new Door(1, -44, 3.4f, 0, 3.4f), new Door(3, -38, 3.4f, 0, 3.4f));
        Shell(-37.8f, -24.5f, -45.7f, -42.3f, 0, 3.4f, S(), new Door(3, -44, 3.4f, 0, 3.4f, true), new Door(1, -44, 3.4f, 0, 3.4f, true));
        foreach (float z in new[] { -16f, -24f, -32f, -42.5f }) Twin(-40, 3.4f, z, false, z == -32f ? 0f : 1.7f, 3.2f);
        Twin(-33, 3.4f, -44, true, 1.6f, 3.2f); Panel(-27, 3.4f, -44, 1.2f, 1.2f, warm, 1.3f, 2.8f);
        RedLamp(new Vector3(-38.6f, 2.8f, -32), 1.6f, 3f);
        Crate(new Vector3(-41f, 0, -20), 5, 1.2f); Pallets(new Vector3(-39.2f, 0, -36.5f), 12, 4);

        Begin("East Way", up, down, 0.75f);
        Shell(66.5f, 70, -37.7f, 8.2f, 0, 3.4f, S(), new Door(3, 0, 3.4f, 0, 3.2f, true), new Door(3, -36, 3.4f, 0, 3.4f), new Door(3, 6.5f, 2.6f, 0, 3f, true), new Door(3, -13, 2.6f, 0, 2.6f), new Door(1, -20, 3.4f, 0, 3.2f), new Door(1, 5.9f, 3.4f, 0, 3.2f));
        Shell(26.5f, 66, -37.7f, -34.3f, 0, 3.4f, S(), new Door(1, -36, 3.4f, 0, 3.4f, true), new Door(3, -36, 3.4f, 0, 3.4f, true), new Door(0, 34, 2.6f, 0, 2.6f), new Door(0, 57, 2.6f, 0, 2.6f));
        foreach (float z in new[] { 5f, -3f, -11f, -19f, -27f, -36f }) Twin(68.2f, 3.4f, z, false, z == -11f || z == 5f ? 0f : 1.7f, 3.2f);
        foreach (float x in new[] { 60f, 52f, 44f, 36f }) Twin(x, 3.4f, -36, true, x == 52f ? 0f : 1.7f, 3.2f);
        Panel(29, 3.4f, -36, 1.2f, 1.2f, warm, 1.3f, 2.8f);
        RedLamp(new Vector3(69.7f, 2.8f, -11), 1.6f, 3f); RedLamp(new Vector3(52f, 2.9f, -34.6f), 1.6f, 3f);
        Duct("metal", rust, 0.16f, new Vector3(69.75f, 2.7f, 7.6f), new Vector3(69.75f, 2.7f, -37.4f), new Vector3(27f, 2.7f, -37.4f));
        Crate(new Vector3(67.2f, 0, -16), 9, 1.2f); Pallets(new Vector3(69f, 0, -24), -8, 4); Crate(new Vector3(47f, 0, -35), 14, 1f); Pallets(new Vector3(39f, 0, -37f), 3, 3);
    }

    // ---- Where things go ----

    static readonly Vector3[] Spots =
    {
        // Pit, canteen
        new Vector3(8, 0, 6), new Vector3(-8, 0, -6.5f), new Vector3(-6.8f, 0, 14), new Vector3(3f, 0, 14.5f), new Vector3(-16, Up, 0), new Vector3(16, Up, 14), new Vector3(0, Up, -15.5f),
        // Cold Store
        new Vector3(30, 0, 0), new Vector3(40, 0, 3), new Vector3(48, 0, -2), new Vector3(56, 0, 3), new Vector3(63, 0, -2),
        // Snow Lounge
        new Vector3(27, 0, 40), new Vector3(35, 0, 35), new Vector3(38, 0, 45.5f), new Vector3(20.5f, Up, 43),
        // Chair Room
        new Vector3(8, 0, 34), new Vector3(-2, 0, 29.5f), new Vector3(4, 0, 45), new Vector3(-12.5f, Up, 32), new Vector3(12.5f, Up, 41),
        // Long Hall
        new Vector3(-30, 0, 0), new Vector3(-38, 0, 0), new Vector3(-47, 0, 6), new Vector3(-53, 0, 0), new Vector3(-40, 0, -8.5f),
        // Yellow Rooms
        new Vector3(0, 0, -28), new Vector3(-20, 0, -44), new Vector3(-13, 0, -50.5f), new Vector3(0, 0, -53), new Vector3(16, 0, -48.5f), new Vector3(16, 0, -37), new Vector3(23, 0, -48), new Vector3(-20, 0, -34.5f), new Vector3(7.5f, 0, -58.5f),
        // Tunnels
        new Vector3(-40, 0, 20), new Vector3(-40, 0, 36), new Vector3(-22, 0, 42), new Vector3(-40, 0, -28), new Vector3(68, 0, -8), new Vector3(68, 0, -30), new Vector3(56, 0, -36), new Vector3(33, 0, -36),
        // The Diggings
        new Vector3(45f, 0, -19f), new Vector3(58.5f, 0, -16f), new Vector3(33.6f, 0, -27f), new Vector3(28.8f, 0, -14f), new Vector3(50f, 0, -29.6f)
    };

    static readonly Vector3[] CoreSpots =
    {
        new Vector3(62.5f, 0.14f, 3.5f), new Vector3(47.5f, 0.14f, -4f), new Vector3(36.5f, 0.14f, 4f), // Cold Store
        new Vector3(41f, 0.14f, 46f), new Vector3(28.5f, 0.14f, 42f), new Vector3(20f, Up + 0.14f, 46f), // Snow Lounge
        new Vector3(8.5f, 0.14f, 28.5f), new Vector3(-5f, 0.14f, 48.5f), new Vector3(12.5f, Up + 0.14f, 48.4f), // Chair Room
        new Vector3(-53.8f, 0.14f, 9.2f), new Vector3(-46f, 0.14f, -8f), new Vector3(-33f, 0.14f, 5f), // Long Hall
        new Vector3(-22f, 0.14f, -29.5f), new Vector3(-16f, 0.14f, -57f), new Vector3(12.5f, 0.14f, -53.5f), new Vector3(16.5f, 0.14f, -31f), new Vector3(0f, 0.14f, -50f), // Yellow Rooms
        new Vector3(16f, Up + 0.14f, 17f), new Vector3(-10.8f, 0.14f, 18.8f), // round the Pit
        new Vector3(33f, 0.2f, -28.4f), new Vector3(56.6f, 0.2f, -16.6f), new Vector3(51.4f, 0.2f, -18.2f) // The Diggings
    };

    // Every place has to be reachable on foot, or workers and the computer monster would get stuck.
    static string CheckSpots(Hunt hunt)
    {
        var map = UnityEngine.AI.NavMesh.AddNavMeshData(hunt.ground);
        string bad = "";
        var path = new UnityEngine.AI.NavMeshPath();
        UnityEngine.AI.NavMesh.SamplePosition(new Vector3(0, 0, -7), out UnityEngine.AI.NavMeshHit start, 2f, -1);
        foreach (Vector3 spot in Spots.Concat(OuterSpots).Concat(CoreSpots).Concat(OuterCores))
        {
            if (!UnityEngine.AI.NavMesh.SamplePosition(spot, out UnityEngine.AI.NavMeshHit hit, 0.7f, -1)) { bad += " no floor at " + spot; continue; }
            UnityEngine.AI.NavMesh.CalculatePath(start.position, hit.position, -1, path);
            if (path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) bad += " no way to " + spot;
        }
        // And from anywhere to anywhere: on a big map a long search can give up halfway
        Vector3[] all = Spots.Concat(OuterSpots).ToArray();
        int half = 0;
        for (int i = 0; i < 400; i++)
        {
            UnityEngine.AI.NavMesh.SamplePosition(all[Random.Range(0, all.Length)], out UnityEngine.AI.NavMeshHit from, 1f, -1);
            UnityEngine.AI.NavMesh.SamplePosition(all[Random.Range(0, all.Length)], out UnityEngine.AI.NavMeshHit to, 1f, -1);
            if (!UnityEngine.AI.NavMesh.CalculatePath(from.position, to.position, -1, path) || path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) half++;
        }
        if (half > 0) bad += " " + half + " of 400 journeys not found";
        map.Remove();
        if (bad != "") Debug.LogWarning("Big map:" + bad);
        return (bad == "" ? "every spot reachable" : "PROBLEMS:" + bad) + "; ";
    }

    static float Gap(Bounds a, Bounds b)
    {
        Vector3 d = Vector3.Max(Vector3.zero, Vector3.Max(a.min - b.max, b.min - a.max));
        return d.magnitude;
    }

    // Tries lots of straight lines between every two places. If any gets through, they can see each other.
    static string Seen()
    {
        Physics.SyncTransforms();
        var weak = Object.FindObjectsByType<WeakWall>().Select(w => w.GetComponent<Collider>()).ToArray();
        foreach (Collider c in weak) c.enabled = false; // they can be smashed
        var random = new System.Random(4);
        Vector3 In(Bounds b)
        {
            for (int i = 0; ; i++)
            {
                Vector3 p = new Vector3(Mathf.Lerp(b.min.x, b.max.x, (float)random.NextDouble()), Mathf.Lerp(b.min.y + 0.55f, b.max.y - 0.55f, (float)random.NextDouble()), Mathf.Lerp(b.min.z, b.max.z, (float)random.NextDouble()));
                if (i > 50 || !Physics.CheckSphere(p, 0.08f, 1, QueryTriggerInteraction.Ignore)) return p; // not inside a wall
            }
        }
        int n = zones.Count;
        var sees = new bool[n, n];
        for (int a = 0; a < n; a++)
            for (int b = a; b < n; b++)
            {
                bool far = !zones[a].boxes.Any(x => zones[b].boxes.Any(y => Gap(x, y) < 80f)); // lost in the fog
                bool seen = !far && (a == b || zones[a].boxes.Any(x => zones[b].boxes.Any(y => x.Intersects(y))));
                for (int i = 0; i < 20000 && !seen && !far; i++)
                {
                    Vector3 from = In(zones[a].boxes[random.Next(zones[a].boxes.Count)]), to = In(zones[b].boxes[random.Next(zones[b].boxes.Count)]);
                    seen = !Physics.Linecast(from, to, 1, QueryTriggerInteraction.Ignore) && !Physics.Linecast(to, from, 1, QueryTriggerInteraction.Ignore);
                }
                sees[a, b] = sees[b, a] = seen;
            }
        foreach (Collider c in weak) c.enabled = true;
        var sight = new GameObject("Sight").AddComponent<Sight>();
        sight.eye = Object.FindAnyObjectByType<MonsterPicker>().body.head;
        Transform room = GameObject.Find("Room").transform;
        sight.parts = zones.Select((z, i) => new Sight.Part
        {
            name = z.name, boxes = z.boxes.ToArray(), sees = Enumerable.Range(0, n).Where(k => sees[i, k]).ToArray(),
            shown = room.Find(z.name).GetComponentsInChildren<Renderer>(true)
        }).ToArray();
        return "seen at once: " + string.Join(", ", zones.Select((z, i) => z.name + " " + Enumerable.Range(0, n).Where(k => sees[i, k]).Sum(k => zones[k].kit.Corners) / 1000 + "k")) + "; ";
    }

    // The air changes colour from place to place
    static void Moods()
    {
        var mood = new GameObject("Mood").AddComponent<Mood>();
        mood.sun = GameObject.Find("Daylight For People").GetComponent<Light>();
        mood.view = Object.FindAnyObjectByType<MonsterPicker>().body.head.GetComponent<Camera>();
        Mood.Area A(string name, float x0, float x1, float z0, float z1, string fog, float near, float far, string light, float sun) => new Mood.Area
        {
            name = name, low = new Vector2(x0, z0), high = new Vector2(x1, z1), fog = ShapeKit.Hex(fog).gamma, near = near, far = far, light = ShapeKit.Hex(light).gamma, sun = sun
        };
        mood.areas = new[]
        {
            A("The Pit", -20.3f, 20.3f, -20.3f, 20.3f, "#2A323C", 8, 62, "#8C9BB0", 0.75f),
            A("Cold Store", 23.8f, 66.3f, -9.3f, 9.3f, "#5C7896", 8, 62, "#A6BCD6", 0.8f),
            A("Snow Lounge", 17.8f, 44.3f, 25.8f, 48.3f, "#C9BF72", 10, 80, "#E8DFA0", 0.95f),
            A("Chair Room", -14.3f, 14.3f, 23.8f, 50.3f, "#6E5220", 10, 62, "#C9A865", 0.75f),
            A("Long Hall", -56.3f, -23.8f, -11.3f, 11.3f, "#34414B", 8, 58, "#8FA3B2", 0.75f),
            A("Yellow Rooms", -24.3f, 26.3f, -62.3f, -23.8f, "#A08F42", 6, 48, "#D8C878", 0.8f),
            A("The Garden", -22.3f, 22.3f, 56.2f, 100.8f, "#3C5A48", 8, 66, "#A9CDB0", 0.8f),
            A("Night Street", 75.7f, 122.3f, -0.3f, 54.3f, "#10162E", 8, 70, "#6B7AB0", 0.6f),
            A("The Offices", 75.7f, 118.3f, -46.3f, -5.7f, "#5F6A70", 7, 56, "#B4BFC0", 0.75f),
            A("Car Park", -34.3f, 46.3f, -120.3f, -67.7f, "#15191E", 5, 46, "#707C88", 0.55f),
            A("The Baths", -88.3f, -49.7f, -76.3f, -33.7f, "#5FA39C", 7, 62, "#B5DDD6", 0.85f),
            A("Freight Hall", -112.3f, -63.7f, -26.3f, 12.3f, "#2C343B", 8, 64, "#94A2AE", 0.7f),
            A("Boiler Works", -82.3f, -47.7f, 17.7f, 70.3f, "#3E2219", 7, 60, "#D09A7E", 0.75f),
            A("The Diggings", 25.8f, 66.2f, -34.1f, -9.4f, "#17110B", 4, 34, "#B89C78", 0.55f)
        };
        mood.between = A("Tunnels", 0, 0, 0, 0, "#24282C", 5, 44, "#8E959A", 0.65f);

        // Snow that falls indoors, and dust in the Pit's daylight
        Drift("Snow", new Vector3(32, 8.6f, 37), new Vector3(23, 0.2f, 21), 260, 42f, 7f, new Color(1f, 1f, 1f, 0.85f), 0.03f, 0.075f, -1.15f);
        Drift("Dust", new Vector3(0, 5, 0), new Vector3(20, 8, 20), 110, 8f, 14f, new Color(0.8f, 0.9f, 1f, 0.45f), 0.015f, 0.045f, 0f);
    }

    static void Drift(string name, Vector3 at, Vector3 size, int most, float perSecond, float life, Color c, float small, float large, float fall)
    {
        var flakes = new GameObject(name).AddComponent<ParticleSystem>();
        flakes.transform.position = at;
        var main = flakes.main;
        main.startLifetime = life;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(small, large);
        main.startColor = c;
        main.maxParticles = most;
        main.prewarm = true;
        main.cullingMode = ParticleSystemCullingMode.Pause;
        var emission = flakes.emission;
        emission.rateOverTime = perSecond;
        var shape = flakes.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = size;
        var speed = flakes.velocityOverLifetime;
        speed.enabled = fall != 0f;
        speed.space = ParticleSystemSimulationSpace.World;
        speed.x = speed.z = new ParticleSystem.MinMaxCurve(0f);
        speed.y = new ParticleSystem.MinMaxCurve(fall);
        var drift = flakes.noise;
        drift.enabled = true;
        drift.strength = 0.18f;
        drift.frequency = 0.3f;
        var fade = flakes.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) });
        fade.color = g;
        flakes.GetComponent<ParticleSystemRenderer>().sharedMaterial = GlowMaterial("Air", 0f);
    }
}
