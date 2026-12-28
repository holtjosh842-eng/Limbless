using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Sculpt;

/// <summary>Sculpts the characters: the monkey that players and workers share, and Lope. Nobody has legs.</summary>
public static class GorillaShapes
{
    static readonly Color Own = Paint("#FFFFFF", 1f), Pale = Paint("#C9C2B4"), White = Paint("#F4F1E8"), Black = Paint("#0B0B0E"), Mouth = Paint("#3A1014"), Tongue = Paint("#B8484C");
    static readonly Color Ash = Paint("#A4ACB4"), Soot = Paint("#17161A"), Tooth = Paint("#D6C795"), Ember = Paint("#FF9A3C");

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // ---- Monkey ----

    static float HeadRule(Vector3 p)
    {
        var q = V(Mathf.Abs(p.x), p.y, p.z);
        float d = Egg(p, V(0, 0.035f, -0.025f), V(0.128f, 0.135f, 0.135f));
        d = Join(d, Egg(p, V(0, -0.075f, 0.045f), V(0.102f, 0.082f, 0.098f)), 0.07f);
        d = Join(d, Stick(p, V(0, -0.08f, -0.03f), V(0, -0.19f, -0.05f), 0.08f, 0.09f), 0.05f); // neck
        d = Join(d, Carve(Egg(q, V(0.147f, 0.01f, -0.03f), V(0.036f, 0.056f, 0.045f)), Egg(q, V(0.172f, 0.01f, -0.012f), V(0.024f, 0.036f, 0.03f)), 0.01f), 0.014f);
        // a tuft of hair that won't lie flat
        d = Join(d, Stick(p, V(0, 0.15f, -0.02f), V(0.012f, 0.215f, -0.055f), 0.026f, 0.006f), 0.03f);
        d = Join(d, Stick(p, V(0.02f, 0.15f, -0.035f), V(0.062f, 0.19f, -0.07f), 0.022f, 0.005f), 0.025f);
        d = Join(d, Stick(p, V(-0.02f, 0.15f, -0.035f), V(-0.045f, 0.2f, -0.075f), 0.022f, 0.005f), 0.025f);
        return Carve(d, MouthRule(p), 0.008f);
    }

    // Wide at the top and round underneath: a mouth hanging open
    static float MouthRule(Vector3 p) => Mathf.Max(Egg(p, V(0, -0.068f, 0.13f), V(0.066f, 0.058f, 0.075f)), p.y + 0.066f);

    /// <summary>Zero is between the eyes and the back of the skull.</summary>
    public static Mesh Head => Get("Gorilla Head", kit =>
    {
        kit.Skin(HeadRule, p =>
        {
            var q = V(Mathf.Abs(p.x), p.y, 0f);
            float face = Join(Egg(q, V(0, -0.082f, 0), V(0.088f, 0.078f, 1f)), Egg(q, V(0.05f, 0.028f, 0), V(0.056f, 0.056f, 1f)), 0.02f);
            float pale = p.z > 0f ? Inside(face, 0.007f) : 0f;
            pale = Mathf.Max(pale, Inside(Egg(V(Mathf.Abs(p.x), p.y, p.z), V(0.172f, 0.01f, -0.012f), V(0.027f, 0.04f, 0.034f)), 0.005f)); // inside the ears
            return Color.Lerp(Color.Lerp(Own, Pale, pale), Mouth, Inside(MouthRule(p) - 0.008f, 0.005f));
        }, V(-0.21f, -0.3f, -0.2f), V(0.21f, 0.24f, 0.17f), 0.0155f);
        for (int s = -1; s <= 1; s += 2)
        {
            var socket = V(0.054f * s, 0.032f, 0.087f);
            kit.Ball(socket, Vector3.one * 0.044f, White, 16);
            kit.Ball(socket + V(-0.003f * s, 0.001f, 0.0195f), Vector3.one * 0.03f, Black, 14);
            kit.Ball(Touch(HeadRule, V(0.013f * s, -0.033f, 0.25f), Vector3.back), V(0.006f, 0.005f, 0.004f), Black, 8);
            kit.Box(V(0.0125f * s, -0.074f, 0.124f), Quaternion.Euler(-6, 0, 0), V(0.022f, 0.022f, 0.009f), White); // two big front teeth
        }
        kit.Ball(V(0, -0.117f, 0.092f), V(0.042f, 0.013f, 0.044f), Tongue, 12);
    });

    static float BodyRule(Vector3 p)
    {
        var q = V(Mathf.Abs(p.x), p.y, p.z);
        float d = Stick(p, V(0, 0.09f, 0), V(0, -0.085f, 0.005f), 0.115f, 0.14f);
        d = Join(d, Egg(q, V(0.135f, 0.115f, 0), V(0.072f, 0.07f, 0.07f)), 0.07f);
        return Join(d, Stick(p, V(0, 0.1f, 0), V(0, 0.15f, 0), 0.085f, 0.08f), 0.05f);
    }

    /// <summary>From the round end at the bottom up to the neck, about 45 cm.</summary>
    public static Mesh Body => Get("Gorilla Body", kit =>
    {
        kit.Skin(BodyRule, p => Color.Lerp(Own, Pale, p.z > 0f ? Inside(Egg(V(p.x, p.y, 0), V(0, -0.055f, 0), V(0.082f, 0.115f, 1f)), 0.007f) : 0f),
            V(-0.24f, -0.26f, -0.18f), V(0.24f, 0.33f, 0.18f), 0.021f);
        // A staff badge, clipped on crooked
        Vector3 chest = Touch(BodyRule, V(-0.072f, 0.105f, 0.3f), Vector3.back);
        Quaternion turn = Quaternion.Euler(-14, -20, 7);
        kit.Box(chest, turn, V(0.052f, 0.068f, 0.008f), White);
        kit.Box(chest + turn * V(0, 0.024f, 0.002f), turn, V(0.052f, 0.02f, 0.008f), Paint("#E08A1E"));
        kit.Box(chest + turn * V(-0.012f, -0.008f, 0.002f), turn, V(0.018f, 0.024f, 0.008f), Soot);
        kit.Box(chest + turn * V(0, 0.038f, 0.002f), turn, V(0.014f, 0.016f, 0.012f), Soot);
    });

    /// <summary>One piece of arm, one unit long and one unit thick, with round ends that fit together at the elbow.</summary>
    public static Mesh Limb => Get("Gorilla Limb", kit => kit.Lathe(Vector3.zero, Vector3.up, 12, t => Own, 1f,
        (0f, -0.2f), (0.5f, -0.16f), (0.82f, -0.09f), (0.95f, 0f), (1.04f, 0.3f), (1f, 0.7f), (1.03f, 1f), (0.9f, 1.12f), (0.55f, 1.21f), (0f, 1.25f)));

    /// <summary>Three fat fingers and a thumb on the inside. The palm is as big as a real hand, so touching things still looks right.</summary>
    public static Mesh Hand(bool left) => Get("Gorilla Hand " + (left ? "Left" : "Right"), kit =>
    {
        float Rule(Vector3 p)
        {
            if (!left) p.x = -p.x;
            float d = Egg(p, V(0, 0.002f, 0), V(0.056f, 0.03f, 0.058f));
            d = Join(d, Stick(p, V(0, 0.004f, -0.03f), V(0, 0.006f, -0.095f), 0.037f, 0.053f), 0.03f);
            for (int i = -1; i <= 1; i++)
            {
                float reach = i == 0 ? 0.01f : 0f;
                Vector3 root = V(0.034f * i, 0.002f, 0.035f), mid = V(0.042f * i, 0.005f, 0.082f + reach), tip = V(0.046f * i, -0.014f, 0.12f + reach);
                d = Join(d, Mathf.Min(Stick(p, root, mid, 0.0195f, 0.018f), Stick(p, mid, tip, 0.018f, 0.0165f)), 0.012f);
            }
            Vector3 joint = V(0.074f, -0.004f, 0.022f);
            return Join(d, Mathf.Min(Stick(p, V(0.03f, 0, -0.015f), joint, 0.021f, 0.019f), Stick(p, joint, V(0.088f, -0.014f, 0.055f), 0.019f, 0.017f)), 0.014f);
        }
        kit.Skin(Rule, p => Color.Lerp(Own, Pale, p.z > -0.05f ? Mathf.InverseLerp(-0.008f, -0.018f, p.y) : 0f), V(-0.13f, -0.07f, -0.17f), V(0.13f, 0.08f, 0.17f), 0.0112f);
    });

    // ---- Lope ----

    static float SkullRule(Vector3 p)
    {
        var q = V(Mathf.Abs(p.x), p.y, p.z);
        float d = Egg(p, V(0, 0.05f, -0.035f), V(0.118f, 0.132f, 0.13f));
        d = Join(d, Egg(p, V(0, -0.035f, 0.035f), V(0.108f, 0.05f, 0.096f)), 0.06f);
        d = Join(d, Stick(q, V(0, 0.068f, 0.085f), V(0.085f, 0.062f, 0.055f), 0.02f, 0.018f), 0.03f); // a heavy brow
        d = Join(d, Stick(p, V(0, -0.02f, -0.07f), V(0, -0.08f, -0.13f), 0.075f, 0.075f), 0.05f); // neck
        d = Join(d, Carve(Egg(q, V(0.14f, 0.055f, -0.045f), V(0.034f, 0.062f, 0.042f)), Egg(q, V(0.163f, 0.055f, -0.028f), V(0.022f, 0.044f, 0.028f)), 0.008f), 0.014f);
        return Carve(d, SocketRule(p), 0.014f);
    }

    // One dark hollow right across the face, instead of two eyes
    static float SocketRule(Vector3 p) => Egg(p, V(0, 0.018f, 0.118f), V(0.082f, 0.034f, 0.055f));

    static Color Grime(Vector3 p, Color c) => Color.Lerp(c, Soot, 0.4f * Mathf.InverseLerp(0.5f, 0.8f, Mathf.PerlinNoise(p.x * 17f + 5f, p.y * 13f + p.z * 15f + 9f)));

    /// <summary>Zero is between the eyes. The jaw is separate, so it can drop.</summary>
    public static Mesh LopeHead => Get("Lope Head", kit =>
    {
        kit.Skin(SkullRule, p =>
        {
            float x = Mathf.Abs(p.x), dark = Inside(SocketRule(p) - 0.006f, 0.008f);
            if (p.z > 0.03f && p.y < 0.01f && x < 0.09f) dark = Mathf.Max(dark, 0.85f * Mathf.InverseLerp(0.45f, 0.65f, Mathf.PerlinNoise(p.x * 55f + 3f, 1.7f))); // tar runs down from it
            if (p.y < -0.055f && p.z > -0.03f) dark = Mathf.Max(dark, Mathf.InverseLerp(-0.055f, -0.066f, p.y));
            dark = Mathf.Max(dark, 0.8f * Inside(Egg(V(x, p.y, p.z), V(0.163f, 0.055f, -0.028f), V(0.024f, 0.047f, 0.032f)), 0.005f)); // inside the ears
            return Color.Lerp(Grime(p, Ash), Soot, dark);
        }, V(-0.2f, -0.19f, -0.24f), V(0.2f, 0.22f, 0.17f), 0.0135f, 0.6f);
        for (int s = -1; s <= 1; s += 2)
        {
            kit.Ball(V(0.043f * s, 0.018f, 0.072f), Vector3.one * 0.011f, Ember, 10, 1f);
            kit.Ball(Touch(SkullRule, V(0.012f * s, -0.013f, 0.25f), Vector3.back), V(0.005f, 0.012f, 0.005f), Soot, 8);
        }
        kit.Ball(V(0, -0.088f, 0.015f), V(0.09f, 0.052f, 0.06f), Soot, 14); // throat
        Teeth(kit, -0.066f, -1f);
    });

    // Long uneven teeth that curl up at the ends into a grin
    static void Teeth(Sculpt kit, float y, float way)
    {
        for (int i = 0; i < 11; i++)
        {
            float a = (i - 5f) / 5f, tall = 0.026f + (i * 7 % 5) * 0.005f;
            Vector3 root = V(a * 0.094f, y + a * a * 0.03f - way * 0.008f, 0.121f - a * a * 0.07f), tip = root + V(-a * 0.004f, way * (tall + 0.008f), 0.004f);
            kit.Lathe(root, tip, 7, t => Color.Lerp(Paint("#7A6238"), Tooth, t * 2f), 0f, (0.0086f, 0f), (0.0096f, 0.4f), (0.0066f, 0.85f), (0f, 1f));
        }
    }

    /// <summary>Zero is the hinge.</summary>
    public static Mesh LopeJaw => Get("Lope Jaw", kit =>
    {
        float Rule(Vector3 p)
        {
            var q = V(Mathf.Abs(p.x), p.y, p.z);
            float d = Stick(q, V(0.1f, 0.01f, -0.02f), V(0.088f, -0.028f, 0.065f), 0.02f, 0.021f);
            d = Join(d, Stick(q, V(0.088f, -0.028f, 0.065f), V(0, -0.055f, 0.122f), 0.021f, 0.026f), 0.02f);
            return Join(d, Egg(p, V(0, -0.05f, 0.06f), V(0.082f, 0.012f, 0.08f)), 0.02f);
        }
        kit.Skin(Rule, p => Color.Lerp(Grime(p, Ash), Soot, Inside(Egg(p, V(0, -0.02f, 0.06f), V(0.084f, 0.034f, 0.066f)), 0.006f)), V(-0.15f, -0.11f, -0.07f), V(0.15f, 0.06f, 0.18f), 0.0135f, 0.6f);
        Teeth(kit, -0.036f, 1f);
    });

    /// <summary>Only a chest: from the torn edge at zero up to the shoulders at 0.3. It is hollow, like an empty coat.</summary>
    public static Mesh LopeBody => Get("Lope Body", kit =>
    {
        float Hollow(Vector3 p) => Egg(p, V(0, -0.02f, 0), V(0.128f, 0.17f, 0.082f));
        float Rule(Vector3 p)
        {
            var q = V(Mathf.Abs(p.x), p.y, p.z);
            float d = Egg(p, V(0, 0.17f, 0), V(0.178f, 0.23f, 0.128f));
            d = Join(d, Egg(q, V(0.075f, 0.2f, 0.06f), V(0.085f, 0.07f, 0.065f)), 0.04f); // chest muscles
            d = Join(d, Egg(q, V(0.185f, 0.285f, -0.005f), V(0.088f, 0.085f, 0.08f)), 0.07f);
            d = Join(d, Stick(p, V(0, 0.32f, 0), V(0, 0.4f, 0.04f), 0.09f, 0.08f), 0.06f);
            float round = Mathf.Atan2(p.x, p.z), torn = 0.02f + 0.022f * Mathf.Sin(round * 5f + 1f) + 0.014f * Mathf.Sin(round * 11f);
            return Carve(Carve(d, p.y - torn, 0.008f), Hollow(p), 0.006f);
        }
        kit.Skin(Rule, p => Color.Lerp(Grime(p, Ash), Soot, Mathf.Max(Inside(Hollow(p) - 0.004f, 0.006f), Mathf.InverseLerp(0.1f, 0.03f, p.y + 0.025f * Mathf.Sin(p.x * 60f + p.z * 45f)))),
            V(-0.31f, -0.06f, -0.18f), V(0.31f, 0.52f, 0.18f), 0.0175f, 0.6f);
        // a coat hanger hook, still stuck in its back
        Vector3 Hook(int i) { float a = i / 9f * 4.4f; return V(0, 0.33f - 0.055f * Mathf.Cos(a), -0.155f - 0.055f * Mathf.Sin(a)); }
        for (int i = 0; i < 9; i++) kit.Lathe(Hook(i), Hook(i + 1), 6, t => Soot, 0f, (0f, -0.1f), (0.008f, 0f), (0.008f, 1f), (0f, 1.1f));
    });

    /// <summary>One piece of a long heavy arm. The lower one is dipped in tar.</summary>
    public static Mesh LopeLimb(bool lower) => Get(lower ? "Lope Forearm" : "Lope Upper Arm", kit => kit.Lathe(Vector3.zero, Vector3.up, 12, t => lower ? Color.Lerp(Ash, Soot, Mathf.InverseLerp(0.36f, 0.56f, t)) : Ash, 0.6f,
        (0f, -0.16f), (0.5f, -0.13f), (0.84f, -0.07f), (0.95f, 0f), (1.05f, 0.2f), (1f, 0.36f), (0.95f, 0.46f), (0.9f, 0.56f), (0.9f, 0.8f), (0.98f, 1f), (0.85f, 1.1f), (0.52f, 1.18f), (0f, 1.21f)));

    public static Mesh LopeHand(bool left) => Get("Lope Hand " + (left ? "Left" : "Right"), kit =>
    {
        float m = left ? 1f : -1f;
        var fingers = new (Vector3 root, Vector3 mid, Vector3 tip)[4];
        for (int i = 0; i < 3; i++)
        {
            float x = i - 1f, reach = i == 1 ? 0.016f : 0f;
            fingers[i] = (V(x * 0.034f, 0.002f, 0.03f), V(x * 0.05f, 0.014f, 0.092f + reach), V(x * 0.062f, -0.01f, 0.142f + reach));
        }
        fingers[3] = (V(0.03f, 0, -0.012f), V(0.08f, 0.004f, 0.022f), V(0.1f, -0.01f, 0.058f));
        float Rule(Vector3 p)
        {
            p.x *= m;
            float d = Join(Egg(p, V(0, 0, 0), V(0.057f, 0.029f, 0.06f)), Stick(p, V(0, 0, -0.03f), V(0, 0, -0.09f), 0.036f, 0.046f), 0.03f);
            foreach (var (root, mid, tip) in fingers) d = Join(d, Mathf.Min(Stick(p, root, mid, 0.0185f, 0.0175f), Stick(p, mid, tip, 0.0175f, 0.013f)), 0.012f);
            return d;
        }
        kit.Skin(Rule, p => Soot, V(-0.15f, -0.07f, -0.16f), V(0.15f, 0.07f, 0.2f), 0.0112f, 0.6f);
        foreach (var (_, mid, tip) in fingers)
        {
            Vector3 way = (tip - mid).normalized, from = tip - way * 0.008f, to = tip + way * 0.034f + Vector3.down * 0.02f;
            kit.Lathe(V(from.x * m, from.y, from.z), V(to.x * m, to.y, to.z), 7, t => Tooth, 0f, (0.0125f, 0f), (0.0105f, 0.4f), (0f, 1f));
        }
    });

    static readonly Dictionary<string, Mesh> made = new Dictionary<string, Mesh>();

    static Mesh Get(string name, Action<Sculpt> build)
    {
        if (made.TryGetValue(name, out Mesh mesh) && mesh) return mesh;
        if (!AssetDatabase.IsValidFolder("Assets/Models")) AssetDatabase.CreateFolder("Assets", "Models");
        var kit = new Sculpt();
        build(kit);
        return made[name] = kit.Save("Assets/Models/" + name + ".asset");
    }
}
