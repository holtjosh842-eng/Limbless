using UnityEngine;

/// <summary>Changes the fog and the light on people as you walk from one place to the next. The map's own light is already baked in.</summary>
public class Mood : MonoBehaviour
{
    [System.Serializable]
    public struct Area
    {
        public string name;
        public Vector2 low, high; // x and z
        public Color fog, light;
        public float near, far, sun;
        public bool Has(Vector3 p) => p.x > low.x && p.x < high.x && p.z > low.y && p.z < high.y;
    }

    public Area[] areas;
    [Tooltip("For tunnels and anywhere else.")] public Area between;
    public Light sun;
    public Camera view;
    public float seconds = 1.2f;

    Color fog, light;
    float near, far, bright;

    void Start() => Blend(1f);
    void Update() => Blend(1f - Mathf.Exp(-Time.deltaTime * 3f / seconds));

    /// <summary>The place a point is in.</summary>
    public Area At(Vector3 point)
    {
        foreach (Area area in areas) if (area.Has(point)) return area;
        return between;
    }

    public void Blend(float by)
    {
        Area to = At(view.transform.position);
        fog = Color.Lerp(fog, to.fog, by);
        light = Color.Lerp(light, to.light, by);
        near = Mathf.Lerp(near, to.near, by);
        far = Mathf.Lerp(far, to.far, by);
        bright = Mathf.Lerp(bright, to.sun, by);
        RenderSettings.fogColor = view.backgroundColor = fog;
        RenderSettings.fogStartDistance = near;
        RenderSettings.fogEndDistance = far;
        RenderSettings.ambientSkyColor = light * 0.85f;
        RenderSettings.ambientEquatorColor = light * 0.62f;
        RenderSettings.ambientGroundColor = light * 0.38f;
        sun.color = Color.Lerp(light, Color.white, 0.5f);
        sun.intensity = bright;
    }
}
