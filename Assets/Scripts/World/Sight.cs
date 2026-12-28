using UnityEngine;

/// <summary>
/// Draws only the parts of the map that can be seen from where you are. Which part can see which is worked out when the
/// map is built, so this costs nothing on the headset.
/// </summary>
[DefaultExecutionOrder(120)]
public class Sight : MonoBehaviour
{
    [System.Serializable]
    public class Part
    {
        public string name;
        public Bounds[] boxes;
        public Renderer[] shown;
        [Tooltip("Numbers of the parts you can see from in here, itself included.")] public int[] sees;
    }

    public Part[] parts;
    public Transform eye;
    int now = -1;

    /// <summary>The part a point is in, or -1.</summary>
    public int Find(Vector3 point)
    {
        // Usually still where it was
        if (now >= 0 && Has(parts[now], point)) return now;
        for (int i = 0; i < parts.Length; i++) if (Has(parts[i], point)) return i;
        return -1;
    }

    static bool Has(Part part, Vector3 point)
    {
        foreach (Bounds box in part.boxes) if (box.Contains(point)) return true;
        return false;
    }

    void LateUpdate()
    {
        int at = Find(eye.position);
        if (at < 0 || at == now) return;
        now = at;
        for (int i = 0; i < parts.Length; i++)
        {
            bool show = System.Array.IndexOf(parts[at].sees, i) >= 0;
            foreach (Renderer part in parts[i].shown) part.enabled = show;
        }
    }
}
