using System.Collections.Generic;
using UnityEngine;

/// <summary>A wall Tonne can smash. It falls into blocks, then comes back after a while so the test room stays usable.</summary>
public class WeakWall : MonoBehaviour
{
    public static readonly List<WeakWall> All = new List<WeakWall>();

    [Tooltip("Different for each wall, from 0 to 30.")] public int id;
    public float returnAfter = 15f;
    public bool Broken { get; private set; }

    readonly List<Rigidbody> blocks = new List<Rigidbody>();
    Collider solid;
    Renderer shown;
    Bounds bounds;
    float age;
    AudioSource voice;
    AudioClip crumble;

    void Awake()
    {
        solid = GetComponent<Collider>();
        shown = GetComponent<Renderer>();
        bounds = solid.bounds;
        voice = gameObject.AddComponent<AudioSource>();
        voice.spatialBlend = 1f;
        voice.minDistance = 3f;
        crumble = Synth.Make("Crumble", 0.8f, t => (Mathf.PerlinNoise(t * 900f, 4f) - 0.5f) * 2f * Mathf.Exp(-t * 5f) * (0.5f + 0.5f * Mathf.PerlinNoise(t * 25f, 8f)));
    }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    public float Distance(Vector3 point) => Mathf.Sqrt(bounds.SqrDistance(point));

    public void Break(Vector3 from)
    {
        if (Broken) return;
        Broken = true;
        age = 0f;
        solid.enabled = shown.enabled = false;
        voice.PlayOneShot(Sounds.Any(crumble));

        if (blocks.Count == 0) MakeBlocks();
        int i = 0;
        ForEachBlock((at, size) =>
        {
            Rigidbody block = blocks[i++];
            block.transform.SetPositionAndRotation(at, Quaternion.identity);
            block.transform.localScale = size;
            block.gameObject.SetActive(true);
            Vector3 away = at - from;
            block.linearVelocity = away.normalized * Mathf.Lerp(5f, 1.5f, away.magnitude / 3f) + Vector3.up;
            block.angularVelocity = Random.insideUnitSphere * 4f;
        });
    }

    void Update()
    {
        if (!Broken) return;
        age += Time.deltaTime;
        if (age > 3f && blocks[0].gameObject.activeSelf)
        {
            float left = 1f - (age - 3f);
            foreach (Rigidbody block in blocks)
            {
                if (left <= 0f) block.gameObject.SetActive(false);
                else block.transform.localScale *= Mathf.Clamp01(1f - Time.deltaTime * 3f);
            }
        }
        // Never come back on top of someone.
        if (!NetMatch.IsGuest && age >= returnAfter && !Occupied()) Restore();
    }

    public void Restore()
    {
        if (!Broken) return;
        Broken = false;
        solid.enabled = shown.enabled = true;
        foreach (Rigidbody block in blocks) block.gameObject.SetActive(false);
    }

    bool Occupied()
    {
        foreach (Runner runner in Runner.All)
            if (Distance(runner.transform.position + Vector3.up * 0.7f) < 0.8f) return true;
        foreach (NetPlayer player in NetPlayer.All)
            if (Distance(player.head.position) < 1.5f) return true;
        return Camera.main && Distance(Camera.main.transform.position) < 1.5f;
    }

    void MakeBlocks() => ForEachBlock((at, size) =>
    {
        var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = "Wall Block";
        block.layer = 2; // Ignore Raycast: hands and workers pass through the rubble
        block.GetComponent<Renderer>().sharedMaterial = shown.sharedMaterial;
        var weight = block.AddComponent<Rigidbody>();
        weight.mass = 5f;
        blocks.Add(weight);
    });

    // Cuts the wall into blocks about half a metre across.
    void ForEachBlock(System.Action<Vector3, Vector3> each)
    {
        Vector3 size = bounds.size;
        int nx = Count(size.x), ny = Count(size.y), nz = Count(size.z);
        var part = new Vector3(size.x / nx, size.y / ny, size.z / nz);
        for (int x = 0; x < nx; x++)
            for (int y = 0; y < ny; y++)
                for (int z = 0; z < nz; z++)
                    each(bounds.min + Vector3.Scale(part, new Vector3(x + 0.5f, y + 0.5f, z + 0.5f)), part * 0.94f);
    }

    static int Count(float length) => Mathf.Max(1, Mathf.RoundToInt(length / 0.5f));
}
