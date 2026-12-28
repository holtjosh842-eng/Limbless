using UnityEngine;

/// <summary>How big the map is, so nobody is put down outside a round one.</summary>
public class Place : MonoBehaviour
{
    public float radius = 18f;
    static Place here;

    void OnEnable() => here = this;

    public static bool Inside(Vector3 point) => !here || new Vector2(point.x, point.z).magnitude < here.radius;
}
