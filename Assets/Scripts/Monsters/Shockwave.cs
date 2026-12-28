using UnityEngine;

/// <summary>A flat ring that spreads along the floor and fades. Shows a hit without shaking the camera, which makes people sick in VR.</summary>
public class Shockwave : MonoBehaviour
{
    const int Points = 48;
    static readonly Shockwave[] pool = new Shockwave[6];
    static int next;

    LineRenderer line;
    float radius, seconds, age;

    public static void Show(Vector3 at, float radius, float seconds)
    {
        if (!Application.isPlaying) return;
        next = (next + 1) % pool.Length;
        if (!pool[next]) pool[next] = Make();
        Shockwave wave = pool[next];
        wave.transform.position = at + Vector3.up * 0.04f;
        wave.radius = radius;
        wave.seconds = seconds;
        wave.age = 0f;
        wave.Draw();
        wave.gameObject.SetActive(true);
    }

    static Shockwave Make()
    {
        var wave = new GameObject("Shockwave").AddComponent<Shockwave>();
        wave.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // lies flat
        var line = wave.line = wave.gameObject.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = Points;
        line.alignment = LineAlignment.TransformZ;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.sharedMaterial = Resources.Load<Material>("Shockwave");
        return wave;
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= seconds) gameObject.SetActive(false);
        else Draw();
    }

    void Draw()
    {
        float t = Mathf.Clamp01(age / seconds), size = radius * (1f - (1f - t) * (1f - t));
        line.widthMultiplier = Mathf.Min(0.3f, radius * 0.12f) * (1f - t);
        for (int i = 0; i < Points; i++)
        {
            float a = i * Mathf.PI * 2f / Points;
            line.SetPosition(i, new Vector3(Mathf.Cos(a) * size, Mathf.Sin(a) * size, 0f));
        }
    }
}
