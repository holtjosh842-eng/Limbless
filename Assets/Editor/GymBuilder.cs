using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Builds the movement test room. Running it again rebuilds the room from scratch.</summary>
public static class GymBuilder
{
    const string ScenePath = "Assets/Scenes/Gym.unity";
    const string MaterialFolder = "Assets/Materials/Gym";

    [MenuItem("VR Game/Rebuild Movement Gym")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildNow();
    }

    public static void BuildNow()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Materials", "Gym");

        Material floor = Mat("Floor", new Color(0.36f, 0.38f, 0.42f)), wall = Mat("Wall", new Color(0.52f, 0.52f, 0.55f)),
            block = Mat("Block", new Color(0.80f, 0.55f, 0.30f)), hold = Mat("Hold", new Color(0.95f, 0.80f, 0.25f)),
            wet = Mat("Wet", new Color(0.25f, 0.55f, 0.75f)), bounce = Mat("Bounce", new Color(0.70f, 0.35f, 0.65f)),
            glove = Mat("Glove", new Color(0.90f, 0.45f, 0.20f));

        weakWalls = 0;
        new GameObject("Room");
        Box("Floor", new Vector3(0, -0.5f, 0), new Vector3(40, 1, 40), floor);
        Box("Wall N", new Vector3(0, 4, 20.5f), new Vector3(42, 10, 1), wall);
        // The south wall has a window. Your reflection stands behind it.
        Box("Wall S1", new Vector3(-11.5f, 4, -20.5f), new Vector3(19, 10, 1), wall);
        Box("Wall S2", new Vector3(11.5f, 4, -20.5f), new Vector3(19, 10, 1), wall);
        Box("Wall S3", new Vector3(0, 6, -20.5f), new Vector3(4, 6, 1), wall);
        Object.DestroyImmediate(Box("Mirror Glass", new Vector3(0, 1.5f, -20.5f), new Vector3(4, 3, 1), wall).GetComponent<Renderer>());
        Box("Mirror Floor", new Vector3(0, -0.5f, -31), new Vector3(24, 1, 20), floor);
        Box("Wall E", new Vector3(20.5f, 4, 0), new Vector3(1, 10, 42), wall);
        Box("Wall W", new Vector3(-20.5f, 4, 0), new Vector3(1, 10, 42), wall);

        // Steps, each a bit higher, for jumping
        for (int i = 0; i < 6; i++)
        {
            float h = 0.4f + i * 0.4f;
            Box("Step " + (i + 1), new Vector3(-12, h / 2, -8 + i * 3.2f), new Vector3(3, h, 2), block);
        }

        // Two walls close together: push off both sides to climb
        Box("Chimney L", new Vector3(5.4f, 3, 12), new Vector3(0.4f, 6, 4), wall);
        Box("Chimney R", new Vector3(6.9f, 3, 12), new Vector3(0.4f, 6, 4), wall);
        Box("Chimney Top", new Vector3(9, 5.8f, 12), new Vector3(3.8f, 0.4f, 4), block);

        // Climbing wall with holds you grip
        Box("Climb Wall", new Vector3(-2, 3, 18), new Vector3(7, 6, 1), wall);
        for (int y = 0; y < 7; y++)
            for (int x = 0; x < 4; x++)
            {
                var g = Box("Hold", new Vector3(-4.4f + x * 1.5f + (y % 2) * 0.5f, 0.8f + y * 0.75f, 17.42f), new Vector3(0.28f, 0.14f, 0.2f), hold);
                g.AddComponent<MoveSurface>().grabbable = true;
            }

        // Wet slope and bouncy pads
        var ramp = Box("Wet Ramp", new Vector3(12, 1.4f, -4), new Vector3(4, 0.4f, 10), wet);
        ramp.transform.rotation = Quaternion.Euler(-18, 0, 0);
        ramp.AddComponent<MoveSurface>().slip = 0.7f;
        for (int i = 0; i < 3; i++)
            Box("Bounce Pad", new Vector3(4 + i * 3.5f, 0.1f, -14), new Vector3(1.8f, 0.2f, 1.8f), bounce).AddComponent<MoveSurface>().jump = 1.5f;

        // Pillars to swing between, and a low tunnel
        for (int i = 0; i < 5; i++)
            Box("Pillar", new Vector3(-6 + (i % 2) * 2.2f, 2, -4 - i * 2.4f), new Vector3(0.5f, 4, 0.5f), block);
        Box("Tunnel L", new Vector3(-17.4f, 0.6f, 12), new Vector3(0.3f, 1.2f, 8), wall);
        Box("Tunnel R", new Vector3(-15.6f, 0.6f, 12), new Vector3(0.3f, 1.2f, 8), wall);
        Box("Tunnel Top", new Vector3(-16.5f, 1.35f, 12), new Vector3(2.1f, 0.3f, 8), wall);

        // A low ceiling and beams for Gutter to hang from
        Box("Low Ceiling", new Vector3(14, 3.4f, 11), new Vector3(12.5f, 0.4f, 16), wall);
        for (int i = 0; i < 4; i++)
            Box("Post", new Vector3(i % 2 == 0 ? 9.5f : 16.5f, 1.6f, i < 2 ? 5 : 16.5f), new Vector3(0.4f, 3.2f, 0.4f), block);
        Box("Beam 1", new Vector3(-2, 3.4f, 6), new Vector3(20, 0.4f, 0.8f), block);
        Box("Beam 2", new Vector3(-2, 3.4f, -1), new Vector3(0.8f, 0.4f, 13.2f), block);

        // A hut with one door. The pink walls are weak: Tonne can smash its way in.
        Material weak = Mat("Weak", new Color(0.78f, 0.50f, 0.50f));
        Box("Hut Back", new Vector3(-14.5f, 1.3f, -18), new Vector3(6, 2.6f, 0.3f), wall);
        Box("Hut Side", new Vector3(-17.35f, 1.3f, -15.5f), new Vector3(0.3f, 2.6f, 4.7f), wall);
        Box("Hut Front", new Vector3(-16.1f, 1.3f, -13), new Vector3(2.8f, 2.6f, 0.3f), wall);
        Weak(new Vector3(-12.35f, 1.3f, -13), new Vector3(1.7f, 2.6f, 0.3f), weak);
        Weak(new Vector3(-11.65f, 1.3f, -15.5f), new Vector3(0.3f, 2.6f, 4.7f), weak);

        var sun = new GameObject("Light").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.1f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(52, -35, 0);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.50f);

        Player(glove);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
    }

    /// <summary>The player, monsters, practice workers, mirror, sign, online parts and board. Shared by every map.</summary>
    public static void Player(Material glove)
    {
        var rig = new GameObject("Player");
        rig.transform.position = new Vector3(0, 1.2f, -6);
        var head = new GameObject("Head").transform;
        head.SetParent(rig.transform, false);
        head.tag = "MainCamera";
        var cam = head.gameObject.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 200f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.10f, 0.11f, 0.14f);
        head.gameObject.AddComponent<AudioListener>();

        var body = rig.AddComponent<ArmLocomotion>();
        body.head = head;
        Hand(body.left, "Left", -0.25f, rig.transform, glove);
        Hand(body.right, "Right", 0.25f, rig.transform, glove);
        rig.AddComponent<HeadsetInput>().body = body;
        rig.AddComponent<DesktopArms>().body = body;
        Monster(rig, body);
    }

    static void Monster(GameObject rig, ArmLocomotion body)
    {
        Material wire = Mat("Wire", new Color(0.07f, 0.07f, 0.09f)), eye = Mat("Eye", new Color(1f, 0.93f, 0.70f));
        wire.SetTexture("_BaseMap", null);
        eye.SetTexture("_BaseMap", null);
        eye.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission; // without this URP switches the glow off
        eye.EnableKeyword("_EMISSION");
        eye.SetColor("_EmissionColor", new Color(1.6f, 1.4f, 0.9f));
        Material suit = Mat("Suit", new Color(0.25f, 0.42f, 0.62f)), skin = Mat("Skin", new Color(0.86f, 0.68f, 0.52f));
        suit.SetTexture("_BaseMap", null);
        skin.SetTexture("_BaseMap", null);
        Material glove = Mat("Glove", new Color(0.90f, 0.45f, 0.20f));

        var lope = rig.AddComponent<Lope>();
        lope.body = body;
        lope.arms = 1.35f;
        lope.look = LopeBody("Lope Body", rig.transform, body.head, body.left.visual, body.right.visual, true);
        var gutter = rig.AddComponent<Gutter>();
        gutter.body = body;
        gutter.arms = 1.5f;
        gutter.look = Look<GutterLook>("Gutter Body", rig.transform, body.head, body.left.visual, body.right.visual, wire, eye, true);
        Material concrete = Mat("Concrete", new Color(0.50f, 0.49f, 0.46f)), rust = Mat("Rust", new Color(0.42f, 0.19f, 0.09f)), core = Mat("Core", new Color(0.09f, 0.05f, 0.04f));
        foreach (Material m in new[] { concrete, rust, core }) m.SetTexture("_BaseMap", null);
        core.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
        core.EnableKeyword("_EMISSION");
        core.SetColor("_EmissionColor", new Color(0.12f, 0.04f, 0.01f));
        ShockwaveMaterial();
        var tonne = rig.AddComponent<Tonne>();
        tonne.body = body;
        tonne.arms = 1.6f;
        var tonneLook = Look<TonneLook>("Tonne Body", rig.transform, body.head, body.left.visual, body.right.visual, rust, eye, true);
        tonneLook.concrete = concrete;
        tonneLook.core = core;
        tonneLook.hat = glove;
        tonne.look = tonneLook;
        var scrap = rig.AddComponent<Scrap>();
        scrap.body = body;
        scrap.arms = 1f;
        scrap.look = ScrapBody("Scrap Body", rig.transform, body.head, body.left.visual, body.right.visual, wire, eye, true);
        var picker = rig.AddComponent<MonsterPicker>();
        picker.body = body;
        var splutter = rig.AddComponent<Splutter>();
        splutter.body = body;
        splutter.arms = 1.35f;
        splutter.look = SplutterBody("Splutter Body", rig.transform, body.head, body.left.visual, body.right.visual, wire, true);
        picker.monsters = new Monster[] { lope, gutter, tonne, splutter, scrap };
        rig.AddComponent<Ripper>().picker = picker;

        SurvivorLook self = Gorilla("Own Body", rig.transform, body.head, body.left.visual, body.right.visual, true);
        self.me = true;
        picker.self = self;

        var twin = new GameObject("Reflection").AddComponent<MirrorTwin>();
        twin.picker = picker;
        twin.mirrorZ = -20f;
        twin.head = Child(twin.transform, "Head");
        twin.left = Child(twin.transform, "Left");
        twin.right = Child(twin.transform, "Right");
        var tonneTwin = Look<TonneLook>("Tonne Reflection", twin.transform, twin.head, twin.left, twin.right, rust, eye, false);
        tonneTwin.concrete = concrete;
        tonneTwin.core = core;
        tonneTwin.hat = glove;
        twin.looks = new RodBody[]
        {
            LopeBody("Lope Reflection", twin.transform, twin.head, twin.left, twin.right, false),
            Look<GutterLook>("Gutter Reflection", twin.transform, twin.head, twin.left, twin.right, wire, eye, false),
            tonneTwin,
            SplutterBody("Splutter Reflection", twin.transform, twin.head, twin.left, twin.right, wire, false),
            ScrapBody("Scrap Reflection", twin.transform, twin.head, twin.left, twin.right, wire, eye, false)
        };

        SurvivorLook reflection = Gorilla("Gorilla Reflection", twin.transform, twin.head, twin.left, twin.right, false);
        reflection.me = true;
        reflection.gameObject.SetActive(false);
        twin.self = reflection;

        var sign = new GameObject("Sign").AddComponent<TextMesh>();
        sign.transform.position = new Vector3(0, 7.6f, 19.9f);
        sign.anchor = TextAnchor.MiddleCenter;
        sign.alignment = TextAlignment.Center;
        PixelLetters.Use(sign, 0.09f);
        picker.sign = sign;
        Network(picker, wire, rust, eye, concrete, core, suit, skin, glove);

        for (int i = 0; i < 3; i++)
        {
            var runner = new GameObject("Runner").AddComponent<Runner>();
            runner.transform.position = new Vector3(-5 + i * 5, 0, 5);
            runner.picker = picker;
            runner.head = Child(runner.transform, "Head Point");
            runner.handL = Child(runner.transform, "Left Point");
            runner.handR = Child(runner.transform, "Right Point");
            runner.look = Gorilla("Gorilla", runner.transform, runner.head, runner.handL, runner.handR, false);
            runner.look.size = 1.6f;
            runner.look.spine = runner.transform;
        }
    }

    /// <summary>What every character is made of. The colours are in the meshes.</summary>
    public static Material Fur
    {
        get
        {
            const string at = MaterialFolder + "/Fur.mat", strokes = MaterialFolder + "/Fur Strokes.asset";
            var material = AssetDatabase.LoadAssetAtPath<Material>(at);
            var shader = Shader.Find("VR Game/Fur");
            if (!material) AssetDatabase.CreateAsset(material = new Material(shader), at);
            material.shader = shader;
            material.SetColor("_BaseColor", new Color(0.06f, 0.55f, 0.14f)); // workers are green
            material.SetTexture("_Strokes", AssetDatabase.LoadAssetAtPath<Texture2D>(strokes) ?? Strokes(strokes));
            EditorUtility.SetDirty(material);
            return material;
        }
    }

    // Thousands of short hairs, wrapped so the picture repeats
    static Texture2D Strokes(string path)
    {
        const int n = 128;
        var random = new System.Random(3);
        var value = new float[n * n];
        for (int i = 0; i < value.Length; i++) value[i] = 0.5f;
        for (int hair = 0; hair < 2600; hair++)
        {
            float x = random.Next(n), y = random.Next(n), lean = ((float)random.NextDouble() - 0.5f) * 0.7f, shade = (float)random.NextDouble();
            int length = random.Next(8, 20);
            for (int k = 0; k < length; k++)
            {
                int at = (int)(y + k) % n * n + ((int)(x + k * lean) % n + n) % n;
                value[at] = Mathf.Lerp(value[at], 0.22f + shade * 0.56f, 0.55f);
            }
        }
        var picture = new Texture2D(n, n, TextureFormat.R8, true, true) { name = "Fur Strokes", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
        picture.SetPixels(System.Array.ConvertAll(value, v => new Color(v, v, v, 1f)));
        picture.Apply(true);
        AssetDatabase.CreateAsset(picture, path);
        return picture;
    }

    /// <summary>Lope's body, following a head and two hands.</summary>
    public static LopeLook LopeBody(string name, Transform parent, Transform head, Transform left, Transform right, bool own)
    {
        var look = Look<LopeLook>(name, parent, head, left, right, Fur, Fur, own);
        look.skin = Fur;
        look.hats = Hats();
        (look.headMesh, look.jawMesh, look.bodyMesh, look.neckMesh) = (GorillaShapes.LopeHead, GorillaShapes.LopeJaw, GorillaShapes.LopeBody, GorillaShapes.LopeNeck);
        (look.handLeft, look.handRight) = (GorillaShapes.LopeHand(true), GorillaShapes.LopeHand(false));
        return look;
    }

    static Mesh[] Hats()
    {
        var hats = new Mesh[GorillaShapes.Hats];
        for (int i = 0; i < hats.Length; i++) hats[i] = GorillaShapes.Hat(i);
        return hats;
    }

    /// <summary>Splutter's body and saw, following a head and two hands.</summary>
    public static SplutterLook SplutterBody(string name, Transform parent, Transform head, Transform left, Transform right, Material wire, bool own)
    {
        var look = Look<SplutterLook>(name, parent, head, left, right, wire, Fur, own);
        look.skin = Fur;
        look.hats = Hats();
        (look.headMesh, look.bodyMesh, look.neckMesh, look.sawMesh, look.chainMesh) = (GorillaShapes.SplutterHead, GorillaShapes.SplutterBody, GorillaShapes.LopeNeck, GorillaShapes.Chainsaw, GorillaShapes.Chain);
        (look.handLeft, look.handRight) = (GorillaShapes.LopeHand(true), GorillaShapes.LopeHand(false));
        return look;
    }

    /// <summary>A monkey that follows a head and two hands.</summary>
    static SurvivorLook Gorilla(string name, Transform parent, Transform head, Transform left, Transform right, bool own)
    {
        var look = Look<SurvivorLook>(name, parent, head, left, right, Fur, Fur, own);
        look.fur = Fur;
        (look.headMesh, look.bodyMesh, look.drop, look.splash, look.stump, look.handLeft, look.handRight) = (GorillaShapes.Head, GorillaShapes.Body, GorillaShapes.Drop, GorillaShapes.Splash, GorillaShapes.Stump, GorillaShapes.Hand(true), GorillaShapes.Hand(false));
        look.hats = Hats();
        look.letters = PixelLetters.Font;
        look.lettersInk = PixelLetters.Ink;
        look.gameObject.SetActive(true);
        return look;
    }

    public static Material Plain(string name, Color color)
    {
        Material material = Mat(name, color);
        material.SetTexture("_BaseMap", null);
        EditorUtility.SetDirty(material);
        return material;
    }

    static ScrapLook ScrapBody(string name, Transform parent, Transform head, Transform left, Transform right, Material wire, Material eye, bool own)
    {
        var look = Look<ScrapLook>(name, parent, head, left, right, wire, eye, own);
        look.tin = Plain("Tin", new Color(0.62f, 0.66f, 0.62f));
        look.trim = Plain("Trim", new Color(0.88f, 0.60f, 0.16f));
        return look;
    }

    public static T Look<T>(string name, Transform parent, Transform head, Transform left, Transform right, Material wire, Material eye, bool own) where T : RodBody
    {
        var look = new GameObject(name).AddComponent<T>();
        look.transform.SetParent(parent, false);
        look.head = head;
        look.left = left;
        look.right = right;
        look.wire = wire;
        look.eye = eye;
        look.ownView = own;
        look.gameObject.SetActive(false);
        return look;
    }

    public static Transform Child(Transform parent, string name)
    {
        var child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }

    static void Hand(ArmLocomotion.Hand hand, string side, float x, Transform rig, Material glove)
    {
        hand.tracked = new GameObject(side + " Controller").transform;
        hand.tracked.SetParent(rig, false);
        hand.tracked.localPosition = new Vector3(x, -0.3f, 0.25f);
        var ball = new GameObject(side + " Glove", typeof(MeshFilter), typeof(MeshRenderer));
        ball.GetComponent<MeshFilter>().sharedMesh = GorillaShapes.Hand(x < 0f);
        ball.transform.SetParent(rig, false);
        ball.transform.position = hand.tracked.position;
        ball.GetComponent<Renderer>().sharedMaterial = Fur;
        hand.visual = ball.transform;
    }

    public static void Weak(Vector3 at, Vector3 size, Material material)
    {
        GameObject box = Box("Weak Wall", at, size, material);
        box.isStatic = false;
        box.AddComponent<WeakWall>().id = weakWalls++;
    }

    public static int weakWalls;

    // The network manager, and the two things it can send to other players: a person, and the state of the room.
    static void Network(MonsterPicker picker, Material wire, Material rust, Material eye, Material concrete, Material core, Material suit, Material skin, Material glove)
    {
        const string folder = "Assets/Prefabs";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "Prefabs");

        var person = new GameObject("Net Player");
        person.AddComponent<NetworkObject>();
        var player = person.AddComponent<NetPlayer>();
        player.head = Synced(person.transform, "Head");
        player.left = Synced(person.transform, "Left");
        player.right = Synced(person.transform, "Right");
        player.survivor = Gorilla("Survivor", person.transform, player.head, player.left, player.right, false);
        player.survivor.gameObject.SetActive(false);
        var tonne = Look<TonneLook>("Tonne", person.transform, player.head, player.left, player.right, rust, eye, false);
        tonne.concrete = concrete;
        tonne.core = core;
        tonne.hat = glove;
        player.looks = new RodBody[]
        {
            LopeBody("Lope", person.transform, player.head, player.left, player.right, false),
            Look<GutterLook>("Gutter", person.transform, player.head, player.left, player.right, wire, eye, false),
            tonne,
            SplutterBody("Splutter", person.transform, player.head, player.left, player.right, wire, false),
            ScrapBody("Scrap", person.transform, player.head, player.left, player.right, wire, eye, false)
        };
        GameObject personPrefab = Prefab(person, folder + "/Net Player.prefab");

        var room = new GameObject("Net Match");
        room.AddComponent<NetworkObject>();
        room.AddComponent<NetMatch>();
        GameObject roomPrefab = Prefab(room, folder + "/Net Match.prefab");

        const string listPath = folder + "/Network Prefabs.asset";
        var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(listPath);
        if (!list)
        {
            list = ScriptableObject.CreateInstance<NetworkPrefabsList>();
            AssetDatabase.CreateAsset(list, listPath);
        }
        foreach (GameObject prefab in new[] { personPrefab, roomPrefab })
            if (!list.Contains(prefab)) list.Add(new NetworkPrefab { Prefab = prefab });
        EditorUtility.SetDirty(list);

        var manager = new GameObject("Network");
        var transport = manager.AddComponent<UnityTransport>();
        var network = manager.AddComponent<NetworkManager>();
        network.NetworkConfig ??= new NetworkConfig();
        network.NetworkConfig.NetworkTransport = transport;
        network.NetworkConfig.PlayerPrefab = personPrefab;
        network.NetworkConfig.EnableSceneManagement = false; // one room, and everyone already has it
        network.NetworkConfig.TickRate = 30;
        network.NetworkConfig.Prefabs.NetworkPrefabsLists.Clear();
        network.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(list);
        var online = manager.AddComponent<Online>();
        online.network = network;
        online.picker = picker;
        online.matchPrefab = roomPrefab;
        var voice = manager.AddComponent<Voice>();
        voice.online = online;
        voice.picker = picker;
        Board(online, picker.body);
    }

    // On the right as you start. Everything on it is low, because players are close to the floor.
    static void Board(Online online, ArmLocomotion body)
    {
        Material back = Mat("Board", new Color(0.12f, 0.13f, 0.16f)), key = Mat("Key", new Color(0.30f, 0.34f, 0.42f)), lit = Mat("Key Lit", new Color(0.95f, 0.80f, 0.25f));
        foreach (Material m in new[] { back, key, lit }) m.SetTexture("_BaseMap", null);

        var board = new GameObject("Online Board").AddComponent<OnlineBoard>();
        board.transform.SetPositionAndRotation(new Vector3(3.4f, 0, -6.5f), Quaternion.Euler(0, 90, 0));
        board.online = online;
        board.body = body;
        board.normal = key;
        board.pressed = lit;
        Plate(board.transform, "Back", new Vector3(0, 0.85f, 0.05f), new Vector3(1.75f, 1.5f, 0.04f), back);
        board.screen = Label(board.transform, "", new Vector3(0, 1.36f, 0.02f), 0.0084f);

        var keys = new System.Collections.Generic.List<OnlineBoard.Key>();
        void Add(string name, float x, float y, float width)
        {
            Transform plate = Plate(board.transform, "Key " + name, new Vector3(x, y, 0.015f), new Vector3(width, 0.15f, 0.03f), key).transform;
            Label(board.transform, name, new Vector3(x, y, -0.005f), 0.012f);
            keys.Add(new OnlineBoard.Key { name = name, plate = plate, half = new Vector2(width / 2f + 0.01f, 0.085f) });
        }
        const string letters = "1234567890ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        for (int i = 0; i < letters.Length; i++) Add(letters[i].ToString(), (i % 9 - 4) * 0.18f, 1.0f - i / 9 * 0.17f, 0.16f);
        Add("HOST", -0.61f, 0.27f, 0.37f);
        Add("DEL", -0.2f, 0.27f, 0.37f);
        Add("MIC", 0.2f, 0.27f, 0.37f);
        Add("LEAVE", 0.61f, 0.27f, 0.37f);
        board.keys = keys.ToArray();
    }

    public static GameObject Plate(Transform parent, string name, Vector3 at, Vector3 size, Material material)
    {
        var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        plate.name = name;
        Object.DestroyImmediate(plate.GetComponent<Collider>());
        plate.transform.SetParent(parent, false);
        plate.transform.localPosition = at;
        plate.transform.localScale = size;
        plate.GetComponent<Renderer>().sharedMaterial = material;
        return plate;
    }

    public static TextMesh Label(Transform parent, string text, Vector3 at, float size)
    {
        var label = new GameObject("Label " + text).AddComponent<TextMesh>();
        label.transform.SetParent(parent, false);
        label.transform.localPosition = at;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        PixelLetters.Use(label, size);
        label.text = text;
        return label;
    }

    static GameObject Prefab(GameObject source, string path)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(source, path);
        Object.DestroyImmediate(source);
        return prefab;
    }

    // A head or hand that its owner moves and everyone else sees.
    static Transform Synced(Transform parent, string name)
    {
        Transform part = Child(parent, name);
        var sync = part.gameObject.AddComponent<NetworkTransform>();
        sync.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
        sync.SyncScaleX = sync.SyncScaleY = sync.SyncScaleZ = false;
        sync.InLocalSpace = true; // the parent rides the lift
        sync.UseQuaternionSynchronization = true;
        sync.UseUnreliableDeltas = true;
        return part;
    }

    // Loaded by name while playing, because the rings are made in code.
    static void ShockwaveMaterial()
    {
        const string path = "Assets/Resources/Shockwave.mat";
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        if (AssetDatabase.LoadAssetAtPath<Material>(path)) return;
        var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        material.SetColor("_BaseColor", new Color(0.92f, 0.86f, 0.74f));
        material.SetFloat("_Cull", 0f);
        AssetDatabase.CreateAsset(material, path);
    }

    static GameObject Box(string name, Vector3 at, Vector3 size, Material material)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(GameObject.Find("Room").transform, false);
        box.GetComponent<MeshFilter>().sharedMesh = GridMesh(size);
        box.transform.position = at;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = material;
        box.isStatic = true;
        return box;
    }

    // A cube whose texture repeats once per metre, however big the box is.
    static Mesh GridMesh(Vector3 size)
    {
        var source = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var mesh = Object.Instantiate(source);
        mesh.name = "Box";
        Vector3[] points = mesh.vertices, normals = mesh.normals;
        var uv = new Vector2[points.Length];
        for (int i = 0; i < uv.Length; i++)
        {
            Vector3 p = Vector3.Scale(points[i], size), n = normals[i];
            uv[i] = Mathf.Abs(n.x) > 0.5f ? new Vector2(p.z, p.y) : Mathf.Abs(n.y) > 0.5f ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y);
        }
        mesh.uv = uv;
        return mesh;
    }

    static Texture2D GridTexture()
    {
        string path = MaterialFolder + "/Grid.asset";
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture != null) return texture;
        const int n = 128;
        texture = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Grid", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                bool line = x < 3 || y < 3 || x >= n - 3 || y >= n - 3;
                bool half = x == n / 2 || y == n / 2;
                float v = line ? 0.62f : half ? 0.88f : 1f;
                texture.SetPixel(x, y, new Color(v, v, v, 1f));
            }
        texture.Apply();
        AssetDatabase.CreateAsset(texture, path);
        return texture;
    }

    public static Material Mat(string name, Color color)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetTexture("_BaseMap", name == "Glove" ? null : GridTexture());
        material.SetFloat("_Smoothness", 0.15f);
        EditorUtility.SetDirty(material);
        return material;
    }
}
