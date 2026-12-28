using UnityEngine;

/// <summary>One smooth arm that bends, from inside the shoulder to inside the palm, so there are no seams at the elbow or wrist.</summary>
public class BentArm
{
    const int Rings = 18, Sides = 10;
    public readonly Transform shape;
    readonly Mesh mesh;
    readonly Vector3[] points = new Vector3[(Rings + 1) * (Sides + 1)], normals = new Vector3[(Rings + 1) * (Sides + 1)];
    readonly float[] thick;

    /// <summary>"thick" is the radius at even steps along the arm. "colour" is asked for each place along it; alpha is how much of the player's colour shows.</summary>
    public BentArm(Transform parent, Material material, float[] thick, System.Func<float, Color> colour, float fur)
    {
        this.thick = thick;
        var made = new GameObject("Arm", typeof(MeshFilter), typeof(MeshRenderer));
        shape = made.transform;
        shape.SetParent(parent, false);
        made.GetComponent<Renderer>().sharedMaterial = material;
        mesh = new Mesh { name = "Bent Arm" };
        mesh.MarkDynamic();
        made.GetComponent<MeshFilter>().sharedMesh = mesh;

        var colours = new Color32[points.Length];
        var kinds = new Vector2[points.Length];
        var rest = new Vector4[points.Length];
        var triangles = new int[Rings * Sides * 6];
        for (int i = 0, k = 0; i <= Rings; i++)
            for (int s = 0; s <= Sides; s++)
            {
                int p = i * (Sides + 1) + s;
                float t = i / (float)Rings, a = s * Mathf.PI * 2f / Sides;
                Color c = colour(t);
                colours[p] = new Color(Mathf.Sqrt(c.r), Mathf.Sqrt(c.g), Mathf.Sqrt(c.b), c.a);
                kinds[p] = new Vector2(fur, 0f);
                // The fur is painted on the straight arm, so it doesn't slide about when it bends
                rest[p] = new Vector4(Mathf.Cos(a) * 0.055f, t * 0.6f, Mathf.Sin(a) * 0.055f, 1f);
                if (i == Rings || s == Sides) continue;
                int q = p + Sides + 1;
                triangles[k++] = p; triangles[k++] = q; triangles[k++] = p + 1;
                triangles[k++] = p + 1; triangles[k++] = q; triangles[k++] = q + 1;
            }
        mesh.vertices = points;
        mesh.colors32 = colours;
        mesh.SetUVs(0, kinds);
        mesh.SetUVs(1, rest);
        mesh.triangles = triangles;
    }

    public void Free()
    {
        if (Application.isPlaying) Object.Destroy(mesh); else Object.DestroyImmediate(mesh);
    }

    /// <summary>"out_" is which way the arm leaves the shoulder, "along" which way the hand points.</summary>
    public void Pose(Vector3 shoulder, Vector3 out_, Vector3 elbow, Vector3 wrist, Vector3 along, float size)
    {
        shape.SetPositionAndRotation(shoulder, Quaternion.identity);
        shape.localScale = Vector3.one;
        float upper = (elbow - shoulder).magnitude, lower = (wrist - elbow).magnitude;
        Vector3 bend = (wrist - shoulder).normalized, side = Vector3.Cross(out_, bend);
        if (side.sqrMagnitude < 1e-4f) side = Vector3.Cross(out_, Vector3.up + Vector3.right * 0.1f);
        Vector3 before = out_;
        for (int i = 0; i <= Rings; i++)
        {
            float t = i / (float)Rings;
            bool first = t < 0.5f;
            float u = first ? t * 2f : t * 2f - 1f;
            Vector3 a = first ? shoulder : elbow, b = first ? elbow : wrist;
            Vector3 ta = first ? out_ * (upper * 0.7f) : bend * (lower * 0.8f), tb = first ? bend * (upper * 0.8f) : along * (lower * 0.7f);
            float u2 = u * u, u3 = u2 * u;
            Vector3 middle = a * (2 * u3 - 3 * u2 + 1) + ta * (u3 - 2 * u2 + u) + b * (3 * u2 - 2 * u3) + tb * (u3 - u2);
            Vector3 way = a * (6 * u2 - 6 * u) + ta * (3 * u2 - 4 * u + 1) + b * (6 * u - 6 * u2) + tb * (3 * u2 - 2 * u);
            way = way.sqrMagnitude < 1e-8f ? before : way.normalized;
            side = Vector3.ProjectOnPlane(Quaternion.FromToRotation(before, way) * side, way).normalized;
            before = way;
            Vector3 other = Vector3.Cross(way, side);
            float at = t * (thick.Length - 1);
            int k = Mathf.Min((int)at, thick.Length - 2);
            float r = Mathf.Lerp(thick[k], thick[k + 1], Mathf.SmoothStep(0f, 1f, at - k)) * size;
            for (int s = 0; s <= Sides; s++)
            {
                float angle = s * Mathf.PI * 2f / Sides;
                Vector3 n = side * Mathf.Cos(angle) + other * Mathf.Sin(angle);
                int p = i * (Sides + 1) + s;
                points[p] = middle - shoulder + n * r;
                normals[p] = n;
            }
        }
        mesh.vertices = points;
        mesh.normals = normals;
        mesh.RecalculateBounds();
    }
}
