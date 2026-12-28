using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Makes chunky low-poly shapes and gathers them into one mesh per material. Then works out the light at every corner
/// (daylight, lamps and soft shadows) and stores it in the mesh, so the headset never has to.
/// </summary>
public class ShapeKit
{
    class Part
    {
        public readonly List<Vector3> at = new List<Vector3>(), normal = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<Color> colour = new List<Color>(); // alpha 1 means it glows
        public readonly List<int> triangles = new List<int>();
    }

    public struct Lamp { public Vector3 at; public Color colour; public float reach; }

    public readonly List<Lamp> lamps = new List<Lamp>();
    public float cell = 0.8f;
    readonly Dictionary<string, Part> parts = new Dictionary<string, Part>();
    readonly System.Random random = new System.Random(11);
    readonly Transform room;

    public ShapeKit(Transform room) { this.room = room; }

    public float Rand(float a, float b) => a + (b - a) * (float)random.NextDouble();
    public Color Vary(Color c, float by) { float v = 1f + Rand(-by, by); return new Color(c.r * v, c.g * v, c.b * v, c.a); }
    public static Color Glow(Color c) => new Color(c.r, c.g, c.b, 1f);
    public static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out Color c); c = c.linear; c.a = 0f; return c; }

    Part Get(string material)
    {
        if (!parts.TryGetValue(material, out Part part)) parts[material] = part = new Part();
        return part;
    }

    // ---- Shapes ----

    /// <summary>A flat four-sided face, cut into cells so light can change across it. It faces the way "towards" points.</summary>
    public void Quad(string material, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 towards, Color colour)
    {
        Vector3 n = Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a);
        if (n.sqrMagnitude < 1e-12f) return;
        n.Normalize();
        if (Vector3.Dot(n, towards) < 0f) { (b, d) = (d, b); n = -n; }
        Part part = Get(material);
        int nu = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max((b - a).magnitude, (c - d).magnitude) / cell), 1, 60);
        int nv = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max((d - a).magnitude, (c - b).magnitude) / cell), 1, 60);
        int first = part.at.Count;
        for (int v = 0; v <= nv; v++)
            for (int u = 0; u <= nu; u++)
            {
                float s = u / (float)nu, t = v / (float)nv;
                Add(part, Vector3.Lerp(Vector3.Lerp(a, b, s), Vector3.Lerp(d, c, s), t), n, colour);
            }
        for (int v = 0; v < nv; v++)
            for (int u = 0; u < nu; u++)
            {
                int i = first + v * (nu + 1) + u, up = i + nu + 1;
                part.triangles.AddRange(new[] { i, i + 1, up + 1, i, up + 1, up });
            }
    }

    public void Triangle(string material, Vector3 a, Vector3 b, Vector3 c, Vector3 towards, Color colour)
    {
        Vector3 n = Vector3.Cross(b - a, c - a);
        if (n.sqrMagnitude < 1e-12f) return;
        n.Normalize();
        if (Vector3.Dot(n, towards) < 0f) { (b, c) = (c, b); n = -n; }
        Part part = Get(material);
        int i = part.at.Count;
        Add(part, a, n, colour); Add(part, b, n, colour); Add(part, c, n, colour);
        part.triangles.AddRange(new[] { i, i + 1, i + 2 });
    }

    static void Add(Part part, Vector3 at, Vector3 n, Color colour)
    {
        part.at.Add(at);
        part.normal.Add(n);
        part.colour.Add(colour);
        float x = Mathf.Abs(n.x), y = Mathf.Abs(n.y), z = Mathf.Abs(n.z);
        part.uv.Add(y > x && y > z ? new Vector2(at.x, at.z) : x > z ? new Vector2(at.z, at.y) : new Vector2(at.x, at.y));
    }

    /// <summary>A box with cut-off edges, which catch the light and stop it looking like a test block.</summary>
    public GameObject Box(string material, Vector3 at, Quaternion turn, Vector3 size, Color colour, bool solid = true, float bevel = 0.04f)
    {
        Vector3 h = size * 0.5f;
        float b = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.6f);
        Vector3 P(int axis, float s, float t, float u) // on the face of an axis; t and u are the signs along the next two axes
        {
            int j = (axis + 1) % 3, k = (axis + 2) % 3;
            Vector3 p = default;
            p[axis] = h[axis] * s; p[j] = (h[j] - b) * t; p[k] = (h[k] - b) * u;
            return at + turn * p;
        }
        Color edge = new Color(colour.r * 1.18f, colour.g * 1.18f, colour.b * 1.18f, colour.a);
        for (int i = 0; i < 3; i++)
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 axis = default; axis[i] = s;
                Quad(material, P(i, s, -1, -1), P(i, s, 1, -1), P(i, s, 1, 1), P(i, s, -1, 1), turn * axis, colour);
                int j = (i + 1) % 3, k = (i + 2) % 3;
                for (int t = -1; t <= 1; t += 2)
                {
                    // The strip between this face and the next axis's face
                    Vector3 between = axis; between[j] = t;
                    Quad(material, P(i, s, t, -1), P(i, s, t, 1), P(j, t, 1, s), P(j, t, -1, s), turn * between, edge);
                    if (i != 0) continue;
                    for (int u = -1; u <= 1; u += 2)
                        Triangle(material, P(0, s, t, u), P(1, t, u, s), P(2, u, s, t), turn * new Vector3(s, t, u), edge);
                }
            }
        if (!solid) return null;
        GameObject body = Solid("Box", at, turn);
        body.AddComponent<BoxCollider>().size = size;
        return body;
    }

    /// <summary>A bent tube, such as a root or a pipe. Its colliders are capsules, which hands and sticky palms both like.</summary>
    public void Tube(string material, Vector3[] path, float[] radius, int sides, Color colour, float lumpy, MoveSurface.Sound sound, bool grabbable, int perPart = 6, bool solid = true)
    {
        int count = (path.Length - 1) * perPart + 1;
        var centre = new Vector3[count];
        var wide = new float[count];
        for (int i = 0; i < count; i++)
        {
            int k = Mathf.Min(i / perPart, path.Length - 2);
            float t = (i - k * perPart) / (float)perPart;
            Vector3 a = path[Mathf.Max(0, k - 1)], b = path[k], c = path[k + 1], d = path[Mathf.Min(path.Length - 1, k + 2)];
            centre[i] = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
            wide[i] = Mathf.Lerp(radius[k], radius[k + 1], t);
        }
        var rings = new Vector3[count, sides];
        Vector3 side = Vector3.zero;
        for (int i = 0; i < count; i++)
        {
            Vector3 along = (centre[Mathf.Min(i + 1, count - 1)] - centre[Mathf.Max(i - 1, 0)]).normalized;
            if (side == Vector3.zero) side = Vector3.Cross(along, Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.right);
            side = Vector3.ProjectOnPlane(side, along).normalized;
            Vector3 up = Vector3.Cross(along, side);
            for (int s = 0; s < sides; s++)
            {
                float angle = 2f * Mathf.PI * s / sides;
                rings[i, s] = centre[i] + (side * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * (wide[i] * (1f + Rand(0f, lumpy)));
            }
        }
        for (int s = 0; s < sides; s++) // close both ends
        {
            Triangle(material, centre[0], rings[0, s], rings[0, (s + 1) % sides], centre[0] - centre[1], colour);
            Triangle(material, centre[count - 1], rings[count - 1, s], rings[count - 1, (s + 1) % sides], centre[count - 1] - centre[count - 2], colour);
        }
        for (int i = 0; i + 1 < count; i++)
        {
            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                Vector3 middle = (rings[i, s] + rings[i + 1, n]) * 0.5f;
                Quad(material, rings[i, s], rings[i, n], rings[i + 1, n], rings[i + 1, s], middle - (centre[i] + centre[i + 1]) * 0.5f, Vary(colour, lumpy > 0f ? 0.12f : 0.02f));
            }
            if (!solid) continue;
            Vector3 line = centre[i + 1] - centre[i];
            GameObject body = Solid("Tube", (centre[i] + centre[i + 1]) * 0.5f, Quaternion.FromToRotation(Vector3.up, line.normalized));
            var capsule = body.AddComponent<CapsuleCollider>();
            capsule.radius = (wide[i] + wide[i + 1]) * 0.5f;
            capsule.height = line.magnitude + capsule.radius * 2f;
            Feel(body, sound, grabbable);
        }
    }

    /// <summary>A round shape spun from an outline of (radius, height) points.</summary>
    public GameObject Spin(string material, Vector3 at, Quaternion turn, Vector2[] outline, int sides, Func<int, Color> colour, float lumpy = 0f, bool solid = true)
    {
        var points = new Vector3[outline.Length, sides];
        for (int i = 0; i < outline.Length; i++)
            for (int s = 0; s < sides; s++)
            {
                float angle = 2f * Mathf.PI * (s + (i % 2) * 0.5f * (lumpy > 0f ? 1f : 0f)) / sides, r = outline[i].x * (1f + Rand(-lumpy, lumpy));
                points[i, s] = new Vector3(Mathf.Cos(angle) * r, outline[i].y, Mathf.Sin(angle) * r);
            }
        var corners = new List<Vector3>();
        foreach (Vector3 p in points) corners.Add(p);
        for (int i = 0; i + 1 < outline.Length; i++)
        {
            // Which way is out, for an outline that goes up the outside and may come back underneath
            Vector2 step = outline[i + 1] - outline[i];
            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                float angle = 2f * Mathf.PI * (s + 0.5f) / sides;
                var outward = new Vector3(Mathf.Cos(angle) * step.y, -step.x, Mathf.Sin(angle) * step.y);
                Color c = colour(i);
                Vector3 W(int a, int b) => at + turn * points[a, b];
                Triangle(material, W(i, s), W(i, n), W(i + 1, n), turn * outward, c);
                Triangle(material, W(i, s), W(i + 1, n), W(i + 1, s), turn * outward, c);
            }
        }
        if (!solid) return null;
        GameObject body = Solid("Round", at, turn);
        Hull(body, corners.ToArray());
        return body;
    }

    /// <summary>Rough rock seen from inside. "air" says how far a point is from the rock; less than zero is open. It ends where the box from low to high ends.</summary>
    public GameObject Cave(string material, Func<Vector3, float> air, Func<Vector3, Vector3, Color> paint, Vector3 low, Vector3 high, float size)
    {
        int nx = Mathf.CeilToInt((high.x - low.x) / size) + 1, ny = Mathf.CeilToInt((high.y - low.y) / size) + 1, nz = Mathf.CeilToInt((high.z - low.z) / size) + 1;
        var step = new Vector3((high.x - low.x) / (nx - 1), (high.y - low.y) / (ny - 1), (high.z - low.z) / (nz - 1));
        Vector3 Grid(int x, int y, int z) => low + new Vector3(x * step.x, y * step.y, z * step.z);
        var far = new float[nx, ny, nz];
        for (int x = 0; x < nx; x++) for (int y = 0; y < ny; y++) for (int z = 0; z < nz; z++) far[x, y, z] = air(Grid(x, y, z));
        Vector3 Slope(Vector3 p)
        {
            const float e = 0.12f;
            var s = new Vector3(air(p + Vector3.right * e) - air(p - Vector3.right * e), air(p + Vector3.up * e) - air(p - Vector3.up * e), air(p + Vector3.forward * e) - air(p - Vector3.forward * e));
            return s.sqrMagnitude < 1e-12f ? Vector3.down : s.normalized;
        }
        // One corner in every cell the surface goes through
        var number = new int[nx, ny, nz];
        var at = new List<Vector3>(); var normal = new List<Vector3>(); var colour = new List<Color>(); var triangles = new List<int>();
        for (int x = 0; x < nx - 1; x++) for (int y = 0; y < ny - 1; y++) for (int z = 0; z < nz - 1; z++)
        {
            number[x, y, z] = -1;
            Vector3 sum = Vector3.zero;
            int hits = 0;
            for (int i = 0; i < 8; i++) for (int axis = 0; axis < 3; axis++)
            {
                if ((i >> axis & 1) == 1) continue;
                int j = i | 1 << axis;
                float a = far[x + (i & 1), y + (i >> 1 & 1), z + (i >> 2)], b = far[x + (j & 1), y + (j >> 1 & 1), z + (j >> 2)];
                if (a < 0f == b < 0f) continue;
                sum += Vector3.Lerp(Grid(x + (i & 1), y + (i >> 1 & 1), z + (i >> 2)), Grid(x + (j & 1), y + (j >> 1 & 1), z + (j >> 2)), a / (a - b));
                hits++;
            }
            if (hits == 0) continue;
            number[x, y, z] = at.Count;
            Vector3 p = sum / hits, n = -Slope(p);
            at.Add(p); normal.Add(n); colour.Add(paint(p, n));
        }
        Part part = Get(material);
        void Face(int a, int b, int c)
        {
            Vector3 flat = Vector3.Cross(at[b] - at[a], at[c] - at[a]), out_ = normal[a] + normal[b] + normal[c];
            if (flat.sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(flat, out_) < 0f) { (b, c) = (c, b); flat = -flat; }
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
            // Soft light, but each face picks one side for its picture
            float x = Mathf.Abs(flat.x), y = Mathf.Abs(flat.y), z = Mathf.Abs(flat.z);
            foreach (int i in new[] { a, b, c })
            {
                part.triangles.Add(part.at.Count);
                part.at.Add(at[i]); part.normal.Add(normal[i]); part.colour.Add(colour[i]);
                part.uv.Add(y > x && y > z ? new Vector2(at[i].x, at[i].z) : x > z ? new Vector2(at[i].z, at[i].y) : new Vector2(at[i].x, at[i].y));
            }
        }
        void Four(int a, int b, int c, int d) { if (a < 0 || b < 0 || c < 0 || d < 0) return; Face(a, b, c); Face(a, c, d); }
        for (int x = 1; x < nx - 1; x++) for (int y = 1; y < ny - 1; y++) for (int z = 1; z < nz - 1; z++)
        {
            bool open = far[x, y, z] < 0f;
            if (open != far[x + 1, y, z] < 0f) Four(number[x, y - 1, z - 1], number[x, y, z - 1], number[x, y, z], number[x, y - 1, z]);
            if (open != far[x, y + 1, z] < 0f) Four(number[x - 1, y, z - 1], number[x, y, z - 1], number[x, y, z], number[x - 1, y, z]);
            if (open != far[x, y, z + 1] < 0f) Four(number[x - 1, y - 1, z], number[x, y - 1, z], number[x, y, z], number[x - 1, y, z]);
        }
        GameObject body = Solid("Cave", Vector3.zero, Quaternion.identity);
        var mesh = new Mesh { name = "Cave", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(at);
        mesh.SetTriangles(triangles, 0);
        body.AddComponent<MeshCollider>().sharedMesh = mesh;
        return body;
    }

    /// <summary>A flat-topped slab with any outline seen from above. Used for ceilings and balconies.</summary>
    public GameObject Slab(string material, Vector3[] outline, float bottom, float top, Color topColour, Color underColour)
    {
        Vector3 middle = Vector3.zero;
        foreach (Vector3 p in outline) middle += p / outline.Length;
        Vector3 At(int i, float y) => new Vector3(outline[i % outline.Length].x, y, outline[i % outline.Length].z);
        Quad(material, At(0, top), At(1, top), At(2, top), At(3, top), Vector3.up, topColour);
        Quad(material, At(0, bottom), At(1, bottom), At(2, bottom), At(3, bottom), Vector3.down, underColour);
        for (int i = 0; i < outline.Length; i++)
            Quad(material, At(i, bottom), At(i + 1, bottom), At(i + 1, top), At(i, top), (At(i, 0) + At(i + 1, 0)) * 0.5f - new Vector3(middle.x, 0, middle.z), topColour);
        var corners = new Vector3[outline.Length * 2];
        for (int i = 0; i < outline.Length; i++) { corners[i * 2] = At(i, bottom); corners[i * 2 + 1] = At(i, top); }
        GameObject body = Solid("Slab", Vector3.zero, Quaternion.identity);
        Hull(body, corners);
        // Real triangles for the top and underside, both ways round: the walking map reads these
        var faces = new List<int>();
        for (int side = 0; side < 2; side++)
            for (int i = 1; i + 1 < outline.Length; i++)
            {
                int a = side, b = i * 2 + side, d = i * 2 + 2 + side;
                faces.AddRange(new[] { a, b, d, a, d, b });
            }
        body.GetComponent<MeshCollider>().sharedMesh.triangles = faces.ToArray();
        return body;
    }

    GameObject Solid(string name, Vector3 at, Quaternion turn)
    {
        var body = new GameObject(name) { isStatic = true };
        body.transform.SetParent(room, false);
        body.transform.SetPositionAndRotation(at, turn);
        return body;
    }

    static void Hull(GameObject body, Vector3[] corners)
    {
        var triangles = new List<int>();
        for (int i = 0; i + 2 < corners.Length; i++) triangles.AddRange(new[] { i, i + 1, i + 2 });
        var mesh = new Mesh { name = "Hull", vertices = corners, triangles = triangles.ToArray() };
        var hull = body.AddComponent<MeshCollider>();
        hull.convex = true;
        hull.sharedMesh = mesh;
    }

    public static MoveSurface Feel(GameObject body, MoveSurface.Sound sound, bool grabbable = false, float jump = 1f, float slip = 0f)
    {
        var feel = body.AddComponent<MoveSurface>();
        feel.sound = sound;
        feel.grabbable = grabbable;
        feel.jump = jump;
        feel.slip = slip;
        return feel;
    }

    // ---- Light ----

    /// <summary>Works out the light at every corner. The sky is a round opening straight up.</summary>
    public void Bake(Vector3 sky, float skyRadius, Color daylight, Color ambientUp, Color ambientDown)
    {
        Physics.SyncTransforms();
        var feelers = new Vector3[40];
        for (int i = 0; i < feelers.Length; i++)
        {
            float y = 1f - (i + 0.5f) / feelers.Length, r = Mathf.Sqrt(1f - y * y), a = i * 2.39996f;
            feelers[i] = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
        }
        var openings = new Vector3[skyRadius > 0f ? 14 : 0]; // no sky, no daylight
        for (int i = 0; i < openings.Length; i++)
        {
            float r = Mathf.Sqrt((i + 0.5f) / openings.Length) * skyRadius, a = i * 2.39996f;
            openings[i] = sky + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
        }
        var known = new Dictionary<(Vector3Int, Vector3Int), Color>();
        foreach (Part part in parts.Values)
            for (int i = 0; i < part.at.Count; i++)
            {
                Color albedo = part.colour[i];
                Color light = Color.white;
                if (albedo.a < 0.5f)
                {
                    Vector3 n = part.normal[i], p = part.at[i] + n * 0.05f;
                    var key = (Vector3Int.RoundToInt(p * 50f), Vector3Int.RoundToInt(n * 20f));
                    if (!known.TryGetValue(key, out light)) known[key] = light = LightAt(p, n, feelers, openings, daylight, ambientUp, ambientDown);
                }
                // Bright spots roll off gently, then a square root, which the shader undoes.
                float F(float v) => Mathf.Sqrt(1f - Mathf.Exp(-1.25f * v));
                part.colour[i] = albedo.a < 0.5f
                    ? new Color(F(albedo.r * light.r), F(albedo.g * light.g), F(albedo.b * light.b), 1f)
                    : new Color(Mathf.Sqrt(albedo.r), Mathf.Sqrt(albedo.g), Mathf.Sqrt(albedo.b), 1f);
            }
    }

    Color LightAt(Vector3 p, Vector3 n, Vector3[] feelers, Vector3[] openings, Color daylight, Color ambientUp, Color ambientDown)
    {
        // How shut in is it?
        Quaternion turn = Quaternion.FromToRotation(Vector3.up, n);
        float open = 0f, total = 0f;
        foreach (Vector3 feeler in feelers)
        {
            float weight = feeler.y;
            total += weight;
            open += weight * (Physics.Raycast(p, turn * feeler, out RaycastHit hit, 3.5f, 1, QueryTriggerInteraction.Ignore) ? Mathf.Sqrt(hit.distance / 3.5f) * 0.9f : 1f);
        }
        Color light = Color.Lerp(ambientDown, ambientUp, n.y * 0.5f + 0.5f) * Mathf.Pow(open / total, 1.5f);

        foreach (Vector3 opening in openings)
        {
            Vector3 to = opening - p;
            float far = to.magnitude;
            to /= far;
            float facing = Mathf.Clamp01((Vector3.Dot(n, to) + 0.15f) / 1.15f) * Mathf.Clamp01(to.y);
            if (facing <= 0f || Physics.Raycast(p, to, far, 1, QueryTriggerInteraction.Ignore)) continue;
            light += daylight * (facing / (1f + far * far / 500f) / openings.Length);
        }
        foreach (Lamp lamp in lamps)
        {
            Vector3 to = lamp.at - p;
            float far = to.magnitude;
            if (far > lamp.reach * 4f) continue;
            to /= far;
            float facing = Mathf.Clamp01((Vector3.Dot(n, to) + 0.25f) / 1.25f);
            if (facing <= 0f || Physics.Raycast(p, to, far, 1, QueryTriggerInteraction.Ignore)) continue;
            light += lamp.colour * (facing / (1f + far * far / (lamp.reach * lamp.reach)));
        }
        return light;
    }

    // ---- Saving ----

    Mesh ToMesh(string name, params string[] order)
    {
        var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        var at = new List<Vector3>(); var normal = new List<Vector3>(); var uv = new List<Vector2>(); var colour = new List<Color32>();
        var starts = new List<int>();
        foreach (string key in order)
        {
            Part part = parts[key];
            starts.Add(at.Count);
            at.AddRange(part.at); normal.AddRange(part.normal); uv.AddRange(part.uv);
            foreach (Color c in part.colour) colour.Add(c);
        }
        mesh.SetVertices(at); mesh.SetNormals(normal); mesh.SetUVs(0, uv); mesh.SetColors(colour);
        mesh.subMeshCount = order.Length;
        for (int i = 0; i < order.Length; i++) mesh.SetTriangles(parts[order[i]].triangles, i, true, starts[i]);
        mesh.RecalculateBounds();
        return mesh;
    }

    public int Corners { get { int n = 0; foreach (Part part in parts.Values) n += part.at.Count; return n; } }

    /// <summary>Saves every material's mesh into one file and puts them in the room.</summary>
    public void Place(string path, Func<string, Material> material)
    {
        AssetDatabase.DeleteAsset(path);
        bool first = true;
        foreach (string key in parts.Keys)
        {
            Mesh mesh = ToMesh(key, key);
            if (first) AssetDatabase.CreateAsset(mesh, path); else AssetDatabase.AddObjectToAsset(mesh, path);
            first = false;
            var shown = new GameObject("Look " + key) { isStatic = true };
            shown.transform.SetParent(room, false);
            shown.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = shown.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material(key);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        AssetDatabase.SaveAssets();
    }

    /// <summary>Saves the shapes as one mesh with a part for each material, keeping its file so links to it still work.</summary>
    public Mesh Save(string path, params string[] order)
    {
        Mesh made = ToMesh(System.IO.Path.GetFileNameWithoutExtension(path), order), old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!old) { AssetDatabase.CreateAsset(made, path); return made; }
        EditorUtility.CopySerialized(made, old);
        return old;
    }
}
