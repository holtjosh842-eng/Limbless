using UnityEditor;
using UnityEngine;

/// <summary>Builds the site gorilla: heavy brow, hard hat, work vest, big knuckly hands. Players and practice workers share it.</summary>
public static class GorillaShapes
{
    /// <summary>Parts in order: skin, fur, hat, dark, white. Zero is between the eyes and the back of the skull.</summary>
    public static Mesh Head => Get("Gorilla Head", kit =>
    {
        Round(kit, "fur", new Vector3(0, 0, -0.025f), 9, (0.05f, -0.12f), (0.115f, -0.085f), (0.14f, 0f), (0.128f, 0.08f), (0.08f, 0.14f), (0.01f, 0.16f));
        Box(kit, "fur", new Vector3(0, 0.09f, -0.12f), new Vector3(-25, 0, 0), new Vector3(0.09f, 0.14f, 0.07f)); // the high back of the skull
        Box(kit, "skin", new Vector3(0, -0.005f, 0.09f), Vector3.zero, new Vector3(0.18f, 0.12f, 0.07f));
        Box(kit, "skin", new Vector3(0, 0.05f, 0.118f), new Vector3(12, 0, 0), new Vector3(0.215f, 0.042f, 0.07f)); // brow
        Box(kit, "skin", new Vector3(0, -0.075f, 0.115f), new Vector3(6, 0, 0), new Vector3(0.17f, 0.095f, 0.12f)); // muzzle
        Box(kit, "skin", new Vector3(0, -0.03f, 0.155f), new Vector3(-22, 0, 0), new Vector3(0.095f, 0.045f, 0.05f)); // nose
        Box(kit, "dark", new Vector3(0, -0.092f, 0.177f), new Vector3(6, 0, 0), new Vector3(0.1f, 0.011f, 0.014f));
        for (int s = -1; s <= 1; s += 2)
        {
            Box(kit, "dark", new Vector3(0.024f * s, -0.034f, 0.18f), new Vector3(-22, 0, 0), new Vector3(0.022f, 0.016f, 0.012f));
            Box(kit, "dark", new Vector3(0.053f * s, -0.086f, 0.176f), new Vector3(6, 0, 35 * s), new Vector3(0.026f, 0.011f, 0.014f)); // ends of a small grin
            Box(kit, "white", new Vector3(0.05f * s, 0.013f, 0.122f), new Vector3(0, 8 * s, 0), new Vector3(0.05f, 0.036f, 0.02f));
            Box(kit, "dark", new Vector3(0.046f * s, 0.013f, 0.131f), new Vector3(0, 8 * s, 0), new Vector3(0.024f, 0.028f, 0.012f));
            Box(kit, "skin", new Vector3(0.147f * s, -0.005f, -0.02f), new Vector3(0, -20 * s, 0), new Vector3(0.028f, 0.065f, 0.05f));
            Box(kit, "fur", new Vector3(0.105f * s, -0.055f, 0.045f), new Vector3(0, 0, -14 * s), new Vector3(0.06f, 0.12f, 0.09f)); // cheeks
        }
        // A hard hat that is a bit too small
        Round(kit, "hat", new Vector3(0, 0.02f, -0.01f), 10, (0.115f, 0.075f), (0.137f, 0.085f), (0.128f, 0.13f), (0.088f, 0.172f), (0.01f, 0.188f));
        Box(kit, "hat", new Vector3(0, 0.103f, 0.12f), new Vector3(10, 0, 0), new Vector3(0.2f, 0.02f, 0.09f));
        Box(kit, "hat", new Vector3(0, 0.178f, -0.01f), Vector3.zero, new Vector3(0.042f, 0.055f, 0.2f));
    }, "skin", "fur", "hat", "dark", "white");

    /// <summary>Parts in order: fur, vest, trim. From the hips at the bottom to the shoulders at the top, about 45 cm.</summary>
    public static Mesh Body => Get("Gorilla Body", kit =>
    {
        Round(kit, "fur", Vector3.zero, 10, (0.05f, -0.23f), (0.125f, -0.19f), (0.158f, -0.08f), (0.17f, 0.06f), (0.15f, 0.16f), (0.07f, 0.22f));
        Round(kit, "vest", Vector3.zero, 10, (0.15f, -0.09f), (0.172f, -0.085f), (0.188f, 0.06f), (0.168f, 0.16f), (0.12f, 0.2f));
        Round(kit, "trim", Vector3.zero, 10, (0.17f, -0.035f), (0.186f, -0.03f), (0.19f, 0.0f), (0.176f, 0.005f));
        for (int s = -1; s <= 1; s += 2)
        {
            Box(kit, "trim", new Vector3(0.09f * s, 0.11f, 0.15f), new Vector3(-16, 0, 0), new Vector3(0.032f, 0.14f, 0.02f));
            Box(kit, "trim", new Vector3(0.09f * s, 0.11f, -0.15f), new Vector3(16, 0, 0), new Vector3(0.032f, 0.14f, 0.02f));
            Box(kit, "fur", new Vector3(0.155f * s, 0.12f, 0), new Vector3(0, 0, -20 * s), new Vector3(0.12f, 0.13f, 0.15f)); // shoulders
        }
    }, "fur", "vest", "trim");

    /// <summary>One piece of arm or leg, one unit long and about one unit thick, fattest a third of the way along.</summary>
    public static Mesh Limb => Get("Gorilla Limb", kit =>
        Round(kit, "fur", Vector3.zero, 8, (0.45f, -0.04f), (0.85f, 0.03f), (1.1f, 0.35f), (0.95f, 0.7f), (0.78f, 0.98f), (0.4f, 1.04f)), "fur");

    /// <summary>Parts in order: skin, fur.</summary>
    public static Mesh Foot => Get("Gorilla Foot", kit =>
    {
        Box(kit, "fur", new Vector3(0, 0.02f, -0.015f), Vector3.zero, new Vector3(0.095f, 0.07f, 0.1f));
        Box(kit, "skin", new Vector3(0, -0.012f, 0.035f), Vector3.zero, new Vector3(0.105f, 0.04f, 0.13f));
        for (int i = -1; i <= 1; i++) Box(kit, "skin", new Vector3(i * 0.034f, -0.014f, 0.11f), Vector3.zero, new Vector3(0.03f, 0.032f, 0.045f));
    }, "skin", "fur");

    /// <summary>Parts in order: skin, fur. The same size as a real big hand, so touching things still looks right.</summary>
    public static Mesh Hand(bool left) => Get("Gorilla Hand " + (left ? "Left" : "Right"), kit =>
    {
        float m = left ? 1f : -1f; // the thumb is on the inside
        void Bit(string part, Vector3 at, Vector3 turn, Vector3 size) => Box(kit, part, new Vector3(at.x * m, at.y, at.z), new Vector3(turn.x, turn.y * m, turn.z * m), size);
        Bit("skin", new Vector3(0, -0.004f, 0), Vector3.zero, new Vector3(0.115f, 0.046f, 0.1f));
        Bit("fur", new Vector3(0, 0.02f, -0.02f), new Vector3(-6, 0, 0), new Vector3(0.105f, 0.03f, 0.085f));
        for (int i = 0; i < 4; i++)
        {
            float x = -0.044f + i * 0.0293f, longer = i == 1 || i == 2 ? 0.01f : 0f;
            Bit("skin", new Vector3(x, 0.0f, 0.066f + longer * 0.5f), new Vector3(10, 0, 0), new Vector3(0.028f, 0.034f, 0.05f + longer));
            Bit("skin", new Vector3(x, -0.016f, 0.102f + longer), new Vector3(40, 0, 0), new Vector3(0.026f, 0.03f, 0.042f));
        }
        Bit("skin", new Vector3(0.066f, -0.008f, 0.0f), new Vector3(12, 40, 0), new Vector3(0.032f, 0.034f, 0.06f));
        Bit("skin", new Vector3(0.084f, -0.018f, 0.036f), new Vector3(28, 14, 0), new Vector3(0.028f, 0.03f, 0.036f));
        Bit("fur", new Vector3(0, 0, -0.075f), Vector3.zero, new Vector3(0.1f, 0.075f, 0.075f));
    }, "skin", "fur");

    static void Round(ShapeKit kit, string part, Vector3 at, int sides, params (float r, float y)[] outline) =>
        kit.Spin(part, at, Quaternion.identity, System.Array.ConvertAll(outline, p => new Vector2(p.r, p.y)), sides, k => Color.white, 0f, false);

    static void Box(ShapeKit kit, string part, Vector3 at, Vector3 turn, Vector3 size) => kit.Box(part, at, Quaternion.Euler(turn), size, Color.white, false, 0.012f);

    // Made again on every rebuild, into the same file, so a change here always shows up.
    static Mesh Get(string name, System.Action<ShapeKit> build, params string[] parts)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Models")) AssetDatabase.CreateFolder("Assets", "Models");
        var kit = new ShapeKit(null);
        build(kit);
        return kit.Save("Assets/Models/" + name + ".asset", parts);
    }
}
