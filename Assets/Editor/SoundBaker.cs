using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Mixes the game's sounds from free recordings (SoundSources folder, see SOURCES.md there) and saves them in
/// Resources/Sounds. "Name 1", "Name 2" and so on are variations of one sound. Change the recipes here and run
/// VR Game > Bake Sounds; never edit the finished files.
/// </summary>
public static class SoundBaker
{
    const int Rate = 44100;
    const string Out = "Assets/Resources/Sounds", Temp = "Assets/_SoundTemp";
    static readonly Dictionary<string, float[]> read = new Dictionary<string, float[]>();
    static readonly System.Random random = new System.Random(5);
    static HashSet<string> used;

    /// <summary>One recording in a mix. Pitch 0.5 is an octave down and twice as long. Low and high are where frequencies are cut off.</summary>
    class Layer
    {
        public string file;
        public float gain = 1f, pitch = 1f, at, from, length = 99f, low, high, fadeIn = 0.002f, fadeOut = 0.03f;
    }

    static Layer L(string file, float gain = 1f, float pitch = 1f, float at = 0f, float low = 0f, float high = 0f, float from = 0f, float length = 99f, float fadeIn = 0.002f, float fadeOut = 0.03f)
        => new Layer { file = file, gain = gain, pitch = pitch, at = at, low = low, high = high, from = from, length = length, fadeIn = fadeIn, fadeOut = fadeOut };

    [MenuItem("VR Game/Bake Sounds")]
    public static void Menu() => Debug.Log(Bake());

    public static string Bake()
    {
        read.Clear();
        used = new HashSet<string>();
        report = "";
        counts.Clear();
        // Unity reads the recordings, so they have to be in the project for a moment
        string sources = Path.GetFullPath(Application.dataPath + "/../SoundSources");
        Directory.CreateDirectory(Temp);
        foreach (string file in Directory.GetFiles(sources).Where(f => !f.EndsWith(".md"))) File.Copy(file, Temp + "/" + Path.GetFileName(file), true);
        Directory.CreateDirectory(Out);
        foreach (string old in Directory.GetFiles(Out, "*.wav")) File.Delete(old);
        AssetDatabase.Refresh();
        try { Recipes(); }
        finally { AssetDatabase.DeleteAsset(Temp); }
        AssetDatabase.Refresh();
        foreach (string path in Directory.GetFiles(Out, "*.wav"))
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(path.Replace('\\', '/'));
            bool loop = Path.GetFileName(path).StartsWith("Loop ");
            importer.forceToMono = true;
            var s = importer.defaultSampleSettings;
            s.loadType = loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = loop ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            s.quality = 0.55f;
            s.preloadAudioData = true;
            importer.defaultSampleSettings = s;
            importer.SaveAndReimport();
        }
        read.Clear();
        return report + "\nused: " + string.Join(" ", used.OrderBy(u => u));
    }

    static void Recipes()
    {
        // ---- Hands on things ----
        Set("Stone", 0.16f, new[] { L("s2_footstep_01", 1f), L("s2_hit_02", 0.35f, 1.2f, 0.09f, 900f) }, new[] { L("s2_footstep_02", 1f), L("s2_hit_02", 0.3f, 1.4f, 0.1f, 900f) }, new[] { L("s2_footstep_01", 1f, 1.15f), L("s2_wood_hit_01", 0.2f, 1.3f, 0.08f, 500f) });
        Set("Wood", 0.2f, new[] { L("wm_wood_hammer_02", 1f, 0.9f) }, new[] { L("s2_wood_hit_02", 1f, 1.1f) }, new[] { L("wm_wood_hit_05", 1f) }, new[] { L("wm_wood_hit_09", 1f, 1.1f) });
        Set("Metal", 0.2f, new[] { L("wm_metal_hit_03", 1f, 0.9f), L("s2_metal_hit_01", 0.4f, 0.9f) }, new[] { L("wm_metal_sheet_05", 1f, 0.85f) }, new[] { L("s1_metal_09", 1f, 1.1f) });
        Set("Soft", 0.13f, new[] { L("s2_footstep_02", 1f, 0.85f, 0f, 1800f) }, new[] { L("s2_footstep_01", 1f, 0.8f, 0f, 1500f) }, new[] { L("s2_footstep_wood_01", 1f, 0.9f, 0f, 700f) });

        // ---- Monsters ----
        Set("Thud", 0.24f, new[] { L("c2_stomp_01", 1f, 0.85f), L("wm_wood_hit_01", 0.18f, 1.1f) }, new[] { L("c2_stomp_01", 1f, 0.95f), L("wm_wood_hit_06", 0.16f) }, new[] { L("s2_wood_hit_01", 0.9f, 0.7f), L("wm_wood_hit_01", 0.15f, 1.3f) });
        Copy("Bot Step", "Thud");
        Set("Bot Growl", 0.25f, new[] { L("c1_monster_07", 1f, 0.72f), L("c1_monster_04", 0.6f, 0.6f, 0.05f) }, new[] { L("c2_monster_20", 1f, 0.75f) }, new[] { L("c2_grunt_07", 1f, 0.55f), L("c1_breath", 0.5f, 0.6f, 0.1f) }, new[] { L("c1_monster_04", 1f, 0.7f), L("c2_monster_09", 0.6f, 0.6f, 0.3f) });
        Set("Bot Ready", 0.25f, new[] { L("c1_roar_02", 1f, 0.72f), L("c1_monster_06", 0.6f, 0.65f) }, new[] { L("c2_roar_05", 1f, 0.8f), L("c1_monster_04", 0.5f, 0.75f) }, new[] { L("c2_roar_06", 1f, 0.75f), L("c2_grunt_09", 0.7f, 0.7f) });
        Set("Bot Leap", 0.25f, new[] { L("c2_roar_04", 1f, 0.85f), L("s2_air_02", 0.35f, 0.7f) }, new[] { L("c1_roar_03", 1f, 0.75f), L("c2_roar_04", 0.7f, 0.7f, 0.05f), L("s2_air_02", 0.35f, 0.8f) });
        Copy("Leap", "Bot Leap");
        Set("Ready", 0.22f, new[] { L("c2_grunt_06", 1f, 0.7f) }, new[] { L("c1_monster_06", 1f, 0.7f) });
        Set("Heavy Step", 0.3f, new[] { L("c2_stomp_01", 1f, 0.55f), L("s1_metal_08", 0.4f, 0.55f), L("s2_stones_01", 0.35f, 0.7f, 0.05f) }, new[] { L("c2_stomp_01", 1f, 0.6f), L("s1_metal_09", 0.35f, 0.5f), L("s2_stones_02", 0.35f, 0.75f, 0.05f) });
        Set("Grind", 0.22f, new[] { L("lp_rolling", 1f, 0.6f, 0f, 0f, 0f, 0f, 0.55f), L("s2_stones_03", 0.8f, 0.5f), L("wm_wood_squeak_01", 0.4f, 0.4f) });
        Set("Slam", 0.32f, new[] { L("s1_explosion", 1f, 0.5f), L("s1_slam_02", 1f, 0.5f), L("s2_stones_01", 0.6f, 0.6f, 0.12f), L("c2_stomp_01", 1f, 0.45f) });
        Set("Pat", 0.12f, new[] { L("c2_slime_07", 1f, 1f) }, new[] { L("sl_slime_16", 1f, 1.1f) }, new[] { L("sl_slime_04", 1f, 1f, 0f, 3000f) });
        Set("Splat", 0.25f, new[] { L("sq_impactsplat06", 1f), L("s2_hit_01", 0.6f, 0.7f, 0.04f) }, new[] { L("sq_impactsplat07", 1f), L("s2_hit_01", 0.6f, 0.65f, 0.1f) });
        Set("Chirp", 0.14f, new[] { L("s1_key_open_01", 1f, 1.2f), L("c1_weird_02", 0.6f, 1.7f, 0.1f) }, new[] { L("s1_key_open_02", 1f, 1.2f), L("c1_weird_03", 0.6f, 1.8f, 0.08f) });

        // ---- The chainsaw ----
        Set("Saw Cough", 0.24f, new[] { L("s1_machine_01", 1f, 0.62f, 0f, 2500f, 0f, 0f, 0.3f), L("x_loop", 0.8f, 1.1f, 0.06f, 0f, 0f, 0.1f, 0.4f, 0.02f, 0.25f) }, new[] { L("s1_machine_01", 1f, 0.7f, 0f, 2500f, 0f, 0f, 0.3f), L("x_loop", 0.8f, 1.25f, 0.06f, 0f, 0f, 0.4f, 0.4f, 0.02f, 0.25f) });
        Copy("Bot Saw Cough", "Saw Cough");
        Set("Saw Starts", 0.3f, new[] { L("s1_machine_01", 0.8f, 0.7f, 0f, 2500f, 0f, 0f, 0.3f), L("x_loop", 1f, 1.35f, 0.1f, 0f, 0f, 0.1f, 0.35f, 0.03f, 0.1f), L("x_loop", 1f, 1.9f, 0.32f, 0f, 0f, 0.2f, 1.1f, 0.08f, 0.35f), L("lp_machine_04", 0.35f, 1f, 0.35f, 0f, 1500f, 0f, 0.62f, 0.1f, 0.3f) });
        Copy("Bot Saw Starts", "Saw Starts");
        Loop("Saw Runs", 2.4f, 0.26f, 0.12f, L("x_loop", 1f, 1.8f), L("x_loop", 0.5f, 0.9f), L("lp_machine_04", 0.3f, 1.1f, 0f, 0f, 1500f), L("lp_machine_05", 0.16f, 0.8f, 0f, 0f, 2000f));
        Set("Saw Dies", 0.24f, new[] { L("x_loop", 1f, 1.4f, 0f, 0f, 0f, 0.1f, 0.4f, 0.02f, 0.2f), L("x_loop", 0.9f, 0.9f, 0.25f, 0f, 0f, 0.3f, 0.5f, 0.1f, 0.3f), L("x_loop", 0.7f, 0.5f, 0.6f, 0f, 0f, 0.1f, 0.3f, 0.1f, 0.5f) });
        Set("Saw Cuts", 0.28f, new[] { L("lp_machine_03", 0.7f, 0.8f), L("sq_impactsplat01", 1f), L("x_loop", 0.6f, 1.3f, 0f, 0f, 0f, 0f, 0.7f, 0.01f, 0.3f) }, new[] { L("lp_machine_05", 0.6f, 0.7f, 0f, 0f, 0f, 0f, 0.7f, 0.01f, 0.25f), L("sq_impactsplat03", 1f), L("wm_wood_breaking_01", 0.5f, 0.8f, 0.15f) });

        // ---- Bodies ----
        Set("Rip", 0.27f, new[] { L("sq_impactsplat01", 1f, 0.95f), L("wm_wood_cracking_04", 0.9f, 0.7f, 0.04f), L("wm_wood_breaking_01", 0.45f, 0.75f, 0.1f) }, new[] { L("sq_impactsplat03", 1f), L("wm_wood_cracking_02", 1f, 0.65f, 0.1f), L("sl_slime_09", 0.6f, 0.8f, 0.25f) }, new[] { L("sq_impactsplat02", 1f, 0.9f), L("wm_wood_breaking_02", 0.55f, 0.7f, 0.15f) }, new[] { L("sq_impactsplat05", 1f, 1.05f), L("wm_wood_cracking_03", 1f, 0.6f, 0.08f) });
        Set("Tearing", 0.2f, new[] { L("sl_slime_09", 1f, 0.7f), L("wm_wood_cracking_02", 0.3f, 0.5f, 0.05f) }, new[] { L("sq_impactsplat02", 0.8f, 0.6f), L("sl_slime_16", 1f, 0.6f, 0.05f) }, new[] { L("sl_slime_04", 1f, 0.55f), L("wm_wood_cracking_04", 0.35f, 0.5f, 0.08f) });
        Set("Meat Falls", 0.16f, new[] { L("sq_impactsplat06", 1f, 1.1f) }, new[] { L("sq_impactsplat07", 1f, 1.2f) }, new[] { L("sq_impactsplat08", 1f, 1.1f) }, new[] { L("sl_slime_04", 1f, 0.9f), L("sq_impactsplat05", 0.4f, 1.4f) });
        Set("Body Falls", 0.22f, new[] { L("s2_wood_hit_01", 1f, 0.65f, 0f, 700f), L("sq_impactsplat07", 0.45f, 0.9f, 0.02f) }, new[] { L("s2_hit_01", 1f, 0.6f, 0f, 900f), L("sq_impactsplat08", 0.35f, 0.9f) });
        Set("Squeal", 0.25f, new[] { L("c1_scream_01", 1f, 0.95f) }, new[] { L("c1_scream_02", 1f, 0.9f) }, new[] { L("x_female_scream_1", 1f, 1.2f) }, new[] { L("c2_die_04", 1f, 0.8f), L("c1_scream_02", 0.5f, 1.15f, 0.1f) }, new[] { L("c2_die_02", 1f, 0.9f), L("c1_scream_01", 0.6f, 0.8f, 0.05f) });
        Set("Gasp", 0.17f, new[] { L("c2_human_01", 1f, 1.12f) }, new[] { L("c2_human_02", 1f, 1.15f) }, new[] { L("c2_human_05", 1f, 1.1f) }, new[] { L("c2_human_06", 1f, 1.15f) }, new[] { L("c1_hurt_05", 1f, 1.05f) }, new[] { L("c1_ooh", 1f, 1.3f) });
        Set("Struggle", 0.15f, new[] { L("c1_hurt_03", 1f) }, new[] { L("c1_hurt_04", 1f, 1.1f) }, new[] { L("c2_human_03", 1f, 1.2f) }, new[] { L("c2_human_07", 1f, 1.2f) }, new[] { L("c1_grunt_04", 1f, 1.1f) });
        Set("Gurgle", 0.15f, new[] { L("c1_burble_01", 1f, 0.8f) }, new[] { L("c1_burble_02", 1f, 0.75f) });

        // ---- Coins ----
        Set("Coin", 0.16f, new[] { L("s1_bell_02", 1f, 1.3f), L("s1_key_open_01", 0.3f, 1.6f) }, new[] { L("s1_bell_02", 1f, 1.45f), L("s1_key_open_02", 0.3f, 1.6f) });
        Set("Buy", 0.22f, new[] { L("wm_lock_open_01", 0.7f, 1.1f, 0f, 0f, 0f, 0.4f), L("s1_bell_01", 1f, 1f, 0.12f), L("s1_bell_02", 0.7f, 1.5f, 0.3f) });
        Set("Nope", 0.2f, new[] { L("s1_spring_02", 1f, 0.8f) });

        // ---- The hunt ----
        Set("Grab", 0.18f, new[] { L("wm_lock_open_01", 0.8f, 1.2f, 0f, 0f, 0f, 0.4f), L("s2_metal_hit_01", 0.5f, 1.5f) });
        Set("Placed", 0.28f, new[] { L("wm_metal_close_01", 1f, 0.8f), L("s1_slam_04", 0.8f, 0.7f, 0.05f), L("s1_gong_02", 0.35f, 1.2f, 0.08f) });
        Set("Clunk", 0.3f, new[] { L("wm_metal_slam_01", 1f, 0.6f), L("s1_slam_02", 0.8f, 0.6f, 0.03f) });
        Set("Tick", 0.12f, new[] { L("s1_switch_01", 1f) });
        Set("Click", 0.12f, new[] { L("s2_switch_01", 1f) }, new[] { L("s2_switch_02", 1f) });
        Echo("Begin", 0.3f, 1.4f, L("horror_effect2", 1f, 1f, 0f, 0f, 0f, 0f, 4.5f, 0.005f, 2f), L("s1_gong_01", 0.7f, 0.35f));
        Echo("Lose", 0.25f, 1.8f, L("s1_gong_02", 1f, 0.45f), L("s1_gong_01", 0.8f, 0.3f, 0.7f));
        Loop("Motor", 5f, 0.16f, 0.6f, L("s2_loop_machine_01", 1f), L("lp_machine_06", 0.35f, 0.7f));

        // ---- Doors and walls ----
        Set("Shutter", 0.26f, new[] { L("lp_rolling", 1f, 1.3f, 0f, 0f, 0f, 0f, 0.6f, 0.02f, 0.1f), L("wm_metal_sheet_02", 0.35f, 0.8f), L("wm_metal_slam_01", 0.9f, 0.9f, 0.36f) }, new[] { L("lp_rolling", 1f, 1.4f, 0f, 0f, 0f, 0.1f, 0.6f, 0.02f, 0.1f), L("wm_metal_sheet_04", 0.35f, 0.8f), L("wm_metal_slam_01", 0.9f, 0.85f, 0.36f) });
        Set("Shutter Bang", 0.28f, new[] { L("wm_metal_sheet_03", 1f, 0.65f), L("s1_slam_03", 1f, 0.7f) }, new[] { L("wm_metal_sheet_01", 1f, 0.6f), L("s1_slam_02", 1f, 0.75f) }, new[] { L("wm_metal_sheet_05", 1f, 0.55f), L("s1_slam_04", 1f, 0.6f) });
        Set("Shutter Burst", 0.28f, new[] { L("wm_metal_sheet_06", 1f, 0.55f), L("wm_metal_falling_01", 0.8f, 0.75f, 0.1f), L("s1_slam_02", 1f, 0.5f), L("wm_metal_slam_01", 0.7f, 0.7f, 0.55f) });
        Set("Crumble", 0.32f, new[] { L("s1_explosion", 0.8f, 0.6f), L("s2_stones_01", 1f, 0.6f, 0.03f), L("s2_stones_02", 1f, 0.55f, 0.2f), L("s2_stones_03", 1f, 0.6f, 0.4f), L("wm_wood_falling_05", 0.5f, 0.55f, 0.1f), L("s1_slam_02", 0.7f, 0.55f) });

        // ---- Far away ----
        Echo("Drip", 0.12f, 1.1f, L("s1_plop_01", 1f, 1.3f));
        Echo("Drip", 0.12f, 1.1f, L("sl_bubble_01", 1f, 1.1f));
        Echo("Groan", 0.2f, 3f, L("c1_howl", 1f, 0.35f, 0f, 1200f));
        Echo("Groan", 0.2f, 3f, L("wm_wood_squeak_01", 1f, 0.22f, 0f, 1500f), L("wm_metal_slam_01", 0.5f, 0.4f, 1.4f, 500f));
        Echo("Groan", 0.2f, 3f, L("c1_monster_07", 1f, 0.45f, 0f, 900f));
        Echo("Groan", 0.18f, 3f, L("x_female_scream_1", 1f, 0.8f, 0f, 1100f));

        // ---- Places ----
        Loop("Air", 12f, 0.09f, 2f, L("s2_loop_ambient_04", 1f, 0.7f, 0f, 900f), L("lp_ambient_03", 0.8f, 0.8f, 0f, 600f));
        Loop("Pit", 12f, 0.09f, 2f, L("s2_loop_ambient_04", 1f, 0.75f, 0f, 1200f), L("s2_loop_machine_01", 0.4f, 0.6f, 0f, 300f), L("lp_ambient_01", 0.7f, 0.8f));
        Loop("Cold", 10f, 0.08f, 2f, L("lp_machine_11", 1f, 0.8f, 0f, 900f), L("lp_ambient_01", 0.6f, 0.6f));
        Loop("Lights", 6f, 0.05f, 1f, L("lp_machine_07", 1f, 0.5f, 0f, 2500f), L("s2_loop_machine_01", 0.3f, 1f, 0f, 250f));
        Loop("Cave", 12f, 0.08f, 2f, L("lp_ambient_01", 1f, 0.6f), L("sl_loop_water_03", 0.3f, 0.8f, 0f, 2500f), L("lp_ambient_03", 0.7f, 0.5f));
        Loop("Boilers", 10f, 0.12f, 1.5f, L("s2_loop_machine_01", 1f, 0.8f), L("lp_water_boiling", 0.7f, 0.7f), L("lp_pump_02", 0.5f, 0.6f, 0f, 1200f));
        Loop("Freight", 12f, 0.09f, 2f, L("s2_loop_construction_site", 1f, 0.6f, 0f, 700f), L("lp_ambient_03", 0.7f, 0.7f));
        Loop("Street", 14f, 0.07f, 3f, L("s2_loop_highway", 1f, 0.6f, 0f, 500f), L("lp_ambient_01", 0.4f, 1f));
        Loop("Garden", 12f, 0.08f, 2f, L("sl_loop_rain", 1f, 0.8f, 0f, 3000f), L("lp_ambient_03", 0.7f, 0.9f));
        Loop("Baths", 12f, 0.09f, 2f, L("s2_loop_water_02", 1f, 0.9f, 0f, 3000f), L("lp_pump_02", 0.3f, 0.5f, 0f, 700f));
        Loop("Chase", 14f, 0.13f, 2.5f, L("x_ambient_horror_0", 1f, 0.85f), L("horror_effect1", 0.5f, 0.7f, 0f, 1500f));
    }

    // ---- Mixing ----

    static string report;
    static readonly Dictionary<string, int> counts = new Dictionary<string, int>();
    static readonly Dictionary<string, List<float[]>> done = new Dictionary<string, List<float[]>>();

    static float[] Read(string name)
    {
        if (read.TryGetValue(name, out float[] have)) return have;
        used.Add(name);
        string path = AssetDatabase.FindAssets("t:AudioClip", new[] { Temp }).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == name);
        if (path == null) throw new Exception("No recording called " + name);
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        clip.LoadAudioData();
        var data = new float[clip.samples * clip.channels];
        clip.GetData(data, 0);
        var mono = new float[clip.samples];
        for (int i = 0; i < mono.Length; i++) for (int c = 0; c < clip.channels; c++) mono[i] += data[i * clip.channels + c] / clip.channels;
        var made = new float[(int)((long)mono.Length * Rate / clip.frequency)];
        for (int i = 0; i < made.Length; i++) made[i] = At(mono, i * (double)clip.frequency / Rate);
        // No silence at the start, or it would feel late; and all equally loud to begin with
        float loud = 0f;
        foreach (float v in made) loud = Mathf.Max(loud, Mathf.Abs(v));
        int first = Array.FindIndex(made, v => Mathf.Abs(v) > loud * 0.03f), last = Array.FindLastIndex(made, v => Mathf.Abs(v) > loud * 0.004f);
        made = made.Skip(Mathf.Max(0, first - 40)).Take(last - first + 80).Select(v => v / loud).ToArray();
        return read[name] = made;
    }

    static float At(float[] from, double p)
    {
        int i = (int)p;
        if (i < 0 || i >= from.Length - 1) return 0f;
        return Mathf.Lerp(from[i], from[i + 1], (float)(p - i));
    }

    static float[] Cut(float[] from, float hertz, bool keepLow)
    {
        if (hertz <= 0f) return from;
        float k = 1f - Mathf.Exp(-2f * Mathf.PI * hertz / Rate), a = 0f, b = 0f;
        var made = new float[from.Length];
        for (int i = 0; i < from.Length; i++) { a += k * (from[i] - a); b += k * (a - b); made[i] = keepLow ? b : from[i] - b; }
        return made;
    }

    static float[] Shape(Layer l)
    {
        float[] raw = Read(l.file);
        int start = (int)(l.from * Rate), n = Mathf.Min((int)(l.length * Rate / 1f), (int)((raw.Length - start) / l.pitch));
        var made = new float[Mathf.Max(1, n)];
        for (int i = 0; i < made.Length; i++) made[i] = At(raw, start + i * (double)l.pitch);
        made = Cut(Cut(made, l.low, true), l.high, false);
        for (int i = 0; i < made.Length; i++) made[i] *= Mathf.Clamp01(i / (l.fadeIn * Rate + 1f)) * Mathf.Clamp01((made.Length - i) / (l.fadeOut * Rate + 1f));
        return made;
    }

    static float[] Mix(Layer[] layers)
    {
        var parts = layers.Select(l => (l, data: Shape(l))).ToArray();
        var made = new float[parts.Max(p => (int)(p.l.at * Rate) + p.data.Length)];
        foreach (var (l, data) in parts)
        {
            // By how loud it feels, not by its highest point
            float level = Loudest(data);
            for (int i = 0, o = (int)(l.at * Rate); i < data.Length; i++) made[o + i] += data[i] / Mathf.Max(level, 1e-4f) * l.gain;
        }
        return made;
    }

    /// <summary>The loudest tenth of a second.</summary>
    static float Loudest(float[] data)
    {
        int window = Mathf.Min(Rate / 10, data.Length), hop = Mathf.Max(1, window / 4);
        float best = 0f;
        for (int s = 0; s + window <= data.Length; s += hop)
        {
            double sum = 0;
            for (int i = s; i < s + window; i++) sum += data[i] * data[i];
            best = Mathf.Max(best, Mathf.Sqrt((float)(sum / window)));
        }
        return best;
    }

    static void Finish(string name, float[] data, float level, bool loop)
    {
        float k = level / Mathf.Max(Loudest(data), 1e-5f);
        for (int i = 0; i < data.Length; i++)
        {
            float v = data[i] * k;
            data[i] = Mathf.Abs(v) < 0.6f ? v : Mathf.Sign(v) * (0.6f + 0.36f * (float)Math.Tanh((Mathf.Abs(v) - 0.6f) / 0.36f)); // rounds off peaks instead of breaking
        }
        string file = loop ? "Loop " + name : name + " " + (counts[name] = counts.TryGetValue(name, out int n) ? n + 1 : 1);
        using (var w = new BinaryWriter(File.Create(Out + "/" + file + ".wav")))
        {
            w.Write("RIFF".ToCharArray()); w.Write(36 + data.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(data.Length * 2);
            foreach (float v in data) w.Write((short)(Mathf.Clamp(v, -1f, 1f) * 32760f));
        }
        report += file + " " + (data.Length / (float)Rate).ToString("F2") + "s; ";
    }

    static void Set(string name, float level, params Layer[][] variations)
    {
        counts.Remove(name);
        done[name] = new List<float[]>();
        foreach (Layer[] one in variations) { float[] made = Mix(one); done[name].Add((float[])made.Clone()); Finish(name, made, level, false); }
        levels[name] = level;
    }

    static readonly Dictionary<string, float> levels = new Dictionary<string, float>();

    static void Copy(string name, string of)
    {
        counts.Remove(name);
        foreach (float[] one in done[of]) Finish(name, (float[])one.Clone(), levels[of], false);
    }

    /// <summary>As if heard in a big empty building.</summary>
    static void Echo(string name, float level, float seconds, params Layer[] layers)
    {
        if (report.IndexOf(name + " 1 ", StringComparison.Ordinal) < 0) counts.Remove(name);
        float[] dry = Mix(layers);
        var made = new float[dry.Length + (int)(seconds * 1.3f * Rate)];
        var wet = new float[made.Length];
        foreach (int delay in new[] { 1557, 1617, 1491, 1422, 1277, 1356 })
        {
            var ring = new float[delay * 2];
            float keep = Mathf.Pow(0.001f, ring.Length / (seconds * Rate)), soft = 0f;
            for (int i = 0; i < made.Length; i++)
            {
                int at = i % ring.Length;
                float v = ring[at];
                soft += 0.35f * (v - soft);
                ring[at] = (i < dry.Length ? dry[i] : 0f) + soft * keep;
                wet[i] += v / 6f;
            }
        }
        foreach (int delay in new[] { 556, 441, 341 })
        {
            var ring = new float[delay];
            for (int i = 0; i < wet.Length; i++) { float v = ring[i % delay], n = wet[i] + v * 0.5f; ring[i % delay] = n; wet[i] = v - n * 0.5f; }
        }
        for (int i = 0; i < made.Length; i++) made[i] = ((i < dry.Length ? dry[i] * 0.6f : 0f) + wet[i]) * Mathf.Clamp01((made.Length - i) / (0.3f * Rate));
        Finish(name, made, level, false);
    }

    /// <summary>Plays round and round without a join: every recording is laid end to end with soft overlaps, and so is the whole.</summary>
    static void Loop(string name, float seconds, float level, float overlap, params Layer[] layers)
    {
        int n = (int)(seconds * Rate), over = (int)(overlap * Rate);
        var made = new float[n + over];
        foreach (Layer l in layers)
        {
            float[] raw = Shape(new Layer { file = l.file, pitch = l.pitch, low = l.low, high = l.high, fadeIn = 0f, fadeOut = 0f });
            int mine = Mathf.Min(Rate / 4, raw.Length / 4), step = raw.Length - mine;
            var laid = new float[made.Length];
            for (int start = -(int)(random.NextDouble() * step * 0.5f); start < laid.Length; start += step)
                for (int i = 0; i < raw.Length; i++)
                {
                    int o = start + i;
                    if (o < 0 || o >= laid.Length) continue;
                    laid[o] += raw[i] * Mathf.Sqrt(Mathf.Clamp01(i / (float)mine)) * Mathf.Sqrt(Mathf.Clamp01((raw.Length - i) / (float)mine));
                }
            float loud = Mathf.Max(Loudest(laid), 1e-4f);
            for (int i = 0; i < made.Length; i++) made[i] += laid[i] / loud * l.gain;
        }
        for (int i = 0; i < over; i++) { float t = i / (float)over; made[i] = made[i] * Mathf.Sqrt(t) + made[n + i] * Mathf.Sqrt(1f - t); }
        Finish(name, made.Take(n).ToArray(), level, true);
    }
}
