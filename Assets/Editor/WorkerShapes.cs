using UnityEditor;
using UnityEngine;

/// <summary>Builds the chunky site worker: head with hard hat, overalls, and boots. Practice workers and other players share them.</summary>
public static class WorkerShapes
{
    /// <summary>Parts in order: skin, hat, dark, white. The middle of the head is at zero, about 27 cm tall.</summary>
    public static Mesh Head => Get("Worker Head", kit =>
    {
        Round(kit, "skin", Vector3.zero, 9, (0.03f, -0.13f), (0.095f, -0.105f), (0.128f, -0.02f), (0.122f, 0.06f), (0.09f, 0.1f));
        Round(kit, "hat", Vector3.zero, 10, (0.13f, 0.045f), (0.146f, 0.06f), (0.138f, 0.12f), (0.095f, 0.17f), (0.01f, 0.188f));
        Box(kit, "hat", new Vector3(0, 0.055f, 0.13f), new Vector3(8, 0, 0), new Vector3(0.24f, 0.022f, 0.12f));
        Box(kit, "hat", new Vector3(0, 0.155f, 0), Vector3.zero, new Vector3(0.045f, 0.07f, 0.24f));
        Box(kit, "skin", new Vector3(0, -0.035f, 0.13f), Vector3.zero, new Vector3(0.042f, 0.04f, 0.045f));
        for (int s = -1; s <= 1; s += 2)
        {
            Box(kit, "white", new Vector3(0.05f * s, 0.005f, 0.112f), new Vector3(0, 14 * s, 0), new Vector3(0.056f, 0.066f, 0.03f));
            Box(kit, "dark", new Vector3(0.047f * s, 0.0f, 0.127f), new Vector3(0, 14 * s, 0), new Vector3(0.026f, 0.036f, 0.012f));
            Box(kit, "skin", new Vector3(0.128f * s, -0.01f, 0), Vector3.zero, new Vector3(0.03f, 0.06f, 0.045f));
        }
        Box(kit, "dark", new Vector3(0, -0.082f, 0.104f), new Vector3(-12, 0, 0), new Vector3(0.05f, 0.014f, 0.02f));
    }, "skin", "hat", "dark", "white");

    /// <summary>Parts in order: suit, trim, dark. The middle is at zero, about 60 cm tall.</summary>
    public static Mesh Body => Get("Worker Body", kit =>
    {
        Round(kit, "suit", Vector3.zero, 9, (0.1f, -0.3f), (0.19f, -0.26f), (0.225f, -0.1f), (0.19f, 0.1f), (0.14f, 0.24f), (0.06f, 0.3f));
        Round(kit, "trim", Vector3.zero, 9, (0.215f, -0.13f), (0.236f, -0.12f), (0.234f, -0.075f), (0.21f, -0.065f));
        Box(kit, "dark", new Vector3(0, -0.098f, 0.225f), Vector3.zero, new Vector3(0.075f, 0.065f, 0.03f));
        Box(kit, "suit", new Vector3(0, 0.06f, 0.18f), new Vector3(-14, 0, 0), new Vector3(0.17f, 0.15f, 0.05f)); // bib pocket
        for (int s = -1; s <= 1; s += 2)
        {
            Box(kit, "trim", new Vector3(0.085f * s, 0.18f, 0.135f), new Vector3(-28, 0, 0), new Vector3(0.035f, 0.2f, 0.025f));
            Box(kit, "trim", new Vector3(0.085f * s, 0.18f, -0.135f), new Vector3(28, 0, 0), new Vector3(0.035f, 0.2f, 0.025f));
        }
    }, "suit", "trim", "dark");

    /// <summary>Parts in order: dark, trim.</summary>
    public static Mesh Boot => Get("Worker Boot", kit =>
    {
        Box(kit, "dark", new Vector3(0, 0.0f, 0.03f), Vector3.zero, new Vector3(0.14f, 0.1f, 0.24f));
        Box(kit, "dark", new Vector3(0, 0.07f, -0.02f), Vector3.zero, new Vector3(0.12f, 0.1f, 0.13f));
        Box(kit, "trim", new Vector3(0, -0.055f, 0.03f), Vector3.zero, new Vector3(0.155f, 0.03f, 0.26f));
    }, "dark", "trim");

    static void Round(ShapeKit kit, string part, Vector3 at, int sides, params (float r, float y)[] outline) =>
        kit.Spin(part, at, Quaternion.identity, System.Array.ConvertAll(outline, p => new Vector2(p.r, p.y)), sides, k => Color.white, 0f, false);

    static void Box(ShapeKit kit, string part, Vector3 at, Vector3 turn, Vector3 size) => kit.Box(part, at, Quaternion.Euler(turn), size, Color.white, false, 0.012f);

    static Mesh Get(string name, System.Action<ShapeKit> build, params string[] parts)
    {
        string path = "Assets/Models/" + name + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh) return mesh;
        if (!AssetDatabase.IsValidFolder("Assets/Models")) AssetDatabase.CreateFolder("Assets", "Models");
        var kit = new ShapeKit(null);
        build(kit);
        return kit.Save(path, parts);
    }
}
