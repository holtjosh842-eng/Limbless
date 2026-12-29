using UnityEngine;

/// <summary>Makes a voice deeper or higher without slowing it down: two short pieces of the sound are read at another speed and faded into each other.</summary>
[RequireComponent(typeof(AudioSource))]
public class VoicePitch : MonoBehaviour
{
    [Tooltip("1 leaves it alone.")] public float pitch = 1f;
    /// <summary>How loud it was just now.</summary>
    public float Level => level;

    const int Size = 8192, Window = 2400; // a twentieth of a second
    readonly float[][] past = { new float[Size], new float[Size] };
    int at;
    float place;
    volatile float level;

    // On the sound thread, so nothing is made here
    void OnAudioFilterRead(float[] data, int channels)
    {
        float rate = pitch, loud = 0f;
        int used = Mathf.Min(channels, 2);
        for (int i = 0; i < data.Length; i += channels)
        {
            float next = (place + 0.5f) % 1f, fade = Mathf.Sin(place * Mathf.PI), other = Mathf.Sin(next * Mathf.PI);
            fade *= fade;
            other *= other;
            for (int c = 0; c < used; c++)
            {
                float now = data[i + c];
                past[c][at] = now;
                loud = Mathf.Max(loud, Mathf.Abs(now));
                if (Mathf.Abs(rate - 1f) > 0.01f) data[i + c] = Read(past[c], place * Window) * fade + Read(past[c], next * Window) * other;
            }
            at = (at + 1) & (Size - 1);
            place = (place + (1f - rate) / Window + 1f) % 1f;
        }
        level = Mathf.Max(loud, level * 0.9f);
    }

    float Read(float[] from, float behind)
    {
        float p = at - behind + Size;
        int i = (int)p;
        return Mathf.Lerp(from[i & (Size - 1)], from[(i + 1) & (Size - 1)], p - i);
    }
}
