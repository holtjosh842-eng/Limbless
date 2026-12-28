using UnityEditor;
using UnityEngine;

/// <summary>Builds the big work gloves: a chunky palm, three fat fingers, a thumb and a cuff.</summary>
public static class Gloves
{
    public static Mesh Get(bool left)
    {
        string path = "Assets/Models/Glove " + (left ? "Left" : "Right") + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        return mesh ? mesh : Build(left, path);
    }

    static Mesh Build(bool left, string path)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Models")) AssetDatabase.CreateFolder("Assets", "Models");
        var kit = new ShapeKit(null);
        float m = left ? 1f : -1f; // the thumb is on the inside
        void Box(string part, Vector3 at, Vector3 turn, Vector3 size) =>
            kit.Box(part, new Vector3(at.x * m, at.y, at.z), Quaternion.Euler(turn.x, turn.y * m, turn.z * m), size, Color.white, false, 0.014f);

        Box("glove", new Vector3(0, 0, -0.005f), Vector3.zero, new Vector3(0.105f, 0.05f, 0.09f));
        Box("glove", new Vector3(0, 0.024f, -0.005f), Vector3.zero, new Vector3(0.075f, 0.018f, 0.06f)); // padding on the back
        for (int i = 0; i < 3; i++)
        {
            float x = -0.036f + i * 0.036f, longer = i == 1 ? 0.008f : 0f;
            Box("glove", new Vector3(x, -0.002f, 0.062f + longer * 0.5f), new Vector3(10, 0, 0), new Vector3(0.033f, 0.038f, 0.05f + longer));
            Box("glove", new Vector3(x, -0.018f, 0.098f + longer), new Vector3(38, 0, 0), new Vector3(0.031f, 0.034f, 0.042f));
        }
        Box("glove", new Vector3(0.062f, -0.006f, 0.012f), new Vector3(12, 38, 0), new Vector3(0.034f, 0.036f, 0.06f));
        Box("glove", new Vector3(0.08f, -0.016f, 0.05f), new Vector3(28, 12, 0), new Vector3(0.030f, 0.032f, 0.04f));
        Box("glove", new Vector3(0, 0, -0.058f), Vector3.zero, new Vector3(0.088f, 0.058f, 0.03f));
        Box("cuff", new Vector3(0, 0, -0.092f), Vector3.zero, new Vector3(0.074f, 0.05f, 0.06f));
        return kit.Save(path, "glove", "cuff");
    }
}
