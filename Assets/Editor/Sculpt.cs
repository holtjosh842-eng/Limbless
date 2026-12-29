using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Makes smooth bodies. A shape is a rule that says how far a point is from the surface (less than zero is inside), so
/// shapes can be melted together and carved. Skin() then wraps a mesh around the result.
/// </summary>
public class Sculpt
{
    readonly List<Vector3> at = new List<Vector3>(), normals = new List<Vector3>();
    readonly List<Color> colours = new List<Color>();
    readonly List<Vector2> kinds = new List<Vector2>();
    readonly List<int> triangles = new List<int>();

    // ---- Rules ----

    public static float Egg(Vector3 p, Vector3 middle, Vector3 r)
    {
        p -= middle;
        var a = new Vector3(p.x / r.x, p.y / r.y, p.z / r.z);
        float k0 = a.magnitude, k1 = new Vector3(a.x / r.x, a.y / r.y, a.z / r.z).magnitude;
        return k1 < 1e-5f ? -Mathf.Min(r.x, Mathf.Min(r.y, r.z)) : k0 * (k0 - 1f) / k1;
    }

    /// <summary>A stick with round ends, which can be thicker at one end.</summary>
    public static float Stick(Vector3 p, Vector3 a, Vector3 b, float ra, float rb)
    {
        Vector3 line = b - a;
        float t = Mathf.Clamp01(Vector3.Dot(p - a, line) / line.sqrMagnitude);
        return (p - a - line * t).magnitude - Mathf.Lerp(ra, rb, t);
    }

    /// <summary>Melts two shapes together. "soft" is how wide the melted part is.</summary>
    public static float Join(float a, float b, float soft)
    {
        float h = Mathf.Max(soft - Mathf.Abs(a - b), 0f) / soft;
        return Mathf.Min(a, b) - h * h * soft * 0.25f;
    }

    public static float Carve(float a, float hole, float soft) => -Join(-a, hole, soft);

    /// <summary>1 inside, 0 outside, with a soft edge. For painting.</summary>
    public static float Inside(float distance, float soft) => Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(-soft, soft, distance));

    public static Color Paint(string hex, float own = 0f) { ColorUtility.TryParseHtmlString(hex, out Color c); c = c.linear; c.a = own; return c; }

    // ---- Shapes ----

    int Corner(Vector3 p, Vector3 n, Color c, float fur, float glow)
    {
        at.Add(p); normals.Add(n.normalized); colours.Add(c); kinds.Add(new Vector2(fur, glow));
        return at.Count - 1;
    }

    // Always the right way out, whatever order the corners come in
    void Face(int a, int b, int c)
    {
        Vector3 out_ = Vector3.Cross(at[b] - at[a], at[c] - at[a]);
        if (out_.sqrMagnitude < 1e-16f) return;
        bool flip = Vector3.Dot(out_, normals[a] + normals[b] + normals[c]) < 0f;
        triangles.Add(a); triangles.Add(flip ? c : b); triangles.Add(flip ? b : c);
    }

    static Vector3 Slope(Func<Vector3, float> rule, Vector3 p, float e)
    {
        var slope = new Vector3(rule(p + Vector3.right * e) - rule(p - Vector3.right * e), rule(p + Vector3.up * e) - rule(p - Vector3.up * e), rule(p + Vector3.forward * e) - rule(p - Vector3.forward * e));
        return slope.sqrMagnitude < 1e-14f ? Vector3.up : slope.normalized;
    }

    /// <summary>Wraps a mesh around a rule, inside the box from low to high. A smaller cell gives more detail and more triangles.</summary>
    public void Skin(Func<Vector3, float> rule, Func<Vector3, Color> paint, Vector3 low, Vector3 high, float cell, float fur = 1f)
    {
        Vector3 size = high - low;
        int nx = Mathf.CeilToInt(size.x / cell) + 1, ny = Mathf.CeilToInt(size.y / cell) + 1, nz = Mathf.CeilToInt(size.z / cell) + 1;
        var far = new float[nx, ny, nz];
        for (int x = 0; x < nx; x++) for (int y = 0; y < ny; y++) for (int z = 0; z < nz; z++) far[x, y, z] = rule(low + new Vector3(x, y, z) * cell);

        // One corner in every cell the surface goes through
        var corner = new int[nx, ny, nz];
        for (int x = 0; x < nx - 1; x++) for (int y = 0; y < ny - 1; y++) for (int z = 0; z < nz - 1; z++)
        {
            corner[x, y, z] = -1;
            Vector3 sum = Vector3.zero;
            int hits = 0;
            for (int i = 0; i < 8; i++) for (int axis = 0; axis < 3; axis++)
            {
                if ((i >> axis & 1) == 1) continue;
                int j = i | 1 << axis;
                float a = far[x + (i & 1), y + (i >> 1 & 1), z + (i >> 2)], b = far[x + (j & 1), y + (j >> 1 & 1), z + (j >> 2)];
                if (a < 0f == b < 0f) continue;
                sum += Vector3.Lerp(new Vector3(i & 1, i >> 1 & 1, i >> 2), new Vector3(j & 1, j >> 1 & 1, j >> 2), a / (a - b));
                hits++;
            }
            if (hits == 0) continue;
            Vector3 p = low + (new Vector3(x, y, z) + sum / hits) * cell;
            for (int k = 0; k < 2; k++) p -= Slope(rule, p, cell * 0.3f) * Mathf.Clamp(rule(p), -cell * 0.4f, cell * 0.4f);
            corner[x, y, z] = Corner(p, Slope(rule, p, cell * 0.5f), paint(p), fur, 0f);
        }
        for (int x = 1; x < nx - 1; x++) for (int y = 1; y < ny - 1; y++) for (int z = 1; z < nz - 1; z++)
        {
            bool inside = far[x, y, z] < 0f;
            if (inside != far[x + 1, y, z] < 0f) Four(corner[x, y - 1, z - 1], corner[x, y, z - 1], corner[x, y, z], corner[x, y - 1, z]);
            if (inside != far[x, y + 1, z] < 0f) Four(corner[x - 1, y, z - 1], corner[x, y, z - 1], corner[x, y, z], corner[x - 1, y, z]);
            if (inside != far[x, y, z + 1] < 0f) Four(corner[x - 1, y - 1, z], corner[x, y - 1, z], corner[x, y, z], corner[x - 1, y, z]);
        }
    }

    void Four(int a, int b, int c, int d)
    {
        if (a < 0 || b < 0 || c < 0 || d < 0) return;
        Face(a, b, c);
        Face(a, c, d);
    }

    /// <summary>A round shape around the line from a to b, given as (radius, how far along) pairs.</summary>
    public void Lathe(Vector3 a, Vector3 b, int sides, Func<float, Color> paint, float fur, params (float r, float t)[] outline)
    {
        Quaternion turn = Quaternion.FromToRotation(Vector3.up, b - a);
        float length = (b - a).magnitude;
        int first = at.Count, n = outline.Length;
        for (int i = 0; i < n; i++)
        {
            (float r, float t) before = outline[Mathf.Max(i - 1, 0)], after = outline[Mathf.Min(i + 1, n - 1)], here = outline[i];
            for (int s = 0; s <= sides; s++)
            {
                float angle = s * Mathf.PI * 2f / sides;
                var way = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 n_ = way * ((after.t - before.t) * length) - Vector3.up * (after.r - before.r);
                if (here.r < 1e-4f) n_ = Vector3.up * (i == 0 ? -1f : 1f);
                Corner(a + turn * (way * here.r + Vector3.up * (here.t * length)), turn * n_, paint(here.t), fur, 0f);
            }
        }
        for (int i = 0; i < n - 1; i++) for (int s = 0; s < sides; s++)
        {
            int p = first + i * (sides + 1) + s, q = p + sides + 1;
            Face(p, p + 1, q + 1);
            Face(p, q + 1, q);
        }
    }

    public void Ball(Vector3 middle, Vector3 r, Color colour, int sides = 14, float glow = 0f)
    {
        int first = at.Count, rings = sides / 2;
        for (int i = 0; i <= rings; i++) for (int s = 0; s <= sides; s++)
        {
            float up = Mathf.PI * i / rings, round = Mathf.PI * 2f * s / sides;
            var way = new Vector3(Mathf.Sin(up) * Mathf.Cos(round), Mathf.Cos(up), Mathf.Sin(up) * Mathf.Sin(round));
            Corner(middle + Vector3.Scale(way, r), new Vector3(way.x / r.x, way.y / r.y, way.z / r.z), colour, 0f, glow);
        }
        for (int i = 0; i < rings; i++) for (int s = 0; s < sides; s++)
        {
            int p = first + i * (sides + 1) + s, q = p + sides + 1;
            Face(p, p + 1, q + 1);
            Face(p, q + 1, q);
        }
    }

    /// <summary>A flat blot lying on the ground: how far out it goes for each angle, times rx and rz. The edge is rounded off, like a thick liquid.</summary>
    public void Flat(Vector3 mid, Func<float, float> reach, float rx, float rz, int points, Color thick, Color thin)
    {
        int first = at.Count;
        Corner(mid + Vector3.up, Vector3.up, thick, 0f, 0f);
        for (int ring = 0; ring < 2; ring++) for (int i = 0; i < points; i++)
        {
            float a = Mathf.PI * 2f * i / points, r = reach(a) * (ring == 0 ? 0.8f : 1f);
            var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Corner(mid + new Vector3(way.x * r * rx, ring == 0 ? 0.9f : 0f, way.z * r * rz), ring == 0 ? Vector3.up + way * 0.12f : Vector3.up * 0.5f + way * 0.8f, ring == 0 ? thick : thin, 0f, 0f);
        }
        for (int i = 0; i < points; i++)
        {
            int p = first + 1 + i, q = first + 1 + (i + 1) % points;
            Face(first, p, q);
            Face(p, p + points, q + points);
            Face(p, q + points, q);
        }
    }

    /// <summary>A flat line of liquid along a path, with its own width at every place.</summary>
    public void Strip(int steps, Func<float, Vector3> path, Func<float, float> wide, Color thick, Color thin)
    {
        int first = at.Count;
        for (int i = 0; i <= steps; i++)
        {
            float t = (float)i / steps, w = Mathf.Max(wide(t), 0.001f);
            Corner(path(t) + Vector3.left * w, Vector3.up * 0.5f + Vector3.left * 0.8f, thin, 0f, 0f);
            Corner(path(t) + Vector3.up, Vector3.up, thick, 0f, 0f);
            Corner(path(t) + Vector3.right * w, Vector3.up * 0.5f + Vector3.right * 0.8f, thin, 0f, 0f);
        }
        for (int i = 0; i < steps; i++) for (int s = 0; s < 2; s++)
        {
            int p = first + i * 3 + s;
            Face(p, p + 1, p + 4);
            Face(p, p + 4, p + 3);
        }
    }

    public void Box(Vector3 middle, Quaternion turn, Vector3 size, Color colour, float glow = 0f)
    {
        for (int axis = 0; axis < 3; axis++) for (int s = -1; s <= 1; s += 2)
        {
            Vector3 n = Vector3.zero, u = Vector3.zero, v = Vector3.zero;
            n[axis] = s; u[(axis + 1) % 3] = 1f; v[(axis + 2) % 3] = 1f;
            int C(float a, float b) => Corner(middle + turn * Vector3.Scale(n + u * a + v * b, size * 0.5f), turn * n, colour, 0f, glow);
            Four(C(-1, -1), C(1, -1), C(1, 1), C(-1, 1));
        }
    }

    /// <summary>Where a line from outside first touches the surface.</summary>
    public static Vector3 Touch(Func<Vector3, float> rule, Vector3 from, Vector3 way)
    {
        for (int i = 0; i < 60; i++) from += way.normalized * Mathf.Clamp(rule(from), -0.02f, 0.02f);
        return from;
    }

    public Mesh Save(string path)
    {
        // Written over the old mesh, so everything using it changes too
        var made = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool isNew = !made;
        if (isNew) made = new Mesh { name = System.IO.Path.GetFileNameWithoutExtension(path) };
        made.Clear();
        made.SetVertices(at);
        made.SetNormals(normals);
        made.SetColors(colours.ConvertAll(c => (Color32)new Color(Mathf.Sqrt(c.r), Mathf.Sqrt(c.g), Mathf.Sqrt(c.b), c.a))); // square root: smoother darks
        made.SetUVs(0, kinds);
        made.SetUVs(1, new Vector4[at.Count]); // only bending arms use these
        made.SetTriangles(triangles, 0);
        made.RecalculateBounds();
        if (isNew) AssetDatabase.CreateAsset(made, path);
        EditorUtility.SetDirty(made);
        return made;
    }
}
