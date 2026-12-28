using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Builds the Staff Floor: a round hall around a lift shaft, where giant roots have grown down from the surface.
/// Running it again rebuilds it from scratch, so change this file and never the scene.
/// </summary>
public static partial class StaffFloorBuilder
{
    public const string ScenePath = "Assets/Scenes/StaffFloor.unity";
    const string Folder = "Assets/Materials/Staff Floor";
    const float R = 20f, Hole = 4.6f, Roof = 7.5f, Top = 27f, Deck = 3.4f, DeckIn = 14.6f;
    const int Sides = 16;
    const float Deck2 = 2.75f; // the lift deck, small enough to pass between the roots in the shaft

    // One set of colours for the whole place
    static readonly Color cream = ShapeKit.Hex("#D9CDB0"), teal = ShapeKit.Hex("#2F6F73"), mustard = ShapeKit.Hex("#E0A030"), tile = ShapeKit.Hex("#A89C86"),
        tileDark = ShapeKit.Hex("#6F7F7C"), concrete = ShapeKit.Hex("#8E8C86"), roof = ShapeKit.Hex("#6E7478"), root = ShapeKit.Hex("#80604A"), moss = ShapeKit.Hex("#6E9440"),
        leaf = ShapeKit.Hex("#5C9A46"), coral = ShapeKit.Hex("#DD6A4E"), ivory = ShapeKit.Hex("#EFE3C8"), steel = ShapeKit.Hex("#5C666E"), rust = ShapeKit.Hex("#A5532F"),
        crate = ShapeKit.Hex("#B98548"), bulb = ShapeKit.Hex("#FFDFA0"), sky = ShapeKit.Hex("#DDF3FF"), haze = ShapeKit.Hex("#5F7F80");

    static ShapeKit kit;
    static float shaftFrom = Roof; // where the shaft starts: the ceiling of the room under it
    static string walkingPath = "Assets/Levels/Staff Floor Walking.asset";
    static Bounds walkingBounds = new Bounds(new Vector3(0, 3f, 0), new Vector3(44, 7.4f, 40));
    static Lift lift;

    [MenuItem("VR Game/Rebuild Staff Floor")]
    public static void Build()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildNow();
    }

    static Quaternion Turn(float side) => Quaternion.Euler(0, side * 360f / Sides, 0);
    static Vector3 Out(float side, float r, float y, float across = 0f) => Turn(side) * new Vector3(across, y, r);
    static float Width(float r) => 2f * r * Mathf.Tan(Mathf.PI / Sides);
    static Vector3 Corner(float side, float r) => Out(side + 0.5f, r / Mathf.Cos(Mathf.PI / Sides), 0f);

    public static void BuildNow()
    {
        shaftFrom = Roof;
        walkingPath = "Assets/Levels/Staff Floor Walking.asset";
        walkingBounds = new Bounds(new Vector3(0, 3f, 0), new Vector3(44, 7.4f, 40));
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        foreach (string folder in new[] { "Assets/Levels", Folder })
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(folder).Replace('\\', '/'), System.IO.Path.GetFileName(folder));
        Random.InitState(5);
        GymBuilder.weakWalls = 0;
        var room = new GameObject("Room");
        room.AddComponent<Place>().radius = 18.6f;
        kit = new ShapeKit(room.transform);

        Shell();
        ShapeKit deck = LiftDeck();
        Shaft();
        Balcony();
        Roots();
        Storeroom();
        Climbing();
        Furniture();
        Plants();
        Lamps();
        LiftSockets();
        WaitingRoom();

        kit.Bake(new Vector3(0, Top - 0.3f, 0), Hole - 0.4f, new Color(4.4f, 4.5f, 4.0f), new Color(0.15f, 0.20f, 0.25f), new Color(0.13f, 0.12f, 0.12f));
        kit.Place("Assets/Levels/Staff Floor.asset", Surface);
        deck.lamps.AddRange(kit.lamps);
        deck.Bake(new Vector3(0, Top - 0.3f, 0), Hole - 0.4f, new Color(4.4f, 4.5f, 4.0f), new Color(0.15f, 0.20f, 0.25f), new Color(0.13f, 0.12f, 0.12f));
        deck.Place("Assets/Levels/Lift.asset", Surface);
        foreach (Transform part in lift.GetComponentsInChildren<Transform>(true)) part.gameObject.isStatic = false; // it moves
        Debug.Log("Staff Floor corners: " + kit.Corners);

        Air(room.transform);
        Scenery();
        HuntParts();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        kit = null;
    }

    // ---- The building ----

    static void Shell()
    {
        // Floor: rings of tiles around the lift
        float[] rings = { 4.6f, 6f, 7.4f, 8.8f, 10.2f, 11.6f, 13f, 14.4f, 15.8f, 17.2f, 18.6f, 20.6f };
        const int around = 48;
        kit.cell = 0.42f; // small cells here, so shadows on the floor are crisp
        for (int r = 0; r + 1 < rings.Length; r++)
            for (int s = 0; s < around; s++)
            {
                float a = s * (float)Sides / around - 0.5f, b = a + (float)Sides / around;
                Vector3 P(float side, float radius) => Out(side, radius, 0f);
                Color c = (r + s) % 2 == 0 ? tile : Color.Lerp(tile, tileDark, 0.45f);
                if (r == 4) c = teal;
                kit.Quad("tile", P(a, rings[r]), P(b, rings[r]), P(b, rings[r + 1]), P(a, rings[r + 1]), Vector3.up, kit.Vary(c, 0.09f));
            }
        kit.cell = 0.8f;
        Slab("Floor", new Vector3(0, -0.5f, 0), new Vector3(46, 1, 46));

        // The ring round the lift, with a striped edge, and the dark pit under the deck
        for (int s = 0; s < Sides * 2; s++)
        {
            float a = s * 0.5f - 0.25f, b = a + 0.5f;
            kit.Quad("metal", Out(a, 4.1f, 0.0f), Out(b, 4.1f, 0f), Out(b, 4.62f, 0f), Out(a, 4.62f, 0f), Vector3.up, s % 2 == 0 ? mustard : steel * 0.5f);
            kit.Quad("metal", Out(a, Deck2, 0f), Out(b, Deck2, 0f), Out(b, 4.1f, 0f), Out(a, 4.1f, 0f), Vector3.up, kit.Vary(steel, 0.08f));
            kit.Triangle("metal", Vector3.zero, Out(a, Deck2, 0f), Out(b, Deck2, 0f), Vector3.up, steel * 0.12f);
        }

        for (int s = 0; s < Sides; s++)
        {
            float w = Width(R);
            if (s == 8)
            {
                // The mirror window
                foreach (float side in new[] { -1f, 1f }) Wall(s, side * (w / 4f + 1f), w / 2f - 2f, 0f, Roof);
                Wall(s, 0, 4f, 3f, Roof);
                foreach (float side in new[] { -1f, 1f }) kit.Box("metal", Out(s, R - 0.05f, 1.5f, side * 2.05f), Turn(s), new Vector3(0.2f, 3.2f, 0.3f), mustard, false);
                kit.Box("metal", Out(s, R - 0.05f, 3.05f), Turn(s), new Vector3(4.3f, 0.2f, 0.3f), mustard, false);
                Slab("Mirror Glass", Out(s, R + 0.5f, 1.5f), new Vector3(4, 3, 1));
                kit.Box("tile", new Vector3(0, -0.5f, -28), Quaternion.identity, new Vector3(18, 1, 14), tileDark, false);
                kit.Box("wall", new Vector3(0, 3, -34), Quaternion.identity, new Vector3(18, 8, 0.4f), teal, false);
                foreach (float side in new[] { -9f, 9f }) kit.Box("wall", new Vector3(side, 3, -28), Quaternion.identity, new Vector3(0.4f, 8, 13), teal, false);
                kit.Box("wall", new Vector3(0, 6.5f, -28), Quaternion.identity, new Vector3(18, 0.4f, 13), roof, false);
                kit.lamps.Add(new ShapeKit.Lamp { at = new Vector3(0, 4.6f, -25), colour = new Color(1.6f, 1.4f, 1.1f), reach = 4f });
                continue;
            }
            Wall(s, 0, w, 0f, Roof);
        }

        // Ceiling: one wedge for each side, with a beam under every join
        for (int s = 0; s < Sides; s++)
        {
            Vector3[] wedge = { Corner(s - 1, Hole), Corner(s - 1, R + 1f), Corner(s, R + 1f), Corner(s, Hole) };
            GameObject slab = kit.Slab("wall", wedge, Roof, Roof + 0.8f, roof, kit.Vary(roof, 0.05f));
            ShapeKit.Feel(slab, MoveSurface.Sound.Stone);
            kit.Box("metal", Out(s + 0.5f, (R + Hole) * 0.5f + 0.3f, Roof - 0.16f), Turn(s + 0.5f), new Vector3(0.34f, 0.36f, R - Hole - 0.4f), kit.Vary(steel, 0.1f), true, 0.05f);
        }
    }

    static void Wall(float side, float across, float width, float from, float to)
    {
        float middle = (from + to) * 0.5f;
        Slab("Wall", Out(side, R + 0.5f, middle, across), new Vector3(width, to - from, 1f), Turn(side));
        void Band(float y0, float y1, Color c, float thick)
        {
            y0 = Mathf.Max(y0, from);
            if (y1 - y0 < 0.02f) return;
            kit.Box("wall", Out(side, R + 0.25f - thick * 0.5f, (y0 + y1) * 0.5f, across), Turn(side), new Vector3(width, y1 - y0, 0.5f + thick), c, false, 0.03f);
        }
        Band(0f, 0.22f, steel, 0.16f);
        Band(0.22f, 1.5f, kit.Vary(teal, 0.07f), 0.06f);
        Band(1.5f, 1.66f, mustard, 0.1f);
        Band(1.66f, to, kit.Vary(cream, 0.05f), 0f);
    }

    static void Shaft()
    {
        float w = Width(Hole);
        for (int s = 0; s < Sides; s++)
        {
            Slab("Shaft Wall", Out(s, Hole + 0.5f, (shaftFrom + Top) * 0.5f), new Vector3(w + 0.2f, Top - shaftFrom, 1f), Turn(s));
            for (int y = 0; y < 5; y++)
            {
                float tall = (Top - shaftFrom) / 5f;
                kit.Box("wall", Out(s, Hole + 0.2f, shaftFrom + tall * (y + 0.5f)), Turn(s), new Vector3(w, tall, 0.4f), kit.Vary(Color.Lerp(concrete, moss, y * 0.09f), 0.1f), false, 0.05f);
            }
            // Striped lip where the shaft meets the ceiling
            kit.Box("metal", Out(s, Hole - 0.02f, shaftFrom + 0.1f), Turn(s), new Vector3(w * 0.98f, 0.5f, 0.12f), s % 2 == 0 ? mustard : steel * 0.6f, false, 0.03f);
            kit.Quad("glow", new Vector3(0, Top, 0), Out(s - 0.5f, Hole + 0.3f, Top), Out(s, Hole + 0.3f, Top), Out(s + 0.5f, Hole + 0.3f, Top), Vector3.down, ShapeKit.Glow(sky));
        }
        Slab("Shaft Lid", new Vector3(0, Top + 0.5f, 0), new Vector3(12, 1, 12));

        // The old lift, stuck at an angle: something to climb to
        Quaternion tilt = Quaternion.Euler(7, 25, -6);
        Vector3 at = new Vector3(0.9f, 14f, 0.6f);
        void Part(Vector3 p, Vector3 size, Color c) => ShapeKit.Feel(kit.Box("metal", at + tilt * p, tilt, size, c), MoveSurface.Sound.Metal, true);
        Part(new Vector3(0, 0, 0), new Vector3(3, 0.25f, 3), mustard);
        Part(new Vector3(0, 2.6f, 0), new Vector3(3, 0.2f, 3), rust);
        foreach (float x in new[] { -1.4f, 1.4f })
            foreach (float z in new[] { -1.4f, 1.4f }) Part(new Vector3(x, 1.3f, z), new Vector3(0.16f, 2.5f, 0.16f), steel);
        Part(new Vector3(-1.42f, 0.7f, 0), new Vector3(0.08f, 1.1f, 2.7f), Color.Lerp(mustard, rust, 0.4f));
        for (int i = 0; i < 4; i++)
            kit.Tube("metal", new[] { at + tilt * new Vector3(i % 2 * 0.5f - 0.25f, 2.7f, i / 2 * 0.5f - 0.25f), new Vector3(i % 2 * 0.4f - 0.2f, Top, i / 2 * 0.4f - 0.2f) }, new[] { 0.035f, 0.035f }, 5, steel * 0.6f, 0f, MoveSurface.Sound.Metal, true);
    }

    static void Balcony()
    {
        for (int i = -3; i <= 3; i++)
        {
            Vector3[] deck = { Corner(i - 1, DeckIn), Corner(i - 1, R + 0.4f), Corner(i, R + 0.4f), Corner(i, DeckIn) };
            ShapeKit.Feel(kit.Slab("wood", deck, Deck - 0.3f, Deck, kit.Vary(crate * 0.8f, 0.08f), steel * 0.7f), MoveSurface.Sound.Wood);
            float w = Width(DeckIn);
            Quaternion turn = Turn(i);
            kit.Box("metal", Out(i, DeckIn - 0.05f, Deck - 0.15f), turn, new Vector3(w, 0.42f, 0.14f), mustard, false);
            if (i == 0) continue; // a gap in the railing to jump from
            ShapeKit.Feel(kit.Box("metal", Out(i, DeckIn + 0.1f, Deck + 0.8f), turn, new Vector3(w, 0.1f, 0.1f), steel, true, 0.03f), MoveSurface.Sound.Metal, true);
            for (int p = -2; p <= 2; p++)
                kit.Box("metal", Out(i, DeckIn + 0.1f, Deck + 0.4f, p * w * 0.23f), turn, new Vector3(0.06f, 0.8f, 0.06f), steel, true, 0.015f);
        }
        for (int i = -4; i <= 3; i++)
        {
            Vector3 at = Corner(i, DeckIn + 0.35f);
            ShapeKit.Feel(kit.Spin("wall", at, Quaternion.identity, new[] { new Vector2(0.42f, 0), new Vector2(0.42f, 0.35f), new Vector2(0.28f, 0.5f), new Vector2(0.28f, Deck - 0.7f), new Vector2(0.45f, Deck - 0.3f) }, 8, k => k == 0 ? teal : cream), MoveSurface.Sound.Stone);
        }
        // A ramp up at one end
        Vector3 foot = Out(4.9f, 17f, 0f), head = Out(3.55f, 17.2f, Deck);
        Vector3 along = head - foot;
        ShapeKit.Feel(kit.Box("metal", (foot + head) * 0.5f - Vector3.up * 0.1f, Quaternion.LookRotation(along), new Vector3(2f, 0.2f, along.magnitude + 0.3f), steel), MoveSurface.Sound.Metal);
        for (int i = 1; i < 9; i++)
            kit.Box("metal", Vector3.Lerp(foot, head, i / 9f) + Vector3.up * 0.02f, Quaternion.LookRotation(along), new Vector3(1.8f, 0.06f, 0.1f), mustard, false, 0.02f);
    }

    // ---- Things to climb ----

    static void Roots()
    {
        float[] lands = { 38f, 97f, 142f, 231f, 303f };
        float[] thick = { 0.62f, 0.5f, 0.55f, 0.6f, 0.48f };
        for (int i = 0; i < lands.Length; i++)
        {
            Vector3 P(float turnBack, float r, float y) => Quaternion.Euler(0, lands[i] - turnBack, 0) * new Vector3(0, y, r);
            float t = thick[i];
            kit.Tube("bark", new[] { P(95, 3.7f, Top + 1), P(75, 3.8f, 21), P(48, 3.7f, 15), P(24, 3.6f, 10.5f), P(10, 4.0f + i * 0.05f, 7f), P(2, 6.4f, 4.6f), P(-5, 9f, 2.5f), P(0, 11.4f, 0.5f), P(4, 13.4f, -0.9f) },
                new[] { t * 0.8f, t * 0.85f, t * 0.9f, t * 0.95f, t, t * 0.95f, t * 0.85f, t * 0.75f, t * 0.4f }, 8, root, 0.14f, MoveSurface.Sound.Wood, true);
            // Side roots where it meets the floor
            for (int k = -1; k <= 1; k += 2)
                kit.Tube("bark", new[] { P(0, 9.9f, 1.55f), P(k * 8f, 10.9f, 0.6f), P(k * 15f, 12.2f, -0.25f) }, new[] { t * 0.45f, t * 0.36f, t * 0.14f }, 6, root * 0.9f, 0.16f, MoveSurface.Sound.Wood, true, 4);
        }
        // Roots that run between the others and the balcony, as high paths
        kit.Tube("bark", new[] { Out(1.7f, 6.3f, 4.6f), Out(1.9f, 10f, 5.2f), Out(2.2f, 14f, 4.7f), Out(2.45f, 18f, 5.2f), Out(2.5f, 20.6f, 5.6f) }, new[] { 0.3f, 0.27f, 0.25f, 0.24f, 0.2f }, 7, root, 0.14f, MoveSurface.Sound.Wood, true);
        kit.Tube("bark", new[] { Out(13.4f, 6.2f, 4.7f), Out(14.4f, 9.5f, 5.3f), Out(14.8f, 14f, 4.6f), Out(14.7f, 20.6f, 5.4f) }, new[] { 0.3f, 0.27f, 0.24f, 0.2f }, 7, root, 0.14f, MoveSurface.Sound.Wood, true);
        kit.Tube("bark", new[] { Out(10.2f, 6.4f, 4.5f), Out(11.2f, 10f, 4.3f), Out(12.2f, 14f, 4.9f), Out(12.6f, 20.6f, 5.8f) }, new[] { 0.28f, 0.26f, 0.24f, 0.2f }, 7, root, 0.14f, MoveSurface.Sound.Wood, true);
        kit.Tube("bark", new[] { Out(6.3f, 6.4f, 4.6f), Out(5.6f, 10f, 5.4f), Out(5.2f, 15f, 5.1f), Out(5f, 20.6f, 5.7f) }, new[] { 0.28f, 0.26f, 0.24f, 0.2f }, 7, root, 0.14f, MoveSurface.Sound.Wood, true);
    }

    static void Climbing()
    {
        // Two tall cabinets close together: push off both sides to climb up
        foreach (float across in new[] { -0.95f, 0.95f })
        {
            Color c = across < 0 ? coral : teal;
            ShapeKit.Feel(kit.Box("metal", Out(6, 18.2f, 2.3f, across), Turn(6), new Vector3(0.7f, 4.6f, 2.4f), c, true, 0.08f), MoveSurface.Sound.Metal);
            for (int y = 0; y < 4; y++) kit.Box("metal", Out(6, 16.96f, 0.8f + y * 1.05f, across), Turn(6), new Vector3(0.5f, 0.75f, 0.06f), kit.Vary(Color.Lerp(c, ivory, 0.35f), 0.1f), false, 0.02f);
        }
        // Grip pipes on the wall, up to a ledge under the ceiling
        for (int i = 0; i < 9; i++)
            ShapeKit.Feel(kit.Box("metal", Out(7, R - 0.32f, 0.9f + i * 0.55f, (i % 2 - 0.5f) * 1.0f), Turn(7), new Vector3(0.62f, 0.13f, 0.16f), mustard, true, 0.04f), MoveSurface.Sound.Metal, true);
        ShapeKit.Feel(kit.Box("wood", Out(6.6f, 18.8f, 5.6f), Turn(6.6f), new Vector3(5f, 0.2f, 1.9f), crate), MoveSurface.Sound.Wood);

        // A fallen slab with water running down it
        Quaternion lean = Turn(10.2f) * Quaternion.Euler(-24, 0, 0);
        GameObject wet = kit.Box("tile", Out(10.2f, 16.2f, 1.35f), lean, new Vector3(3.2f, 0.4f, 6.6f), Color.Lerp(teal, sky, 0.25f), true, 0.08f);
        ShapeKit.Feel(wet, MoveSurface.Sound.Stone, false, 1f, 0.7f);

        // Crates, stacked as steps to the balcony's other end
        void Crate(float side, float r, float y, float size, float turn, Color c)
        {
            Vector3 at = Out(side, r, y + size * 0.5f);
            Quaternion q = Turn(side) * Quaternion.Euler(0, turn, 0);
            ShapeKit.Feel(kit.Box("wood", at, q, Vector3.one * size, c, true, 0.05f), MoveSurface.Sound.Wood);
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Box("wood", at + q * new Vector3(0, s * size * 0.41f, 0), q, new Vector3(size * 1.04f, size * 0.13f, size * 1.04f), c * 0.75f, false, 0.02f);
                foreach (float x in new[] { -0.45f, 0.45f }) kit.Box("wood", at + q * new Vector3(x * size, 0, s * size * 0.45f), q, new Vector3(size * 0.14f, size * 0.7f, size * 0.14f), c * 0.75f, false, 0.02f);
            }
        }
        Crate(12.35f, 14.2f, 0, 1.0f, 12, crate); Crate(12.65f, 16.2f, 0, 1.5f, -8, kit.Vary(crate, 0.1f)); Crate(12.65f, 16.2f, 1.5f, 0.9f, 20, coral);
        Crate(2.9f, 11.8f, 0, 1.2f, 25, crate); Crate(3.25f, 12.6f, 0, 0.8f, -15, teal);
        Crate(15.2f, 11.6f, 0, 1.1f, 8, crate); Crate(9f, 17.4f, 0, 1.1f, 30, crate); Crate(9.25f, 18.3f, 0, 0.8f, 4, mustard);
    }

    // A storeroom with weak walls that Tonne can smash. The walls line up with the world, because broken blocks do too.
    static void Storeroom()
    {
        void Solid(Vector3 at, Vector3 size, Color c) => ShapeKit.Feel(kit.Box("wall", at, Quaternion.identity, size, c, true, 0.05f), MoveSurface.Sound.Stone);
        Solid(new Vector3(-16.6f, 1.3f, 2.4f), new Vector3(5.4f, 2.6f, 0.3f), cream);
        Solid(new Vector3(-17.7f, 1.3f, -2.4f), new Vector3(3.2f, 2.6f, 0.3f), cream);
        Solid(new Vector3(-13.9f, 1.3f, 1.95f), new Vector3(0.35f, 2.6f, 1.2f), teal);
        Solid(new Vector3(-13.9f, 1.3f, -2.2f), new Vector3(0.35f, 2.6f, 0.7f), teal);
        ShapeKit.Feel(kit.Box("wood", new Vector3(-16.7f, 2.72f, 0), Quaternion.identity, new Vector3(6.2f, 0.24f, 5.4f), crate * 0.8f), MoveSurface.Sound.Wood);
        Material weak = GymBuilder.Mat("Brick", new Color(0.80f, 0.42f, 0.30f));
        weak.SetTexture("_BaseMap", Bricks());
        GymBuilder.Weak(new Vector3(-13.9f, 1.3f, 0.0f), new Vector3(0.3f, 2.6f, 2.7f), weak);
        // The doorway is the gap on the south side
        for (int i = 0; i < 3; i++)
            kit.Box("metal", new Vector3(-18.6f, 0.5f + i * 0.75f, 0), Quaternion.identity, new Vector3(0.9f, 0.08f, 3.8f), steel, i < 2, 0.02f);
        for (int i = 0; i < 7; i++)
            kit.Box("wood", new Vector3(-18.6f, 0.72f + i % 2 * 0.75f, -1.6f + i * 0.5f), Quaternion.Euler(0, i * 23, 0), Vector3.one * kit.Rand(0.26f, 0.36f), i % 3 == 0 ? coral : i % 3 == 1 ? mustard : teal, false, 0.03f);
    }

    // ---- Dressing ----

    static void Furniture()
    {
        // Lockers near the start
        for (int i = 0; i < 5; i++)
        {
            Color c = i == 3 ? coral : kit.Vary(teal, 0.1f);
            if (i == 0) Slab("Lockers", Out(9.6f, 19.4f, 0.95f), new Vector3(3.1f, 1.9f, 0.8f), Turn(9.6f));
            Vector3 L(float y, float forward) => Out(9.6f, 19.4f - forward, y, (i - 2) * 0.62f);
            kit.Box("metal", L(0.95f, 0f), Turn(9.6f), new Vector3(0.6f, 1.9f, 0.8f), c, false, 0.03f);
            kit.Box("metal", L(0.95f, 0.41f), Turn(9.6f), new Vector3(0.5f, 1.74f, 0.04f), Color.Lerp(c, ivory, 0.18f), false, 0.015f);
            for (int v = 0; v < 3; v++) kit.Box("metal", L(1.55f + v * 0.08f, 0.44f), Turn(9.6f), new Vector3(0.3f, 0.025f, 0.02f), steel * 0.4f, false, 0.005f);
            kit.Box("metal", L(0.95f, 0.45f) + Turn(9.6f) * new Vector3(0.17f, 0, 0), Turn(9.6f), new Vector3(0.04f, 0.16f, 0.05f), mustard, false, 0.01f);
        }
        // Benches
        foreach (float s in new[] { 14.9f, 0.5f })
        {
            ShapeKit.Feel(kit.Box("wood", Out(s, 8.9f, 0.42f), Turn(s), new Vector3(2.2f, 0.12f, 0.6f), crate), MoveSurface.Sound.Wood);
            foreach (float x in new[] { -0.85f, 0.85f }) kit.Box("metal", Out(s, 8.9f, 0.18f, x), Turn(s), new Vector3(0.14f, 0.36f, 0.5f), steel);
        }
        // Cable drums
        foreach (Vector3 at in new[] { Out(5.2f, 11.5f, 0), Out(11.2f, 12.4f, 0) })
        {
            GameObject drum = kit.Spin("wood", at, Quaternion.identity, new[] { new Vector2(0.01f, 0), new Vector2(0.75f, 0), new Vector2(0.75f, 0.12f), new Vector2(0.42f, 0.13f), new Vector2(0.42f, 0.72f), new Vector2(0.75f, 0.73f), new Vector2(0.75f, 0.85f), new Vector2(0.01f, 0.85f) }, 12, k => k == 3 ? coral : kit.Vary(crate, 0.08f));
            ShapeKit.Feel(drum, MoveSurface.Sound.Wood);
        }
        // Pipes round the top of the walls
        for (int s = 0; s < Sides; s++)
        {
            Vector3 a = Corner(s - 1, R - 0.35f), b = Corner(s, R - 0.35f);
            for (int p = 0; p < 2; p++)
                kit.Tube("metal", new[] { a + Vector3.up * (6.5f + p * 0.42f), b + Vector3.up * (6.5f + p * 0.42f) }, new[] { 0.16f - p * 0.05f, 0.16f - p * 0.05f }, 7, p == 0 ? rust : teal, 0f, MoveSurface.Sound.Metal, true, 1);
            kit.Box("metal", (a + b) * 0.5f + Vector3.up * 6.7f, Turn(s), new Vector3(0.16f, 0.95f, 0.46f), steel, false);
        }
        BoardCase();
        // The hanging sign's board
        kit.Box("metal", new Vector3(0, 5.75f, 12.2f), Quaternion.identity, new Vector3(8.4f, 2.3f, 0.2f), teal * 0.55f, true, 0.06f);
        kit.Box("metal", new Vector3(0, 4.56f, 12.15f), Quaternion.identity, new Vector3(8.5f, 0.12f, 0.34f), mustard, false);
        kit.Box("metal", new Vector3(0, 6.94f, 12.15f), Quaternion.identity, new Vector3(8.5f, 0.12f, 0.34f), mustard, false);
    }

    // A proper case for the online board, open at the front
    static void BoardCase()
    {
        void Case(Vector3 at, Vector3 size, Color c) => kit.Box("metal", new Vector3(3.4f, 0, -6.5f) + Quaternion.Euler(0, 90, 0) * at, Quaternion.Euler(0, 90, 0), size, c, false, 0.025f);
        Case(new Vector3(0, 0.86f, 0.16f), new Vector3(1.96f, 1.72f, 0.16f), teal);
        foreach (float x in new[] { -0.95f, 0.95f }) Case(new Vector3(x, 0.9f, 0.08f), new Vector3(0.12f, 1.8f, 0.26f), mustard);
        Case(new Vector3(0, 1.72f, 0.08f), new Vector3(2.02f, 0.14f, 0.28f), mustard);
        Case(new Vector3(0, 0.06f, 0.12f), new Vector3(2.1f, 0.12f, 0.5f), steel);
        Case(new Vector3(0.7f, 1.95f, 0.14f), new Vector3(0.05f, 0.4f, 0.05f), steel);
        kit.Box("glow", new Vector3(3.4f, 0, -6.5f) + Quaternion.Euler(0, 90, 0) * new Vector3(0.7f, 2.18f, 0.14f), Quaternion.identity, Vector3.one * 0.12f, ShapeKit.Glow(coral), false, 0.03f);
    }

    static void Plants()
    {
        // Bouncy mushrooms
        Mushroom(Out(4.3f, 7.3f, 0), 0.8f, 5); Mushroom(Out(4.75f, 8.9f, 0), 1.25f, -4); Mushroom(Out(4.2f, 10.2f, 0), 0.55f, 8);
        Mushroom(Out(12.6f, 8.6f, 0), 1.1f, 6); Mushroom(Out(13.1f, 7.4f, 0), 0.6f, -7);
        Mushroom(Out(15.6f, 14f, 0), 1.0f, 4); Mushroom(Out(10.9f, 18f, 0), 1.2f, 3); Mushroom(Out(7.6f, 13.6f, 0), 0.9f, -5);

        // Moss in patches where the roots come down
        foreach (float land in new[] { 38f, 97f, 142f, 231f, 303f })
        {
            Vector3 at = Quaternion.Euler(0, land + 6f, 0) * new Vector3(0, 0, 11.6f);
            Mound(at, kit.Rand(1.0f, 1.6f), 0.2f);
            for (int i = 0; i < 5; i++) Tuft(at + Flat(1.7f), kit.Rand(0.35f, 0.7f));
        }
        for (int i = 0; i < 26; i++) Tuft(Out(kit.Rand(0, 16), kit.Rand(18.6f, 19.5f), 0), kit.Rand(0.25f, 0.6f));

        // Leaves in the shaft and along the high roots
        for (int i = 0; i < 26; i++)
        {
            float y = kit.Rand(8.6f, 24f);
            float side = kit.Rand(0, 16);
            for (int k = 0; k < 4; k++) Bush(Out(side + kit.Rand(-0.5f, 0.5f), 4.45f, y + kit.Rand(-0.5f, 0.5f)), kit.Rand(0.3f, 0.75f));
        }
        for (int s = 0; s < Sides; s++) if (kit.Rand(0, 1) < 0.7f) Vine(Out(s + kit.Rand(-0.3f, 0.3f), Hole - 0.1f, Roof - 0.05f), kit.Rand(0.7f, 2.2f));
        for (int i = 0; i < 12; i++) Vine(Out(kit.Rand(0, 16), kit.Rand(8f, 19f), Roof - 0.02f), kit.Rand(0.5f, 1.4f));
        for (int i = -3; i <= 3; i++) if (i != 0) Vine(Out(i + kit.Rand(-0.3f, 0.3f), DeckIn - 0.1f, Deck - 0.3f), kit.Rand(0.4f, 1.1f));
    }

    static void Mushroom(Vector3 at, float size, float lean)
    {
        Quaternion q = Quaternion.Euler(lean, kit.Rand(0, 360), 0);
        kit.Spin("leaf", at, q, new[] { new Vector2(0.34f, -0.1f), new Vector2(0.24f, 0.25f), new Vector2(0.2f, 0.62f), new Vector2(0.26f, 0.85f) }.Scaled(size), 8, k => ivory, 0.05f);
        GameObject cap = kit.Spin("leaf", at, q, new[] { new Vector2(0.2f, 0.72f), new Vector2(0.9f, 0.62f), new Vector2(1f, 0.74f), new Vector2(0.84f, 1.0f), new Vector2(0.48f, 1.18f), new Vector2(0.02f, 1.24f) }.Scaled(size), 11, k => k == 0 ? ivory * 0.9f : kit.Rand(0, 1) < 0.1f ? ivory : kit.Vary(coral, 0.08f), 0.03f);
        ShapeKit.Feel(cap, MoveSurface.Sound.Soft, false, 1.5f);
    }

    static void Mound(Vector3 at, float wide, float tall)
    {
        GameObject body = kit.Spin("leaf", at, Quaternion.Euler(0, kit.Rand(0, 360), 0), new[] { new Vector2(wide, -0.05f), new Vector2(wide * 0.82f, tall * 0.45f), new Vector2(wide * 0.45f, tall * 0.9f), new Vector2(0.02f, tall) }, 11, k => kit.Vary(moss, 0.14f), 0.1f);
        ShapeKit.Feel(body, MoveSurface.Sound.Soft);
    }

    // The part of the lift that goes up: a round deck with moss on it, and a rail nobody sees that stops people falling off.
    static ShapeKit LiftDeck()
    {
        var body = new GameObject("Lift");
        body.transform.SetParent(GameObject.Find("Room").transform, false);
        lift = body.AddComponent<Lift>();
        ShapeKit main = kit;
        kit = new ShapeKit(body.transform) { cell = 0.5f };
        const float up = 0.04f;
        for (int s = 0; s < Sides * 2; s++)
        {
            float a = s * 0.5f - 0.25f, b = a + 0.5f;
            kit.Quad("metal", Out(a, 2.4f, up), Out(b, 2.4f, up), Out(b, Deck2, up), Out(a, Deck2, up), Vector3.up, s % 2 == 0 ? mustard : steel * 0.5f);
            kit.Quad("metal", Out(a, Deck2, up), Out(b, Deck2, up), Out(b, Deck2, up - 0.3f), Out(a, Deck2, up - 0.3f), Out(s * 0.5f, 1f, 0f), steel * 0.6f);
            kit.Triangle("metal", new Vector3(0, up, 0), Out(a, 2.4f, up), Out(b, 2.4f, up), Vector3.up, kit.Vary(steel, 0.08f));
            kit.Triangle("metal", new Vector3(0, up - 0.3f, 0), Out(a, Deck2, up - 0.3f), Out(b, Deck2, up - 0.3f), Vector3.down, steel * 0.5f);
        }
        GameObject plate = kit.Spin("metal", new Vector3(0, up - 0.02f, 0), Quaternion.identity, new[] { new Vector2(Deck2, -0.28f), new Vector2(Deck2, 0.018f) }, 24, k => steel * 0.6f);
        ShapeKit.Feel(plate, MoveSurface.Sound.Metal);
        Mound(new Vector3(0.3f, up, 0.4f), 1.7f, 0.36f); Mound(new Vector3(-1.4f, up, -0.7f), 0.95f, 0.22f); Mound(new Vector3(1.4f, up, -1.2f), 0.75f, 0.18f);
        for (int i = 0; i < 11; i++) Tuft(Vector3.up * up + Flat(2.2f), kit.Rand(0.25f, 0.55f));

        lift.rail = new GameObject("Rail");
        lift.rail.transform.SetParent(body.transform, false);
        for (int s = 0; s < Sides; s++)
        {
            var wall = new GameObject("Rail " + s);
            wall.transform.SetParent(lift.rail.transform, false);
            wall.transform.SetPositionAndRotation(Out(s, Deck2 + 0.1f, 1.5f), Turn(s));
            wall.AddComponent<BoxCollider>().size = new Vector3(Width(Deck2) + 0.15f, 3f, 0.2f);
        }
        lift.rail.SetActive(false);
        ShapeKit made = kit;
        kit = main;
        return made;
    }

    static Vector3 Flat(float r) { float a = kit.Rand(0, 6.283f), d = Mathf.Sqrt(kit.Rand(0, 1)) * r; return new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); }

    // A fan of thick leaves
    static void Tuft(Vector3 at, float size)
    {
        int blades = 6;
        for (int i = 0; i < blades; i++)
        {
            Quaternion q = Quaternion.Euler(0, i * 360f / blades + kit.Rand(-20, 20), 0);
            float lean = kit.Rand(0.35f, 0.8f) * size, wide = size * 0.13f;
            Vector3 foot = at + q * new Vector3(0, 0, 0.03f), mid = at + q * new Vector3(0, size * 0.65f, lean * 0.5f), tip = at + q * new Vector3(0, size * 0.85f, lean * 1.15f), side = q * Vector3.right * wide;
            Color c = kit.Vary(Color.Lerp(leaf, moss, kit.Rand(0, 1)), 0.15f);
            foreach (float face in new[] { 1f, -1f })
            {
                Vector3 up = q * new Vector3(0, 0.6f, -0.8f) * face;
                kit.Quad("leaf", foot - side * 0.5f, foot + side * 0.5f, mid + side, mid - side, up, face > 0 ? c : c * 0.7f);
                kit.Triangle("leaf", mid - side, mid + side, tip, up, face > 0 ? c * 1.1f : c * 0.7f);
            }
        }
    }

    static void Bush(Vector3 at, float size) => kit.Spin("leaf", at, Quaternion.Euler(kit.Rand(-20, 20), kit.Rand(0, 360), 0), new[] { new Vector2(0.05f, -0.5f), new Vector2(0.75f, -0.3f), new Vector2(1f, 0.05f), new Vector2(0.7f, 0.42f), new Vector2(0.05f, 0.6f) }.Scaled(size), 8, k => kit.Vary(leaf, 0.22f), 0.16f, false);

    static void Vine(Vector3 at, float length)
    {
        kit.Tube("bark", new[] { at, at + new Vector3(kit.Rand(-0.1f, 0.1f), -length * 0.5f, kit.Rand(-0.1f, 0.1f)), at + new Vector3(0, -length, 0) }, new[] { 0.03f, 0.022f, 0.012f }, 4, leaf * 0.7f, 0f, MoveSurface.Sound.Soft, false, 2, false);
        for (float d = 0.15f; d < length; d += 0.2f)
        {
            Quaternion q = Quaternion.Euler(0, d * 900f, 0);
            Vector3 p = at + Vector3.down * d;
            Color c = kit.Vary(leaf, 0.2f);
            foreach (float face in new[] { 1f, -1f })
                kit.Quad("leaf", p, p + q * new Vector3(0.08f, 0.0f, 0.09f), p + q * new Vector3(0, -0.07f, 0.2f), p + q * new Vector3(-0.08f, 0, 0.09f), Vector3.up * face, face > 0 ? c : c * 0.75f);
        }
    }

    static void Lamps()
    {
        void Hang(Vector3 at, float drop)
        {
            Vector3 low = at - Vector3.up * drop;
            kit.Box("metal", (at + low) * 0.5f, Quaternion.identity, new Vector3(0.04f, drop, 0.04f), steel * 0.4f, false, 0.01f);
            kit.Spin("metal", low, Quaternion.identity, new[] { new Vector2(0.42f, -0.26f), new Vector2(0.40f, -0.2f), new Vector2(0.16f, 0f), new Vector2(0.08f, 0.1f), new Vector2(0.01f, 0.12f) }, 10, k => k < 2 ? mustard : teal, 0f, false);
            kit.Spin("metal", low, Quaternion.identity, new[] { new Vector2(0.02f, -0.06f), new Vector2(0.40f, -0.24f) }, 10, k => ShapeKit.Glow(bulb), 0f, false);
            kit.Spin("glow", low - Vector3.up * 0.2f, Quaternion.identity, new[] { new Vector2(0.01f, -0.16f), new Vector2(0.12f, -0.1f), new Vector2(0.14f, 0f), new Vector2(0.05f, 0.1f) }, 8, k => ShapeKit.Glow(bulb), 0f, false);
            kit.lamps.Add(new ShapeKit.Lamp { at = low - Vector3.up * 0.4f, colour = new Color(3.4f, 2.1f, 0.95f), reach = 2.6f });
        }
        // Leaves where the high roots go into the wall
        foreach (Vector3 at in new[] { Out(2.5f, 19.8f, 5.6f), Out(14.7f, 19.8f, 5.4f), Out(12.6f, 19.8f, 5.75f), Out(5f, 19.8f, 5.65f) })
            for (int i = 0; i < 3; i++) Bush(at + Flat(0.45f) + Vector3.up * kit.Rand(-0.3f, 0.3f), kit.Rand(0.35f, 0.6f));
        foreach (float s in new[] { 5.2f, 7f, 8.7f, 10.6f, 12.1f }) Hang(Out(s, 14.6f, Roof), 1.9f);
        foreach (float s in new[] { -2.5f, 0.4f, 2.6f }) Hang(Out(s, 17.4f, Roof), 1.3f);
        foreach (float s in new[] { -2.6f, -0.6f, 1.5f }) Hang(Out(s, 17.2f, Deck - 0.3f), 0.35f);
        Hang(new Vector3(-16.4f, 2.6f, 0), 0.25f);
        // One lamp over the board where you start
        Hang(new Vector3(3.0f, Roof, -7.4f), 3.9f);
    }

    // ---- Hunt ----

    static Vector3 SocketAt(int i, float y) => Quaternion.Euler(0, i * 120f, 0) * new Vector3(0, y, 4.36f);

    // Three low stands round the lift. Low, because players are close to the floor.
    static void LiftSockets()
    {
        for (int i = 0; i < 3; i++)
        {
            GameObject stand = kit.Spin("metal", SocketAt(i, 0), Quaternion.identity, new[] { new Vector2(0.34f, 0), new Vector2(0.34f, 0.08f), new Vector2(0.2f, 0.14f), new Vector2(0.17f, 0.26f), new Vector2(0.25f, 0.34f), new Vector2(0.01f, 0.3f) }, 10, k => k < 2 ? mustard : steel);
            ShapeKit.Feel(stand, MoveSurface.Sound.Metal);
        }
    }

    // Under the floor: where the monster waits for the round, and where caught people wait to come back.
    static void WaitingRoom()
    {
        const float half = 4f, low = -6.5f, high = -2.5f;
        void Side(string group, Vector3 at, Vector3 size, Color c) => ShapeKit.Feel(kit.Box(group, at, Quaternion.identity, size, c, true, 0.02f), MoveSurface.Sound.Stone);
        Side("tile", new Vector3(0, low - 0.25f, 0), new Vector3(half * 2 + 1, 0.5f, half * 2 + 1), tileDark);
        Side("wall", new Vector3(0, high + 0.25f, 0), new Vector3(half * 2 + 1, 0.5f, half * 2 + 1), roof);
        foreach (float s in new[] { -1f, 1f })
        {
            Side("wall", new Vector3(s * (half + 0.25f), (low + high) * 0.5f, 0), new Vector3(0.5f, high - low, half * 2 + 1), teal);
            Side("wall", new Vector3(0, (low + high) * 0.5f, s * (half + 0.25f)), new Vector3(half * 2 + 1, high - low, 0.5f), teal);
        }
        kit.Box("glow", new Vector3(0, high - 0.08f, 0), Quaternion.identity, new Vector3(1.4f, 0.1f, 1.4f), ShapeKit.Glow(coral), false, 0.02f);
        kit.lamps.Add(new ShapeKit.Lamp { at = new Vector3(0, high - 0.5f, 0), colour = new Color(2.6f, 1.3f, 0.9f), reach = 3.5f });
    }

    static Material Lit(string name, Color colour, Color glow)
    {
        Material m = GymBuilder.Plain(name, colour);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", glow);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Transform Bit(Transform parent, PrimitiveType type, Vector3 at, Quaternion turn, Vector3 size, Material material)
    {
        var bit = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(bit.GetComponent<Collider>());
        bit.transform.SetParent(parent, false);
        bit.transform.SetLocalPositionAndRotation(at, turn);
        bit.transform.localScale = size;
        bit.GetComponent<Renderer>().sharedMaterial = material;
        return bit.transform;
    }

    static void HuntParts()
    {
        var picker = Object.FindAnyObjectByType<MonsterPicker>();
        ArmLocomotion body = picker.body;
        Material charge = Lit("Charge", new Color(0.35f, 0.95f, 0.85f), new Color(0.3f, 1.3f, 1.1f)), dead = GymBuilder.Plain("Lamp Off", new Color(0.25f, 0.12f, 0.10f)),
            mark = Lit("Mark", new Color(1f, 0.35f, 0.2f), new Color(1.6f, 0.4f, 0.15f)), frame = GymBuilder.Plain("Core Frame", new Color(0.90f, 0.62f, 0.18f));

        var hunt = new GameObject("Hunt").AddComponent<Hunt>();
        hunt.picker = picker;
        hunt.lift = lift;
        hunt.online = Object.FindAnyObjectByType<Online>();
        hunt.markMaterial = mark;
        hunt.lampOff = dead;
        hunt.lampOn = charge;
        hunt.den = new Vector3(0, -5.6f, 0);
        hunt.ground = WalkingMap();
        hunt.cores = new Transform[3];
        hunt.sockets = new Transform[3];
        hunt.lamps = new Renderer[3];
        for (int i = 0; i < 3; i++)
        {
            Transform core = GymBuilder.Child(hunt.transform, "Core " + (i + 1));
            Bit(core, PrimitiveType.Sphere, Vector3.zero, Quaternion.identity, Vector3.one * 0.19f, charge);
            foreach (float y in new[] { -0.09f, 0.09f }) Bit(core, PrimitiveType.Cylinder, new Vector3(0, y, 0), Quaternion.identity, new Vector3(0.17f, 0.018f, 0.17f), frame);
            for (int k = 0; k < 3; k++) Bit(core, PrimitiveType.Cube, Quaternion.Euler(0, k * 120, 0) * new Vector3(0, 0, 0.1f), Quaternion.Euler(0, k * 120, 0), new Vector3(0.03f, 0.2f, 0.03f), frame);
            hunt.cores[i] = core;
            hunt.sockets[i] = GymBuilder.Child(hunt.transform, "Socket " + (i + 1));
            hunt.sockets[i].position = SocketAt(i, 0.45f);
            hunt.lamps[i] = Bit(hunt.transform, PrimitiveType.Cylinder, SocketAt(i, 0.11f), Quaternion.identity, new Vector3(0.6f, 0.02f, 0.6f), dead).GetComponent<Renderer>();
        }
        hunt.coreSpots = new[]
        {
            new Vector3(-16.4f, 0.14f, 1.2f), Out(-2f, 17.6f, Deck + 0.14f), Out(1.9f, 17.6f, Deck + 0.14f), Out(-1.4f, 17.6f, 0.14f), Out(1.6f, 17.8f, 0.14f),
            Out(6.9f, 15.5f, 0.14f), Out(8.4f, 16.6f, 0.14f), Out(11.4f, 16.4f, 0.14f), Out(13.7f, 16.6f, 0.14f), Out(5f, 14f, 0.14f)
        };

        // The computer monster, and three more for workers who get infected
        hunt.bots = new HuntBot[4];
        for (int i = 0; i < hunt.bots.Length; i++)
        {
        var bot = new GameObject("Hunt Bot " + i).AddComponent<HuntBot>();
        bot.hunt = hunt;
        bot.me = Hunt.Robot + i;
        bot.head = GymBuilder.Child(bot.transform, "Head");
        bot.left = GymBuilder.Child(bot.transform, "Left");
        bot.right = GymBuilder.Child(bot.transform, "Right");
        LopeLook lope = GymBuilder.LopeBody("Lope", bot.transform, bot.head, bot.left, bot.right, false);
        lope.size = 1.4f; // the computer's one looms over you
        bot.look = lope;
        bot.sawLook = GymBuilder.SplutterBody("Splutter", bot.transform, bot.head, bot.left, bot.right, GymBuilder.Plain("Wire", new Color(0.07f, 0.07f, 0.09f)), false);
        bot.sawLook.size = 1.4f;
        hunt.bots[i] = bot;
        }

        // Wrist display and messages
        Material back = GymBuilder.Plain("Board", new Color(0.12f, 0.13f, 0.16f));
        var hud = hunt.gameObject.AddComponent<HuntHud>();
        hud.body = body;
        hud.picker = picker;
        Transform wrist = GymBuilder.Child(body.left.visual, "Wrist Display");
        wrist.SetLocalPositionAndRotation(new Vector3(0, 0.075f, -0.05f), Quaternion.Euler(75, 0, 0));
        GymBuilder.Plate(wrist, "Plate", Vector3.zero, new Vector3(0.15f, 0.085f, 0.012f), back);
        hud.wristPlate = wrist;
        hud.wrist = GymBuilder.Label(wrist, "", new Vector3(0, 0, -0.009f), 0.0024f);
        hud.arrow = GymBuilder.Child(wrist, "Arrow");
        hud.arrow.localPosition = new Vector3(0, 0.085f, -0.03f);
        Bit(hud.arrow, PrimitiveType.Cube, new Vector3(0, 0, -0.012f), Quaternion.identity, new Vector3(0.012f, 0.012f, 0.05f), charge);
        Bit(hud.arrow, PrimitiveType.Cube, new Vector3(0, 0, 0.016f), Quaternion.Euler(0, 45, 0), new Vector3(0.028f, 0.012f, 0.028f), charge);
        hud.banner = GymBuilder.Label(hunt.transform, "", Vector3.zero, 0.0075f);
        hud.banner.color = new Color(1f, 0.93f, 0.75f, 1f);
        hud.bannerPlate = GymBuilder.Plate(hud.banner.transform, "Back", new Vector3(0, 0, 0.03f), Vector3.one, GymBuilder.Plain("Panel Black", new Color(0.012f, 0.012f, 0.015f))).transform;
        hunt.hud = hud;

        // The start button, across from the online board
        Material key = GymBuilder.Plain("Key", new Color(0.30f, 0.34f, 0.42f)), lit = GymBuilder.Plain("Key Lit", new Color(0.95f, 0.80f, 0.25f));
        var button = new GameObject("Hunt Button").AddComponent<HuntButton>();
        button.transform.SetPositionAndRotation(new Vector3(-3.4f, 0, -6.5f), Quaternion.Euler(0, -90, 0));
        button.hunt = hunt;
        button.body = body;
        button.normal = key;
        button.pressed = lit;
        GymBuilder.Plate(button.transform, "Back", new Vector3(0, 0.72f, 0.06f), new Vector3(1.3f, 1.4f, 0.06f), back);
        GymBuilder.Plate(button.transform, "Edge", new Vector3(0, 0.72f, 0.1f), new Vector3(1.42f, 1.52f, 0.06f), frame);
        button.plate = GymBuilder.Plate(button.transform, "Key", new Vector3(0, 0.62f, 0.015f), new Vector3(0.96f, 0.28f, 0.05f), key).transform;
        button.plate2 = GymBuilder.Plate(button.transform, "Key 2", new Vector3(0, 0.28f, 0.015f), new Vector3(0.96f, 0.28f, 0.05f), key).transform;
        button.half = new Vector2(0.48f, 0.15f);
        button.label2 = GymBuilder.Label(button.transform, "INFECTION", new Vector3(0, 0.28f, -0.015f), 0.012f);
        button.label2.color = new Color(1f, 0.32f, 0.25f);
        button.label = GymBuilder.Label(button.transform, "START HUNT", new Vector3(0, 0.62f, -0.015f), 0.012f);
        button.screen = GymBuilder.Label(button.transform, "", new Vector3(0, 1.1f, 0.025f), 0.0078f);
    }

    // Where workers and the computer monster can walk, worked out once here and saved.
    static UnityEngine.AI.NavMeshData WalkingMap()
    {
        string path = walkingPath;
        Physics.SyncTransforms();
        Bounds bounds = walkingBounds;
        var sources = new System.Collections.Generic.List<UnityEngine.AI.NavMeshBuildSource>();
        UnityEngine.AI.NavMeshBuilder.CollectSources(bounds, 1, UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders, 0, new System.Collections.Generic.List<UnityEngine.AI.NavMeshBuildMarkup>(), sources);
        var settings = UnityEngine.AI.NavMesh.GetSettingsByID(0);
        settings.agentRadius = 0.35f;
        settings.agentHeight = 1.4f;
        settings.agentClimb = 0.3f;
        settings.agentSlope = 40f;
        settings.minRegionArea = 4f;
        var map = UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(map, path);
        return map;
    }

    // ---- Materials, air and people ----

    static Material Surface(string name)
    {
        string path = Folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("VR Game/Baked"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_Detail", Detail(name));
        material.SetTextureScale("_Detail", Vector2.one * (name == "bark" ? 0.8f : 0.5f));
        material.SetFloat("_Strength", name == "glow" ? 0f : name == "leaf" ? 0.35f : name is "carpet" or "wallpaper" or "wallpaper2" or "rock" ? 0.85f : name is "floortile" or "plaster" or "ceilingtile" ? 0.75f : name == "metal" ? 0.4f : 0.6f);
        EditorUtility.SetDirty(material);
        return material;
    }

    // Smooth random numbers that repeat after a whole number of cells, so the picture has no seams.
    static float Cloud(float x, float y, int cellsX, int cellsY, int seed)
    {
        x *= cellsX; y *= cellsY;
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float fx = Mathf.SmoothStep(0, 1, x - ix), fy = Mathf.SmoothStep(0, 1, y - iy);
        float At(int a, int b)
        {
            unchecked
            {
                uint h = (uint)(((a % cellsX + cellsX) % cellsX) * 374761393 + ((b % cellsY + cellsY) % cellsY) * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }
        return Mathf.Lerp(Mathf.Lerp(At(ix, iy), At(ix + 1, iy), fx), Mathf.Lerp(At(ix, iy + 1), At(ix + 1, iy + 1), fx), fy);
    }

    static Texture2D Detail(string name)
    {
        int n = name is "carpet" or "wallpaper" or "plaster" or "rock" ? 512 : 256;
        return Picture(Folder + "/" + name + " detail.asset", n, (x, y) =>
        {
            float big = Cloud(x, y, 4, 4, 1), mid = Cloud(x, y, 12, 12, 2), fine = Cloud(x, y, 60, 60, 3);
            float v;
            switch (name)
            {
                case "bark": v = 0.3f + 0.35f * Cloud(x, y, 22, 3, 4) + 0.2f * Cloud(x, y, 48, 8, 5) + 0.15f * fine; break;
                case "wood": v = 0.36f + 0.2f * Cloud(x, y, 3, 40, 6) + 0.1f * fine + 0.1f * big; if (y * 4f % 1f < 0.035f) v *= 0.55f; break;
                case "floortile": v = 0.42f + 0.1f * big + 0.08f * mid + 0.06f * fine; { float gx = Mathf.Abs(x * 2f % 1f - 0.5f), gy = Mathf.Abs(y * 2f % 1f - 0.5f); if (gx > 0.487f || gy > 0.487f) v *= 0.6f; else if (gx > 0.475f || gy > 0.475f) v *= 1.12f; } break;
                case "plaster": v = 0.36f + 0.17f * big + 0.1f * mid + 0.08f * fine; { float vein = Mathf.Abs(Cloud(x, y, 5, 5, 21) + 0.3f * Cloud(x, y, 23, 23, 22) + 0.12f * Cloud(x, y, 70, 70, 27) - 0.71f), where = Cloud(x, y, 4, 4, 28); if (vein < 0.009f && where > 0.52f) v *= 0.74f; } break;
                case "carpet": v = 0.2f + 0.36f * Cloud(x, y, 90, 90, 23) + 0.22f * Cloud(x, y, 47, 47, 24) + 0.08f * big; break;
                case "ceilingtile": v = 0.44f + 0.08f * fine + 0.05f * big; if (Cloud(x, y, 70, 70, 25) > 0.84f) v *= 0.7f; { float gx = Mathf.Abs(x * 2f % 1f - 0.5f), gy = Mathf.Abs(y * 2f % 1f - 0.5f); if (gx > 0.482f || gy > 0.482f) v *= 0.66f; } break;
                case "rock": { float a = Cloud(x, y, 7, 7, 31), b = Mathf.Abs(Cloud(x, y, 14, 14, 32) - 0.5f) * 2f, c = Mathf.Abs(Cloud(x, y, 34, 34, 33) - 0.5f) * 2f; v = 0.16f + 0.24f * a + 0.24f * b + 0.16f * c + 0.12f * Cloud(x, y, 110, 110, 34); } break;
                case "snow": v = 0.45f + 0.07f * big + 0.05f * fine; break;
                case "fabric": v = 0.38f + 0.16f * Cloud(x, y, 80, 80, 26) + 0.06f * mid; break;
                case "wallpaper": v = Paper(x, y, 8) + 0.05f * (big - 0.5f) + 0.03f * fine; break;
                case "wallpaper2": v = 0.47f + 0.05f * (Mathf.Sin(x * Mathf.PI * 32f) * Mathf.Sin(y * Mathf.PI * 32f) > 0.25f ? 1f : -0.3f) + 0.08f * (big - 0.5f) + 0.04f * fine; break;
                case "tile": v = 0.38f + 0.12f * big + 0.1f * mid + 0.1f * fine; break;
                case "metal": v = 0.36f + 0.16f * Cloud(x, y, 6, 50, 7) + 0.14f * mid; if (mid * big > 0.52f) v *= 0.7f; break;
                case "leaf": v = 0.35f + 0.18f * mid + 0.14f * fine; break;
                default: v = 0.34f + 0.16f * big + 0.12f * mid + 0.1f * fine; if (Cloud(x, y, 26, 26, 8) > 0.86f) v *= 0.72f; break;
            }
            return v;
        });
    }

    // Our own wallpaper: stripes, and in every other one a column of small closed eyes and drops
    static float Paper(float x, float y, int stripes)
    {
        float s = x * stripes, u = s - Mathf.Floor(s) - 0.5f, v = y * stripes % 1f - 0.5f;
        float edge = Mathf.Abs(u) > 0.46f ? 0.40f : 0.48f;
        if ((int)s % 2 == 1) return edge - (Mathf.Abs(u) < 0.03f ? 0.03f : 0f);
        float lid = Mathf.Abs(v - 0.12f + u * u * 1.6f), drop = new Vector2(u * 1.7f, v + 0.24f).magnitude;
        if (lid < 0.035f && Mathf.Abs(u) < 0.3f) return 0.37f;
        if (drop < 0.09f) return 0.37f;
        for (int i = -1; i <= 1; i++) if (Mathf.Abs(u - i * 0.16f) < 0.016f && v < 0.1f - u * u * 1.6f && v > -0.02f - u * u * 1.6f) return 0.38f;
        return edge + 0.02f;
    }

    static Texture2D Bricks() => Picture(Folder + "/bricks.asset", 256, (x, y) =>
    {
        float row = Mathf.Floor(y * 6f), across = (x * 3f + (row % 2) * 0.5f) % 1f, up = y * 6f % 1f;
        if (across < 0.05f || up < 0.09f) return 0.42f;
        return 0.72f + 0.2f * Cloud(x, y, 6, 12, 9) + 0.1f * Cloud(x, y, 50, 50, 10);
    }, TextureFormat.RGBA32);

    static Texture2D Picture(string path, int n, System.Func<float, float, float> paint, TextureFormat format = TextureFormat.R8)
    {
        var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (picture) return picture;
        picture = new Texture2D(n, n, format, true, true) { name = System.IO.Path.GetFileNameWithoutExtension(path), wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
        var pixels = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float v = paint((x + 0.5f) / n, (y + 0.5f) / n);
                pixels[y * n + x] = new Color(v, v, v, 1f);
            }
        picture.SetPixels(pixels);
        picture.Apply(true);
        AssetDatabase.CreateAsset(picture, path);
        return picture;
    }

    static Material GlowMaterial(string name, float soft)
    {
        string path = Folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(Shader.Find("VR Game/Glow"));
        material.SetFloat("_SoftEdges", soft);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    // Daylight you can see, and dust floating in it
    static void Air(Transform room)
    {
        const string path = "Assets/Levels/Daylight.asset";
        AssetDatabase.DeleteAsset(path);
        const int around = 24;
        var at = new System.Collections.Generic.List<Vector3>(); var colour = new System.Collections.Generic.List<Color>(); var uv = new System.Collections.Generic.List<Vector2>(); var triangles = new System.Collections.Generic.List<int>();
        for (int layer = 0; layer < 3; layer++)
            for (int i = 0; i <= around; i++)
            {
                float a = 2f * Mathf.PI * i / around, r = 1.4f + layer * 1.05f, streak = 0.55f + 0.45f * Mathf.PerlinNoise(Mathf.Cos(a) * 2.3f + layer * 7 + 9, Mathf.Sin(a) * 2.3f + 9);
                foreach (float y in new[] { 0.1f, 9f, 25f })
                {
                    float spread = Mathf.Lerp(1.2f, 0.95f, y / 25f);
                    at.Add(new Vector3(Mathf.Cos(a) * r * spread, y, Mathf.Sin(a) * r * spread));
                    colour.Add(new Color(0.85f, 1f, 0.92f, (y < 1f ? 0f : y < 10f ? 0.08f : 0.10f) * streak));
                    uv.Add(Vector2.one * 0.5f);
                }
                if (i == around) continue;
                int k = layer * (around + 1) * 3 + i * 3;
                for (int h = 0; h < 2; h++) triangles.AddRange(new[] { k + h, k + h + 1, k + h + 4, k + h, k + h + 4, k + h + 3 });
            }
        var mesh = new Mesh { name = "Daylight" };
        mesh.SetVertices(at); mesh.SetColors(colour); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
        AssetDatabase.CreateAsset(mesh, path);
        var shown = new GameObject("Daylight", typeof(MeshFilter), typeof(MeshRenderer));
        shown.transform.SetParent(room, false);
        mesh.RecalculateNormals();
        shown.GetComponent<MeshFilter>().sharedMesh = mesh;
        var look = shown.GetComponent<MeshRenderer>();
        look.sharedMaterial = GlowMaterial("Daylight", 1f);
        look.shadowCastingMode = ShadowCastingMode.Off;

        var dust = new GameObject("Dust").AddComponent<ParticleSystem>();
        dust.transform.SetParent(room, false);
        dust.transform.position = new Vector3(0, 4, 0);
        var main = dust.main;
        main.startLifetime = 14f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.05f);
        main.startColor = new Color(1f, 0.96f, 0.8f, 0.5f);
        main.maxParticles = 140;
        main.prewarm = true;
        var emission = dust.emission;
        emission.rateOverTime = 10f;
        var shape = dust.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(18, 8, 18);
        var drift = dust.noise;
        drift.enabled = true;
        drift.strength = 0.12f;
        drift.frequency = 0.3f;
        var fade = dust.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
        fade.color = g;
        dust.GetComponent<ParticleSystemRenderer>().sharedMaterial = GlowMaterial("Air", 0f);
    }

    static void Scenery()
    {
        // For people and monsters only; the map's own light is already in it
        var sun = new GameObject("Daylight For People").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.95f, 0.84f);
        sun.intensity = 1.15f;
        sun.shadows = LightShadows.Hard;
        sun.shadowStrength = 0.8f;
        sun.transform.rotation = Quaternion.Euler(74, -35, 0);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.52f, 0.62f, 0.64f);
        RenderSettings.ambientEquatorColor = new Color(0.44f, 0.42f, 0.38f);
        RenderSettings.ambientGroundColor = new Color(0.26f, 0.21f, 0.17f);
        RenderSettings.skybox = null;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = haze.gamma;
        RenderSettings.fogStartDistance = 9f;
        RenderSettings.fogEndDistance = 75f;

        GymBuilder.Player(GymBuilder.Mat("Glove", new Color(0.90f, 0.45f, 0.20f)));
        var picker = Object.FindAnyObjectByType<MonsterPicker>();
        picker.body.head.GetComponent<Camera>().backgroundColor = haze.gamma;
        TextMesh sign = picker.sign;
        sign.transform.position = new Vector3(0, 5.75f, 12.05f);
        PixelLetters.Use(sign, 0.05f);
        sign.color = new Color(0.95f, 0.90f, 0.78f, 1f);
        var hands = picker.gameObject.AddComponent<HandSounds>();
        hands.body = picker.body;
        hands.picker = picker;
        hands.dust = GlowMaterial("Air", 0f);
        new GameObject("Ambience").AddComponent<Ambience>();
    }

    static void Slab(string name, Vector3 at, Vector3 size, Quaternion? turn = null)
    {
        var body = new GameObject(name) { isStatic = true };
        body.transform.SetParent(GameObject.Find("Room").transform, false);
        body.transform.SetPositionAndRotation(at, turn ?? Quaternion.identity);
        body.AddComponent<BoxCollider>().size = size;
    }

    static Vector2[] Scaled(this Vector2[] outline, float by)
    {
        for (int i = 0; i < outline.Length; i++) outline[i] *= by;
        return outline;
    }
}
