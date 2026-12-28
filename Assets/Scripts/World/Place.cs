using System.Collections.Generic;
using UnityEngine;

/// <summary>How big the map is, and where on it people can safely be put down.</summary>
public class Place : MonoBehaviour
{
    public float radius = 18f;
    [Tooltip("Clear places on the floor, spread over the whole map. Empty on small maps.")] public Vector3[] spots = new Vector3[0];
    static Place here;
    static readonly Vector3[] none = new Vector3[0];

    void OnEnable() => here = this;

    public static bool Inside(Vector3 point) => !here || new Vector2(point.x, point.z).magnitude < here.radius;

    /// <summary>Places on the floor to walk to or appear at. Empty on small maps.</summary>
    public static IReadOnlyList<Vector3> Spots => here ? here.spots : none;
}
