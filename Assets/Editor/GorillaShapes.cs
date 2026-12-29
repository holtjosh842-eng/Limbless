using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Sculpt;

/// <summary>Sculpts the characters: the monkey that players and workers share, and Lope. Nobody has legs.</summary>
public static class GorillaShapes
{
    static readonly Color Own = Paint("#FFFFFF", 1f), Black = Paint("#0B0B0E"), Mouth = Paint("#14090A");
    static readonly Color Ash = Paint("#AEBBC4"), Raw = Paint("#5E0B0E"), Wet = Paint("#8E1216"), Deep = Paint("#2B0406"), Soot = Paint("#17161A"), Tooth = Paint("#E6DCC0"), Ember = Paint("#FF9A3C");

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // ---- Monkey ----

    static readonly Color Plush = Paint("#A9A8AC"), Eyeball = Paint("#E8E4D8"), Gum = Paint("#7C2F38"), White2 = Paint("#E4DCC4");

    static float HeadRule(Vector3 p)
    {
        var q = V(Mathf.Abs(p.x), p.y, p.z);
        float d = Egg(p, V(0, 0.045f, -0.035f), V(0.112f, 0.122f, 0.126f));
        d = Join(d, Egg(p, V(0, -0.058f, 0.058f), V(0.08f, 0.064f, 0.078f)), 0.055f); // muzzle
        d = Join(d, Egg(q, V(0.044f, 0.05f, 0.07f), V(0.046f, 0.034f, 0.036f)), 0.03f); // soft brow
        d = Join(d, Egg(p, V(0, -0.02f, 0.125f), V(0.026f, 0.016f, 0.018f)), 0.02f); // nose
        d = Join(d, Stick(p, V(0, -0.05f, -0.05f), V(0, -0.17f, -0.07f), 0.086f, 0.095f), 0.055f); // neck
        d = Join(d, Carve(Egg(q, V(0.125f, 0.012f, -0.035f), V(0.026f, 0.044f, 0.034f)), Egg(q, V(0.143f, 0.012f, -0.022f), V(0.015f, 0.028f, 0.021f)), 0.007f), 0.01f); // ears
        // a curl of hair that won't lie down
        d = Join(d, Mathf.Min(Stick(p, V(0, 0.155f, -0.02f), V(0.004f, 0.195f, -0.036f), 0.024f, 0.017f), Stick(p, V(0.004f, 0.195f, -0.036f), V(0.03f, 0.215f, -0.03f), 0.017f, 0.008f)), 0.025f);
        d = Carve(d, SocketsRule(p), 0.01f);
        return Carve(d, GapeRule(p), 0.008f);
    }

    static float SocketsRule(Vector3 p) => Egg(V(Mathf.Abs(p.x), p.y, p.z), V(0.043f, 0.024f, 0.112f), V(0.0285f, 0.029f, 0.03f));

    // The mouth hangs open, lower on one side
    static float GapeRule(Vector3 p) => Egg(V(p.x, p.y + 0.082f + p.x * 0.05f - p.x * p.x * 2.5f, p.z), V(0, 0, 0.13f), V(0.05f, 0.0175f, 0.06f));

    /// <summary>Zero is between the eyes and the back of the skull.</summary>
    public static Mesh Head => Get("Gorilla Head", kit =>
    {
        kit.Skin(HeadRule, p =>
        {
            var q = V(Mathf.Abs(p.x), p.y, 0f);
            float face = Join(Egg(q, V(0, -0.064f, 0), V(0.078f, 0.07f, 1f)), Egg(q, V(0.042f, 0.026f, 0), V(0.047f, 0.046f, 1f)), 0.035f);
            float grey = p.z > 0.015f ? Inside(face, 0.007f) : 0f;
            grey = Mathf.Max(grey, Inside(Egg(V(Mathf.Abs(p.x), p.y, p.z), V(0.136f, 0.012f, -0.026f), V(0.024f, 0.04f, 0.031f)), 0.004f));
            Color c = Thin(Own, Plush, grey);
            return Color.Lerp(c, Mouth, Mathf.Max(Inside(SocketsRule(p) - 0.002f, 0.004f) * 0.8f, Inside(GapeRule(p) - 0.002f, 0.004f)));
        }, V(-0.19f, -0.28f, -0.22f), V(0.19f, 0.23f, 0.18f), 0.0135f);
        for (int s = -1; s <= 1; s += 2)
        {
            // Wide open, and one pupil is bigger than the other
            var eye = V(0.043f * s, 0.024f, 0.083f);
            kit.Ball(eye, Vector3.one * 0.0268f, Eyeball, 22);
            Vector3 look = V(-0.12f * s, -0.02f, 1f).normalized;
            float pupil = s > 0 ? 0.0165f : 0.0115f;
            kit.Ball(eye + look * 0.0188f, V(pupil, pupil, 0.0092f), Black, 22);
            kit.Ball(eye + look * 0.0268f + V(0.0045f, 0.006f, -0.001f), Vector3.one * 0.0032f, Eyeball, 6, 0.6f);
            kit.Ball(Touch(HeadRule, V(0.011f * s, -0.018f, 0.25f), Vector3.back) - V(0, 0, 0.0025f), V(0.0065f, 0.005f, 0.004f), Black, 8);
        }
        kit.Ball(V(0, -0.099f, 0.088f), V(0.034f, 0.01f, 0.03f), Gum, 12); // tongue
        for (int i = 0; i < 6; i++)
        {
            float a = (i - 2.5f) / 2.5f;
            Vector3 root = V(a * 0.034f, -0.0655f - a * 0.0017f + a * a * 0.0028f, 0.127f - a * a * 0.018f);
            kit.Lathe(root, root + V(0, i == 1 ? -0.006f : -0.0125f, 0.001f), 8, t => White2, 0f, (0.0062f, 0f), (0.0068f, 0.7f), (0.005f, 1f), (0f, 1.02f)); // one is chipped
        }
    });

    // From fur to skin. Halfway would look pale, because fur is stored as white, so that part is darkened.
    static Color Thin(Color fur, Color skin, float t)
    {
        Color c = Color.Lerp(fur, skin, t);
        float k = 1f - 2f * t * (1f - t);
        return new Color(c.r * k, c.g * k, c.b * k, c.a);
    }

    static float BodyRule(Vector3 p)
    {
        var q = V(Mathf.Abs(p.x), p.y, p.z);
        float d = Stick(p, V(0, 0.08f, -0.005f), V(0, -0.095f, 0), 0.135f, 0.112f);
        d = Join(d, Egg(p, V(0, -0.035f, 0.03f), V(0.118f, 0.135f, 0.112f)), 0.05f); // round belly
        d = Join(d, Egg(q, V(0.135f, 0.12f, -0.005f), V(0.084f, 0.084f, 0.084f)), 0.065f); // shoulders
        d = Join(d, Egg(q, V(0.07f, 0.05f, -0.07f), V(0.08f, 0.11f, 0.06f)), 0.05f); // back
        return Join(d, Stick(p, V(0, 0.1f, -0.01f), V(0, 0.15f, 0), 0.095f, 0.09f), 0.05f);
    }

    /// <summary>From the round end at the bottom up to the neck, about 45 cm.</summary>
    public static Mesh Body => Get("Gorilla Body", kit =>
    {
        kit.Skin(BodyRule, p => Thin(Own, Plush, p.z > 0f ? Inside(Egg(V(p.x, p.y, 0), V(0, -0.02f, 0), V(0.096f, 0.128f, 1f)), 0.008f) : 0f),
            V(-0.25f, -0.24f, -0.19f), V(0.25f, 0.28f, 0.19f), 0.0175f);
    });

    static readonly Color Blood = Paint("#A00808"), Flesh = Paint("#7A0E0C");

    /// <summary>A drop of blood, about one unit in radius.</summary>
    public static Mesh Drop => Get("Blood Drop", kit => kit.Skin(p => Join(Egg(p, Vector3.zero, V(0.7f, 0.65f, 0.8f)), Egg(p, V(0.2f, 0.1f, -0.7f), V(0.35f, 0.35f, 0.6f)), 0.3f), p => Blood, -1.5f * Vector3.one, 1.5f * Vector3.one, 0.34f, 0f));

    /// <summary>A splash on the floor, flat, about one unit in radius.</summary>
    public static Mesh Splash => Get("Blood Splash", kit => kit.Skin(p =>
    {
        float a = Mathf.Atan2(p.z, p.x), r = 0.72f + 0.16f * Mathf.Sin(a * 5f + 1f) + 0.1f * Mathf.Sin(a * 9f + 2f);
        float d = Egg(p, Vector3.zero, V(r, 0.12f, r));
        d = Mathf.Min(d, Egg(p, V(1.05f, 0, 0.35f), V(0.16f, 0.1f, 0.13f)));
        return Mathf.Min(d, Egg(p, V(-0.75f, 0, -0.85f), V(0.13f, 0.1f, 0.17f)));
    }, p => Blood, V(-1.3f, -0.2f, -1.3f), V(1.3f, 0.2f, 1.3f), 0.11f, 0f));

    /// <summary>Where something came off: raw, ragged and wet, with bone sticking out. Forward is outwards, one unit in radius.</summary>
    public static Mesh Stump => Get("Stump", kit =>
    {
        kit.Skin(p =>
        {
            float a = Mathf.Atan2(p.y, p.x), r = 1.02f + 0.09f * Mathf.Sin(a * 6f) + 0.06f * Mathf.Sin(a * 11f + 1f);
            float d = Egg(p, V(0, 0, -0.1f), V(r, r, 0.42f));
            for (int i = 0; i < 5; i++) // torn strands
            {
                float b = i * 1.257f + 0.4f;
                var root = V(Mathf.Cos(b) * 0.7f, Mathf.Sin(b) * 0.7f, 0.05f);
                d = Join(d, Stick(p, root, root * 1.1f + V(0, -0.12f, 0.35f + 0.15f * (i % 3)), 0.16f, 0.06f), 0.12f);
            }
            return d;
        }, p => Color.Lerp(Blood, Flesh, 0.5f + 0.5f * Mathf.Sin(p.x * 9f + Mathf.Sin(p.y * 7f) * 2f)), -1.35f * Vector3.one, 1.35f * Vector3.one, 0.17f, 0f);
        kit.Lathe(V(0, 0, -0.1f), V(0.04f, 0.03f, 0.75f), 8, t => Color.Lerp(Paint("#D8C6A8"), Blood, t < 0.45f ? 0.75f : 0.1f), 0f, (0.3f, 0f), (0.24f, 0.5f), (0.3f, 0.85f), (0.17f, 1f), (0.12f, 0.86f), (0f, 0.8f));
    });

    /// <summary>Furry in the player's colour, grey underneath. Three thick fingers and a thumb on the inside. The palm is as big as a real hand, so touching things still looks right.</summary>
    public static Mesh Hand(bool left) => Get("Gorilla Hand " + (left ? "Left" : "Right"), kit =>
    {
        float m = left ? 1f : -1f;
        var fingers = new (Vector3 root, Vector3 mid, Vector3 tip)[4];
        for (int i = 0; i < 3; i++)
        {
            float x = i - 1f, reach = i == 1 ? 0.01f : 0f;
            fingers[i] = (V(0.033f * x, 0.002f, 0.032f), V(0.04f * x, 0.009f, 0.08f + reach), V(0.043f * x, -0.013f, 0.118f + reach));
        }
        fingers[3] = (V(0.028f, 0, -0.012f), V(0.07f, -0.002f, 0.022f), V(0.083f, -0.013f, 0.054f));
        float Rule(Vector3 p)
        {
            p.x *= m;
            float d = Egg(p, V(0, 0.002f, 0.006f), V(0.052f, 0.029f, 0.052f));
            d = Join(d, Stick(p, V(0, 0.002f, -0.02f), V(0, 0.001f, -0.036f), 0.03f, 0.026f), 0.02f);
            foreach (var (root, mid, tip) in fingers)
            {
                d = Join(d, Mathf.Min(Stick(p, root, mid, 0.0175f, 0.0155f), Stick(p, mid, tip, 0.0155f, 0.0135f)), 0.01f);
                d = Join(d, (p - mid).magnitude - 0.0185f, 0.008f); // knuckles
            }
            return d;
        }
        kit.Skin(Rule, p => Thin(Own, Plush, Mathf.InverseLerp(-0.004f, -0.014f, p.y)), V(-0.12f, -0.06f, -0.1f), V(0.12f, 0.07f, 0.16f), 0.0098f, 1f);
    });

    // ---- Lope ----

    static float SkullRule(Vector3 p)
    {
        var q = V(Mathf.Abs(p.x), p.y, p.z);
        float d = Egg(p, V(0, 0.05f, -0.035f), V(0.118f, 0.132f, 0.13f));
        d = Join(d, Egg(p, V(0, -0.035f, 0.035f), V(0.108f, 0.05f, 0.096f)), 0.06f);
        d = Join(d, Stick(q, V(0, 0.068f, 0.085f), V(0.085f, 0.062f, 0.055f), 0.02f, 0.018f), 0.03f); // a heavy brow
        d = Join(d, Stick(p, V(0, -0.02f, -0.07f), V(0, -0.08f, -0.13f), 0.075f, 0.075f), 0.05f); // neck
        d = Join(d, Carve(Egg(q, V(0.158f, 0.05f, -0.045f), V(0.046f, 0.078f, 0.05f)), Egg(q, V(0.186f, 0.05f, -0.02f), V(0.03f, 0.056f, 0.036f)), 0.008f), 0.014f); // big round ears
        return Carve(d, SocketRule(p), 0.014f);
    }

    // One dark hollow right across the face, instead of two eyes
    static float SocketRule(Vector3 p) => Egg(p, V(0, 0.018f, 0.118f), V(0.082f, 0.034f, 0.055f));

    // Pale skin, gone blotchy, with old and new blood smeared over it
    static Color Grime(Vector3 p, Color c)
    {
        c = Color.Lerp(c, Soot, 0.35f * Mathf.InverseLerp(0.5f, 0.8f, Mathf.PerlinNoise(p.x * 17f + 5f, p.y * 13f + p.z * 15f + 9f)));
        float smear = Mathf.InverseLerp(0.52f, 0.62f, Mathf.PerlinNoise(p.x * 11f + 31f, p.y * 6f + p.z * 9f + 17f) + 0.12f * (Mathf.PerlinNoise(p.x * 60f, p.y * 50f + p.z * 50f) - 0.5f));
        return Color.Lerp(c, Color.Lerp(Raw, Wet, Mathf.PerlinNoise(p.x * 30f, p.y * 30f)), 0.92f * smear);
    }

    /// <summary>Zero is between the eyes. The jaw is separate, so it can drop.</summary>
    public static Mesh LopeHead => Get("Lope Head", kit =>
    {
        kit.Skin(SkullRule, p =>
        {
            float x = Mathf.Abs(p.x), dark = Inside(SocketRule(p) - 0.006f, 0.008f);
            if (p.z > 0.03f && p.y < 0.01f && x < 0.09f) dark = Mathf.Max(dark, 0.85f * Mathf.InverseLerp(0.45f, 0.65f, Mathf.PerlinNoise(p.x * 55f + 3f, 1.7f))); // it runs down from there
            if (p.y < -0.055f && p.z > -0.03f) dark = Mathf.Max(dark, Mathf.InverseLerp(-0.055f, -0.066f, p.y));
            float red = Inside(Egg(V(x, p.y, p.z), V(0.186f, 0.05f, -0.02f), V(0.033f, 0.06f, 0.041f)), 0.005f); // inside the ears
            red = Mathf.Max(red, p.z > 0f ? Inside(Egg(p, V(0, -0.062f, 0.1f), V(0.112f, 0.034f, 0.09f)), 0.012f) : 0f); // round the mouth
            Color c = Color.Lerp(Grime(p, Ash), Wet, 0.9f * red);
            return Color.Lerp(c, p.y < -0.04f ? Deep : Soot, dark);
        }, V(-0.23f, -0.19f, -0.24f), V(0.23f, 0.22f, 0.17f), 0.0135f, 0.6f);
        for (int s = -1; s <= 1; s += 2)
        {
            kit.Ball(V(0.043f * s, 0.018f, 0.072f), Vector3.one * 0.011f, Ember, 10, 1f);
            kit.Ball(Touch(SkullRule, V(0.012f * s, -0.013f, 0.25f), Vector3.back), V(0.005f, 0.012f, 0.005f), Soot, 8);
        }
        kit.Ball(V(0, -0.088f, 0.015f), V(0.09f, 0.052f, 0.06f), Deep, 14); // throat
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
        kit.Skin(Rule, p => Color.Lerp(Color.Lerp(Grime(p, Ash), Wet, 0.9f * Mathf.InverseLerp(-0.055f, -0.02f, p.y + p.x * p.x * -2f)), Deep, Inside(Egg(p, V(0, -0.02f, 0.06f), V(0.084f, 0.034f, 0.066f)), 0.006f)), V(-0.15f, -0.11f, -0.07f), V(0.15f, 0.06f, 0.18f), 0.0135f, 0.6f);
        Teeth(kit, -0.036f, 1f);
    });

    /// <summary>Only a chest: from the torn edge at zero up to the shoulders at 0.3. It is hollow, like an empty coat.</summary>
    public static Mesh LopeBody => Get("Lope Body", kit => Chest(kit, false));
    public static Mesh SplutterBody => Get("Splutter Body", kit => Chest(kit, true));

    static void Chest(Sculpt kit, bool apron)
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
        Color Rubber(Vector3 p)
        {
            Color c = Color.Lerp(Paint("#C9A21E"), Paint("#6E5510"), Mathf.PerlinNoise(p.x * 14f + 3f, p.y * 14f));
            float splash = Mathf.InverseLerp(0.5f, 0.58f, Mathf.PerlinNoise(p.x * 15f + 8f, p.y * 9f + 2f));
            return Color.Lerp(c, Wet, 0.95f * splash);
        }
        kit.Skin(Rule, p =>
        {
            Color c = Color.Lerp(Grime(p, Ash), Raw, Mathf.Max(Inside(Hollow(p) - 0.004f, 0.006f), Mathf.InverseLerp(0.15f, 0.05f, p.y + 0.025f * Mathf.Sin(p.x * 60f + p.z * 45f))));
            if (!apron || Hollow(p) < 0.004f) return c;
            bool front = p.z > -0.03f && p.y < 0.27f && Mathf.Abs(p.x) < 0.15f, strap = Mathf.Abs(Mathf.Abs(p.x) - 0.095f) < 0.02f && p.y >= 0.2f, band = Mathf.Abs(p.y - 0.13f) < 0.016f;
            return front || strap || band ? Rubber(p) : c;
        },
            V(-0.31f, -0.06f, -0.18f), V(0.31f, 0.52f, 0.18f), 0.0175f, 0.6f);
        // a coat hanger hook, still stuck in its back
        Vector3 Hook(int i) { float a = i / 9f * 4.4f; return V(0, 0.33f - 0.055f * Mathf.Cos(a), -0.155f - 0.055f * Mathf.Sin(a)); }
        for (int i = 0; i < 9 && !apron; i++) kit.Lathe(Hook(i), Hook(i + 1), 6, t => Soot, 0f, (0f, -0.1f), (0.008f, 0f), (0.008f, 1f), (0f, 1.1f));
    }

    // ---- Splutter ----

    static readonly Color Rust = Paint("#6B3A22"), Iron = Paint("#4B5157"), Mustard = Paint("#D09A16");

    /// <summary>A bald pale head behind a welding mask. Somebody has painted a smile on it.</summary>
    public static Mesh SplutterHead => Get("Splutter Head", kit =>
    {
        kit.Skin(SkullRule, p => Color.Lerp(Grime(p, Ash), Wet, 0.9f * Inside(Egg(V(Mathf.Abs(p.x), p.y, p.z), V(0.186f, 0.05f, -0.02f), V(0.033f, 0.06f, 0.041f)), 0.005f)), V(-0.23f, -0.19f, -0.24f), V(0.23f, 0.22f, 0.17f), 0.0145f, 0.6f);
        float Mask(Vector3 p)
        {
            var c = V(0, -0.005f, 0.025f);
            float shell = Egg(p, c, V(0.143f, 0.168f, 0.142f));
            float slit = Mathf.Max(Mathf.Max(Mathf.Abs(p.x) - 0.075f, Mathf.Abs(p.y - 0.035f) - 0.019f), 0.1f - p.z);
            return Carve(Carve(shell, p.z - 0.02f, 0.004f), slit, 0.004f);
        }
        kit.Skin(Mask, p =>
        {
            Color c = Color.Lerp(Iron, Rust, Mathf.InverseLerp(0.35f, 0.65f, Mathf.PerlinNoise(p.x * 22f + 6f, p.y * 22f + 1f)));
            float smile = Mathf.Abs(p.y + 0.082f - p.x * p.x * 7f);
            bool paint = p.z > 0.05f && Mathf.Abs(p.x) < 0.085f && (smile < 0.0095f || (Mathf.Abs(Mathf.Repeat(p.x + 0.011f, 0.022f) - 0.011f) < 0.0035f && smile < 0.026f));
            return paint ? Paint("#E9E2CF") : c;
        }, V(-0.16f, -0.19f, 0.005f), V(0.16f, 0.18f, 0.18f), 0.0085f, 0f);
        kit.Box(V(0, 0.035f, 0.125f), Quaternion.identity, V(0.16f, 0.04f, 0.01f), Paint("#FF6A1A"), 1f); // light behind the slit
        for (int s = -1; s <= 1; s += 2) kit.Ball(V(0.137f * s, 0.035f, 0.02f), V(0.016f, 0.026f, 0.026f), Black, 12);
    });

    /// <summary>Zero is the palm, the blade points forward.</summary>
    public static Mesh Chainsaw => Get("Chainsaw", kit =>
    {
        Color grey = Paint("#8D959B");
        kit.Box(V(0, 0.005f, 0.09f), Quaternion.identity, V(0.13f, 0.15f, 0.27f), Mustard);
        kit.Box(V(0, 0.085f, 0.06f), Quaternion.Euler(6, 0, 0), V(0.1f, 0.035f, 0.18f), Mustard * 0.6f);
        kit.Box(V(0.072f, 0.01f, 0.1f), Quaternion.identity, V(0.025f, 0.1f, 0.17f), Iron);
        kit.Lathe(V(0.08f, -0.03f, 0.03f), V(0.12f, -0.05f, -0.05f), 9, t => Black, 0f, (0f, 0f), (0.02f, 0.01f), (0.02f, 1f), (0.014f, 1f), (0f, 0.9f)); // exhaust
        for (int i = 0; i < 3; i++) kit.Box(V(-0.068f, -0.03f + i * 0.028f, 0.15f), Quaternion.identity, V(0.01f, 0.012f, 0.1f), Black);
        Vector3[] bow = { V(-0.075f, 0.02f, 0.2f), V(-0.07f, 0.15f, 0.21f), V(0.07f, 0.15f, 0.21f), V(0.075f, 0.02f, 0.2f) };
        for (int i = 0; i < 3; i++) kit.Lathe(bow[i], bow[i + 1], 8, t => Black, 0f, (0f, -0.08f), (0.013f, -0.02f), (0.013f, 1.02f), (0f, 1.08f));
        kit.Box(V(0, -0.0f, 0.53f), Quaternion.identity, V(0.012f, 0.074f, 0.62f), grey); // the blade
        kit.Ball(V(0, 0f, 0.84f), V(0.006f, 0.037f, 0.037f), grey, 16);
        kit.Box(V(0, 0f, 0.5f), Quaternion.identity, V(0.0135f, 0.02f, 0.4f), Wet);
        for (int i = 0; i < 9; i++) kit.Ball(V(0.0065f * (i % 2 == 0 ? 1 : -1), 0.022f * Mathf.Sin(i * 2.1f), 0.3f + i * 0.06f), V(0.002f, 0.014f + 0.006f * (i % 3), 0.02f), Wet, 8);
        var red = Paint("#E01B16");
        kit.Lathe(Splutter.Handle + V(0, 0, -0.045f), Splutter.Handle + V(0, 0, 0.045f), 10, t => red, 0f, (0f, 0f), (0.017f, 0.05f), (0.013f, 0.5f), (0.017f, 0.95f), (0f, 1f));
        kit.Ball(Splutter.Handle + V(0.03f, -0.01f, 0), V(0.012f, 0.012f, 0.012f), Black, 8);
    });

    /// <summary>One side of the chain: teeth, six centimetres apart.</summary>
    public static Mesh Chain => Get("Chain", kit =>
    {
        for (int i = 0; i < 10; i++)
        {
            float z = 0.25f + i * 0.06f;
            kit.Box(V(0, 0.04f, z), Quaternion.identity, V(0.016f, 0.012f, 0.045f), Black);
            kit.Box(V(0, 0.052f, z + 0.008f), Quaternion.Euler(-28f, 0, 0), V(0.012f, 0.02f, 0.02f), i % 3 == 0 ? Wet : Paint("#C6CCD0"));
        }
    });

    /// <summary>A short thick neck, one unit long and one thick.</summary>
    public static Mesh LopeNeck => Get("Lope Neck", kit => kit.Lathe(Vector3.zero, Vector3.up, 12, t => Ash, 0.6f, (1.1f, 0f), (1f, 0.3f), (1f, 0.7f), (1f, 1f)));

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
            float d = Join(Egg(p, V(0, 0, 0), V(0.057f, 0.029f, 0.06f)), Stick(p, V(0, 0, -0.03f), V(0, 0, -0.055f), 0.036f, 0.034f), 0.03f);
            foreach (var (root, mid, tip) in fingers) d = Join(d, Mathf.Min(Stick(p, root, mid, 0.0185f, 0.0175f), Stick(p, mid, tip, 0.0175f, 0.013f)), 0.012f);
            return d;
        }
        kit.Skin(Rule, p => Color.Lerp(Raw, Deep, Mathf.PerlinNoise(p.x * 35f + 4f, p.z * 28f + 8f) * 0.8f + (p.z > 0.09f ? 0.25f : 0f)), V(-0.15f, -0.07f, -0.16f), V(0.15f, 0.07f, 0.2f), 0.0112f, 0.6f);
        foreach (var (_, mid, tip) in fingers)
        {
            Vector3 way = (tip - mid).normalized, from = tip - way * 0.008f, to = tip + way * 0.05f + Vector3.down * 0.026f;
            kit.Lathe(V(from.x * m, from.y, from.z), V(to.x * m, to.y, to.z), 7, t => Black, 0f, (0.0135f, 0f), (0.0112f, 0.4f), (0f, 1f));
        }
    });

    // ---- Hats: one for each place in the room, so friends can tell each other apart ----

    public const int Hats = 16;
    static readonly Color Orange = Paint("#F2641A"), Chalk = Paint("#EFEDE4"), Tin = Paint("#8F99A0"), Clay = Paint("#B5562F"), Sprout = Paint("#4FA53A"), Gold = Paint("#EBB52B"), Wool = Paint("#C42B4B"), Wool2 = Paint("#F0D9A8"), Hard = Paint("#F0C419"), Shade = Paint("#E8CFA0"), Sky = Paint("#2F7BD9"), Bone = Paint("#E9DDBF"), Night = Paint("#3A2A78"), Duck = Paint("#F7C61D"), Icing = Paint("#F3A8C4"), Sponge = Paint("#9A6236"), Wooden = Paint("#A9713B");

    /// <summary>In the same place as the head: zero is between the eyes.</summary>
    public static Mesh Hat(int which) => Get("Hat " + which, kit =>
    {
        var on = V(0, 0.115f, -0.035f); // where it sits
        void Turned(Vector3 from, Func<float, Color> paint, float fur, params (float r, float t)[] outline) => kit.Lathe(from, from + Vector3.up, 20, paint, fur, outline);
        switch (which)
        {
            case 0: // a traffic cone
                kit.Box(on + V(0, 0.012f, 0), Quaternion.Euler(0, 12, 0), V(0.27f, 0.022f, 0.27f), Orange);
                Turned(on, t => (t > 0.1f && t < 0.155f) || (t > 0.2f && t < 0.235f) ? Chalk : Orange, 0f, (0.105f, 0.02f), (0.079f, 0.1f), (0.078f, 0.101f), (0.061f, 0.155f), (0.06f, 0.156f), (0.046f, 0.2f), (0.045f, 0.201f), (0.034f, 0.235f), (0.033f, 0.236f), (0.022f, 0.29f), (0.012f, 0.3f), (0f, 0.3f));
                break;
            case 1: // a cooking pot
                Turned(on, t => Tin, 0f, (0.13f, -0.03f), (0.136f, -0.02f), (0.128f, -0.01f), (0.128f, 0.11f), (0.118f, 0.125f), (0f, 0.128f));
                kit.Lathe(on + V(0.12f, 0.01f, 0), on + V(0.31f, 0.045f, 0.02f), 8, t => Black, 0f, (0f, 0f), (0.012f, 0.02f), (0.013f, 0.6f), (0.016f, 0.95f), (0f, 1f));
                break;
            case 2: // a flower pot, still in use
                Turned(on, t => t > 0.142f ? Mouth : Clay, 0f, (0.1f, -0.02f), (0.118f, 0.1f), (0.134f, 0.102f), (0.136f, 0.15f), (0.118f, 0.15f), (0.112f, 0.144f), (0f, 0.146f));
                kit.Lathe(on + V(0, 0.14f, 0), on + V(0.012f, 0.23f, 0), 7, t => Sprout, 0f, (0.008f, 0f), (0.006f, 1f), (0f, 1.02f));
                kit.Ball(on + V(0.045f, 0.24f, 0.004f), V(0.045f, 0.012f, 0.024f), Sprout, 12); kit.Ball(on + V(-0.03f, 0.226f, -0.004f), V(0.042f, 0.012f, 0.022f), Sprout, 12);
                break;
            case 3: // a paper crown
                for (int i = 0; i < 9; i++)
                {
                    Quaternion q = Quaternion.Euler(0, i * 40f, 0);
                    kit.Box(on + q * V(0, 0.02f, 0.118f), q, V(0.088f, 0.07f, 0.006f), Gold);
                    kit.Lathe(on + q * V(0, 0.05f, 0.119f), on + q * V(0, 0.125f, 0.13f), 4, t => Gold, 0f, (0.042f, 0f), (0f, 1f));
                    kit.Ball(on + q * V(0, 0.128f, 0.13f), Vector3.one * 0.011f, i % 3 == 0 ? Wool : i % 3 == 1 ? Sky : Sprout, 8);
                }
                break;
            case 4: // knitted, with a bobble over each ear
                Turned(on, t => Mathf.Repeat(t, 0.05f) < 0.025f ? Wool : Wool2, 0.8f, (0.124f, -0.045f), (0.137f, -0.035f), (0.137f, -0.005f), (0.126f, 0f), (0.122f, 0.026f), (0.114f, 0.05f), (0.098f, 0.075f), (0.07f, 0.098f), (0.036f, 0.112f), (0f, 0.116f));
                for (int s = -1; s <= 1; s += 2) kit.Skin(p => (p - (on + V(0.1f * s, 0.12f, 0))).magnitude - 0.045f, p => Wool2, on + V(0.1f * s - 0.06f, 0.06f, -0.06f), on + V(0.1f * s + 0.06f, 0.18f, 0.06f), 0.0145f);
                break;
            case 5: // a hard hat with a lamp
                Turned(on, t => Hard, 0f, (0.165f, -0.012f), (0.167f, -0.004f), (0.132f, 0.004f), (0.13f, 0.03f), (0.116f, 0.07f), (0.084f, 0.1f), (0.04f, 0.115f), (0f, 0.118f));
                kit.Box(on + V(0, 0.075f, 0), Quaternion.identity, V(0.028f, 0.1f, 0.2f), Hard);
                kit.Lathe(on + V(0, 0.045f, 0.115f), on + V(0, 0.05f, 0.155f), 12, t => Black, 0f, (0.026f, 0f), (0.032f, 1f), (0f, 1f));
                kit.Ball(on + V(0, 0.05f, 0.153f), V(0.026f, 0.026f, 0.01f), Chalk, 12, 1f);
                break;
            case 6: // a lampshade
                Turned(on, t => t < -0.045f || t > 0.115f ? Wool : Shade, 0f, (0.19f, -0.06f), (0.187f, -0.045f), (0.186f, -0.0449f), (0.112f, 0.115f), (0.111f, 0.1151f), (0.106f, 0.13f), (0.05f, 0.131f), (0f, 0.128f));
                kit.Lathe(on + V(0, 0.12f, 0), on + V(0, 0.165f, 0), 8, t => Gold, 0f, (0.01f, 0f), (0.014f, 0.6f), (0.01f, 1f), (0f, 1.05f));
                break;
            case 8: // a sink plunger, stuck fast
                Turned(on, t => Wool, 0f, (0.108f, 0.005f), (0.114f, 0.012f), (0.112f, 0.03f), (0.09f, 0.075f), (0.045f, 0.1f), (0.026f, 0.115f), (0.024f, 0.14f), (0f, 0.142f));
                kit.Lathe(on + V(0, 0.13f, 0), on + V(0.02f, 0.4f, -0.015f), 10, t => Wooden, 0f, (0.013f, 0f), (0.013f, 0.96f), (0.008f, 1f), (0f, 1f));
                break;
            case 9: // a toaster, with toast
                kit.Box(on + V(0, 0.075f, 0), Quaternion.identity, V(0.27f, 0.15f, 0.17f), Tin);
                kit.Box(on + V(0, 0.005f, 0), Quaternion.identity, V(0.28f, 0.02f, 0.18f), Black);
                foreach (float z in new[] { -0.035f, 0.035f })
                {
                    kit.Box(on + V(0, 0.151f, z), Quaternion.identity, V(0.2f, 0.004f, 0.034f), Black);
                    kit.Box(on + V(0, 0.17f + z * 0.3f, z), Quaternion.Euler(0, 0, z * 60f), V(0.15f, 0.09f, 0.022f), Wooden);
                    kit.Box(on + V(0, 0.17f + z * 0.3f, z), Quaternion.Euler(0, 0, z * 60f), V(0.125f, 0.07f, 0.0235f), Bone);
                }
                kit.Box(on + V(0.142f, 0.095f, 0), Quaternion.identity, V(0.022f, 0.018f, 0.04f), Black);
                kit.Ball(on + V(-0.09f, 0.045f, 0.087f), V(0.014f, 0.014f, 0.006f), Wool, 10, 0.6f);
                break;
            case 10: // a rubber duck
                kit.Skin(p =>
                {
                    p -= on;
                    float d = Egg(p, V(0, 0.07f, -0.01f), V(0.1f, 0.075f, 0.125f));
                    d = Join(d, Stick(p, V(0, 0.09f, -0.1f), V(0, 0.15f, -0.155f), 0.045f, 0.016f), 0.05f);
                    d = Join(d, Egg(V(Mathf.Abs(p.x), p.y, p.z), V(0.088f, 0.085f, -0.025f), V(0.026f, 0.04f, 0.07f)), 0.015f);
                    return Join(d, Egg(p, V(0, 0.175f, 0.06f), V(0.066f, 0.064f, 0.064f)), 0.025f);
                }, p => Duck, on + V(-0.15f, -0.03f, -0.2f), on + V(0.15f, 0.27f, 0.16f), 0.012f, 0f);
                kit.Ball(on + V(0, 0.162f, 0.13f), V(0.034f, 0.01f, 0.03f), Orange, 12);
                for (int s = -1; s <= 1; s += 2) kit.Ball(on + V(0.032f * s, 0.192f, 0.112f), V(0.011f, 0.013f, 0.009f), Black, 10);
                break;
            case 11: // a wizard's hat, bent at the top
                Turned(on, t => t > 0.035f && t < 0.06f ? Gold : Night, 0f, (0.2f, 0.005f), (0.205f, 0.012f), (0.118f, 0.028f), (0.112f, 0.0351f), (0.108f, 0.0599f), (0.106f, 0.0601f), (0.08f, 0.15f), (0.056f, 0.23f));
                kit.Lathe(on + V(0, 0.225f, 0), on + V(0.045f, 0.33f, -0.03f), 16, t => Night, 0f, (0.057f, 0f), (0.03f, 0.6f), (0.008f, 1f), (0f, 1.02f));
                for (int i = 0; i < 9; i++) { float a = i * 2.4f, h = 0.08f + i * 0.017f; kit.Ball(on + Quaternion.Euler(0, a * Mathf.Rad2Deg, 0) * V(0, h, 0.104f - (h - 0.06f) * 0.3f), Vector3.one * (i % 3 == 0 ? 0.011f : 0.007f), Gold, 8, 0.7f); }
                break;
            case 12: // a horned helmet
                Turned(on, t => t < 0.03f ? Gold : Iron, 0f, (0.13f, -0.025f), (0.137f, -0.015f), (0.137f, 0.02f), (0.129f, 0.0299f), (0.124f, 0.0301f), (0.112f, 0.07f), (0.08f, 0.1f), (0.04f, 0.115f), (0f, 0.119f));
                kit.Box(on + V(0, 0.055f, 0), Quaternion.identity, V(0.02f, 0.135f, 0.235f), Gold);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3[] horn = { V(0.115f * s, 0.05f, 0), V(0.185f * s, 0.065f, 0), V(0.23f * s, 0.12f, 0), V(0.225f * s, 0.2f, 0) };
                    float[] wide = { 0.034f, 0.029f, 0.02f, 0.003f };
                    for (int i = 0; i < 3; i++) kit.Skin(p => Stick(p - on, horn[i], horn[i + 1], wide[i], wide[i + 1]), p => Color.Lerp(Bone, Sponge, Mathf.InverseLerp(0.13f, 0.21f, p.y - on.y)), on + Vector3.Min(horn[i], horn[i + 1]) - Vector3.one * 0.045f, on + Vector3.Max(horn[i], horn[i + 1]) + Vector3.one * 0.045f, 0.0095f, 0f);
                }
                break;
            case 13: // a birthday cake, candles lit
                Turned(on, t => t < 0.012f ? Chalk : (t > 0.045f && t < 0.06f) ? Chalk : t > 0.09f ? Icing : Sponge, 0f, (0.16f, 0f), (0.163f, 0.006f), (0.16f, 0.0119f), (0.128f, 0.0121f), (0.128f, 0.0449f), (0.131f, 0.0451f), (0.131f, 0.0599f), (0.128f, 0.0601f), (0.128f, 0.0899f), (0.134f, 0.0901f), (0.133f, 0.108f), (0.12f, 0.116f), (0f, 0.118f));
                for (int i = 0; i < 12; i++) kit.Ball(on + Quaternion.Euler(0, i * 30f, 0) * V(0, 0.088f - (i % 3) * 0.008f, 0.131f), V(0.018f, 0.022f + (i % 3) * 0.006f, 0.008f), Icing, 8);
                for (int i = 0; i < 6; i++)
                {
                    Vector3 foot = on + (i == 5 ? V(0, 0.115f, 0) : Quaternion.Euler(0, i * 72f, 0) * V(0, 0.115f, 0.075f));
                    Color wax = i % 3 == 0 ? Sky : i % 3 == 1 ? Wool : Sprout;
                    kit.Lathe(foot, foot + Vector3.up * 0.065f, 8, t => wax, 0f, (0.0075f, 0f), (0.0075f, 1f), (0f, 1f));
                    kit.Ball(foot + Vector3.up * 0.082f, V(0.0075f, 0.015f, 0.0075f), Paint("#FFB030"), 8, 1f);
                }
                break;
            case 14: // a flying saucer that landed badly
                {
                    Quaternion lean = Quaternion.Euler(7f, 0, -9f);
                    Vector3 up = lean * Vector3.up, mid = on + V(0, 0.045f, 0);
                    kit.Lathe(mid - up * 0.05f, mid + up * 0.05f, 26, t => t > 0.47f && t < 0.6f ? Iron : Tin, 0f, (0f, 0f), (0.09f, 0f), (0.205f, 0.42f), (0.212f, 0.5f), (0.205f, 0.58f), (0.1f, 0.95f), (0f, 1f));
                    kit.Lathe(mid + up * 0.035f, mid + up * 0.125f, 18, t => Paint("#63E8C8"), 0f, (0.085f, 0f), (0.08f, 0.4f), (0.055f, 0.8f), (0.025f, 0.97f), (0f, 1f));
                    for (int i = 0; i < 10; i++) kit.Ball(mid + lean * Quaternion.Euler(0, i * 36f, 0) * V(0, 0.018f, 0.168f), Vector3.one * 0.014f, i % 2 == 0 ? Paint("#FF4A3A") : Paint("#5CFF7A"), 8, 1f);
                }
                break;
            case 15: // a crown, and this one is real
                Turned(on, t => t < 0.012f || t > 0.05f ? Gold * 1.15f : Gold, 0f, (0.122f, -0.03f), (0.136f, -0.025f), (0.136f, 0.0119f), (0.128f, 0.0121f), (0.128f, 0.0499f), (0.135f, 0.0501f), (0.133f, 0.065f), (0.12f, 0.066f), (0.118f, 0.04f));
                Turned(on, t => Paint("#7A1030"), 0.8f, (0.117f, 0.03f), (0.112f, 0.08f), (0.085f, 0.115f), (0.04f, 0.13f), (0f, 0.132f));
                for (int i = 0; i < 8; i++)
                {
                    Quaternion q = Quaternion.Euler(0, i * 45f, 0);
                    kit.Lathe(on + q * V(0, 0.055f, 0.128f), on + q * V(0, 0.14f, 0.14f), 6, t => Gold, 0f, (0.03f, 0f), (0.02f, 0.45f), (0.006f, 1f), (0f, 1f));
                    kit.Ball(on + q * V(0, 0.148f, 0.141f), Vector3.one * 0.0135f, i % 2 == 0 ? Chalk : Wool, 10);
                    kit.Ball(on + q * V(0, 0.031f, 0.129f), V(0.013f, 0.013f, 0.007f), i % 3 == 0 ? Wool : i % 3 == 1 ? Sky : Sprout, 10, 0.25f);
                }
                for (int i = 0; i < 2; i++) for (int k = -4; k < 4; k++)
                {
                    Vector3 Arch(int n) => on + Quaternion.Euler(0, i * 90f, 0) * V(0, 0.06f + 0.125f * Mathf.Cos(n / 4f * Mathf.PI / 2f), 0.125f * Mathf.Sin(n / 4f * Mathf.PI / 2f));
                    kit.Lathe(Arch(k), Arch(k + 1), 7, t => Gold, 0f, (0f, -0.1f), (0.009f, 0f), (0.009f, 1f), (0f, 1.1f));
                }
                kit.Ball(on + V(0, 0.2f, 0), Vector3.one * 0.02f, Gold, 12);
                break;
            default: // a cap with a propeller
                Turned(on, t => t > 0.06f ? Gold : t > 0.02f ? Sky : Wool, 0f, (0.126f, -0.02f), (0.127f, 0.02f), (0.126f, 0.0201f), (0.112f, 0.06f), (0.111f, 0.0601f), (0.085f, 0.09f), (0.045f, 0.107f), (0f, 0.112f));
                kit.Ball(on + V(0, -0.012f, 0.13f), V(0.085f, 0.01f, 0.07f), Sky, 14);
                kit.Lathe(on + V(0, 0.1f, 0), on + V(0, 0.15f, 0), 7, t => Tin, 0f, (0.007f, 0f), (0.007f, 1f), (0f, 1.05f));
                kit.Ball(on + V(0.06f, 0.148f, 0), V(0.062f, 0.006f, 0.02f), Wool, 10); kit.Ball(on + V(-0.06f, 0.148f, 0), V(0.062f, 0.006f, 0.02f), Sprout, 10);
                break;
        }
    });

    /// <summary>A gold coin with a monkey's face on it, standing up.</summary>
    public static Mesh Coin => Get("Coin", kit =>
    {
        Color edge = Paint("#FFB01E"), face = Paint("#FFE27A");
        kit.Lathe(V(0, 0, -0.012f), V(0, 0, 0.012f), 22, t => edge, 0f, (0f, 0f), (0.095f, 0f), (0.105f, 0.12f), (0.105f, 0.88f), (0.095f, 1f), (0f, 1f));
        for (int s = -1; s <= 1; s += 2)
        {
            kit.Ball(V(0, -0.012f, 0.012f * s), V(0.05f, 0.044f, 0.007f), face, 16, 0.25f);
            kit.Ball(V(0, 0.022f, 0.012f * s), V(0.042f, 0.036f, 0.007f), face, 16, 0.25f);
            foreach (float x in new[] { -0.05f, 0.05f }) kit.Ball(V(x, 0.016f, 0.012f * s), V(0.017f, 0.02f, 0.006f), face, 10, 0.25f);
            foreach (float x in new[] { -0.016f, 0.016f }) kit.Ball(V(x, 0.022f, 0.0185f * s), V(0.0075f, 0.01f, 0.003f), edge * 0.4f, 8);
            kit.Ball(V(0, -0.026f, 0.0185f * s), V(0.026f, 0.006f, 0.003f), edge * 0.4f, 10);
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
