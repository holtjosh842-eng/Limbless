using System.Collections.Generic;
using UnityEngine;

/// <summary>A monster body built from thin rods that follow the head and hands. Each monster draws its own shape.</summary>
[DefaultExecutionOrder(120)]
public abstract class RodBody : MonoBehaviour
{
    public Transform head, left, right;
    public Material wire, eye;
    [Tooltip("The player's own body: hides the head and chest, which would block the view.")] public bool ownView;
    /// <summary>Which way the surface it is on faces: up on a floor, down on a ceiling.</summary>
    [System.NonSerialized] public Vector3 surface = Vector3.up;

    /// <summary>0 to 1: how ready its big move is, and how hard it just hit. For bodies that show it.</summary>
    [System.NonSerialized] public float power, jolt;

    public static readonly List<RodBody> All = new List<RodBody>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => All.Clear();

    // Blood that landed on this body. It dries off slowly.
    float soaked, shownSoak;
    Renderer[] wetParts;
    static MaterialPropertyBlock coat;
    static readonly int Blood = Shader.PropertyToID("_Blood");
    public float Soaked => soaked;

    public void Soak(float by)
    {
        soaked = Mathf.Clamp01(Mathf.Max(soaked + by * 0.35f, by));
        var found = new List<Renderer>(GetComponentsInChildren<Renderer>(true));
        foreach (Transform hand in new[] { left, right }) if (hand && hand.TryGetComponent(out Renderer own)) found.Add(own); // your own hands
        found.RemoveAll(r => !r.sharedMaterial || !r.sharedMaterial.HasProperty(Blood));
        wetParts = found.ToArray();
        ShowSoak();
    }

    void ShowSoak()
    {
        shownSoak = soaked;
        coat ??= new MaterialPropertyBlock();
        coat.SetFloat(Blood, soaked);
        if (wetParts != null) foreach (Renderer part in wetParts) if (part) part.SetPropertyBlock(soaked > 0f ? coat : null);
    }

    void OnDisable()
    {
        All.Remove(this);
        if (soaked == 0f) return;
        soaked = 0f;
        ShowSoak();
    }

    readonly List<Transform> rods = new List<Transform>();
    int used;
    protected bool placed;

    void OnEnable() { placed = false; All.Add(this); }
    void LateUpdate()
    {
        Pose();
        if (soaked <= 0f) return;
        soaked = Mathf.Max(0f, soaked - Time.deltaTime / 100f);
        if (shownSoak - soaked > 0.02f || soaked == 0f) ShowSoak();
    }

    public void Pose()
    {
        used = 0;
        Draw();
        placed = true;
        for (int i = used; i < rods.Count; i++) rods[i].gameObject.SetActive(false);
    }

    protected abstract void Draw();
    protected static Vector3 Bend(Vector3 a, Vector3 b, float bone, Vector3 towards)
    {
        Vector3 line = b - a;
        float half = line.magnitude * 0.5f;
        float out_ = Mathf.Sqrt(Mathf.Max(0.0004f, bone * bone - half * half));
        Vector3 dir = Vector3.ProjectOnPlane(towards, line);
        return (a + b) * 0.5f + (dir.sqrMagnitude < 1e-6f ? Vector3.up : dir.normalized) * out_;
    }

    protected void Rod(Vector3 a, Vector3 b, float radius)
    {
        if (used == rods.Count) rods.Add(Shape("Rod", PrimitiveType.Capsule, wire));
        Transform rod = rods[used++];
        rod.gameObject.SetActive(true);
        Vector3 line = b - a;
        float length = Mathf.Max(line.magnitude, 0.001f);
        rod.SetPositionAndRotation((a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, line / length));
        rod.localScale = new Vector3(radius * 2f, length * 0.5f + radius * 0.5f, radius * 2f);
    }

    protected Transform Ball(string name, Material material) => Shape(name, PrimitiveType.Sphere, material);

    protected Transform Shape(string name, PrimitiveType type, Material material)
    {
        var shape = GameObject.CreatePrimitive(type);
        shape.name = name;
        var solid = shape.GetComponent<Collider>();
        solid.enabled = false;
        if (Application.isPlaying) Destroy(solid); else DestroyImmediate(solid);
        shape.transform.SetParent(transform, true);
        shape.GetComponent<Renderer>().sharedMaterial = material;
        return shape.transform;
    }
}
