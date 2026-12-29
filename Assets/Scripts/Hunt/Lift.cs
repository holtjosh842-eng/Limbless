using UnityEngine;

/// <summary>The lift deck. When survivors escape it rises up the shaft and carries whoever is on it.</summary>
public class Lift : MonoBehaviour
{
    [Tooltip("The old lift is stuck above this, so it stops here.")] public float top = 11.2f;
    public float seconds = 8.5f, wait = 0.8f, radius = 2.7f;
    public GameObject rail;

    AudioSource motor;
    AudioClip clunk;

    public float Height { get; private set; }

    void Awake()
    {
        motor = gameObject.AddComponent<AudioSource>();
        motor.spatialBlend = 0.6f;
        motor.minDistance = 4f;
        motor.loop = true;
        // Whole numbers of waves in one second, so the loop has no click
        motor.clip = Synth.Make("Motor", 1f, t => (Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.4f + Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.2f) * (0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 9f * t)));
        clunk = Synth.Make("Clunk", 0.6f, t => Mathf.Sin(2f * Mathf.PI * 70f * t) * Mathf.Exp(-t * 12f) + Mathf.Sin(2f * Mathf.PI * 311f * t) * 0.3f * Mathf.Exp(-t * 16f));
        rail.SetActive(false);
    }

    /// <summary>Height for a time since it left. Starts and stops gently, because sudden moves make people feel sick.</summary>
    public float At(float time)
    {
        float t = Mathf.Clamp01((time - wait) / seconds);
        return top * t * t * t * (t * (t * 6f - 15f) + 10f);
    }

    /// <summary>Is this head over the deck?</summary>
    public bool Holds(Vector3 head) => new Vector2(head.x, head.z).magnitude < radius + 0.15f && head.y > Height - 0.3f && head.y < Height + 3f;

    /// <summary>Moves the deck and says how far it went.</summary>
    public float MoveTo(float height, bool leaving)
    {
        float by = height - Height;
        if (leaving != rail.activeSelf)
        {
            rail.SetActive(leaving);
            if (leaving) motor.PlayOneShot(Sounds.Any(clunk));
        }
        bool moving = leaving && height > 0.001f && height < top - 0.02f;
        if (moving != motor.isPlaying)
        {
            if (moving) motor.Play();
            else { motor.Stop(); if (leaving && height > 1f) motor.PlayOneShot(Sounds.Any(clunk)); }
        }
        if (by == 0f) return 0f;
        Height = height;
        transform.position = Vector3.up * height;
        Physics.SyncTransforms();
        return by;
    }
}
