using UnityEngine;

/// <summary>How a surface feels under the hands. Surfaces without this hold firmly and sound like stone.</summary>
public class MoveSurface : MonoBehaviour
{
    public enum Sound { Stone, Wood, Metal, Soft }

    [Range(0f, 1f), Tooltip("0 holds firmly, 1 is ice.")] public float slip;
    [Tooltip("Jump strength from this surface.")] public float jump = 1f;
    [Tooltip("Can be held with the grip button, for climbing.")] public bool grabbable;
    public Sound sound;
}
