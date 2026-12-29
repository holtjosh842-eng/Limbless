using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The mixed recordings in Resources/Sounds (made by SoundBaker). Several files with numbers are variations of one sound,
/// and Any() picks a different one each time, so nothing sounds like a machine.
/// </summary>
public static class Sounds
{
    static Dictionary<string, List<AudioClip>> bank;
    static readonly Dictionary<AudioClip, List<AudioClip>> family = new Dictionary<AudioClip, List<AudioClip>>();
    static readonly Dictionary<List<AudioClip>, int> last = new Dictionary<List<AudioClip>, int>();

    class Speaker { public AudioSource source; public AudioLowPassFilter muffle; }
    static readonly List<Speaker> speakers = new List<Speaker>();
    static int next;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Fresh()
    {
        bank = null;
        family.Clear();
        last.Clear();
        speakers.Clear();
        next = 0;
    }

    static void Load()
    {
        bank = new Dictionary<string, List<AudioClip>>();
        foreach (AudioClip clip in Resources.LoadAll<AudioClip>("Sounds"))
        {
            string name = clip.name.StartsWith("Loop ") ? clip.name.Substring(5) : clip.name.Substring(0, clip.name.LastIndexOf(' '));
            if (!bank.TryGetValue(name, out List<AudioClip> list)) bank[name] = list = new List<AudioClip>();
            list.Add(clip);
            family[clip] = list;
        }
    }

    /// <summary>The first version of a sound, or null if there is no recording of it.</summary>
    public static AudioClip Get(string name)
    {
        if (bank == null) Load();
        return bank.TryGetValue(name, out List<AudioClip> list) ? list[0] : null;
    }

    /// <summary>Another version of the same sound, never the same one twice in a row.</summary>
    public static AudioClip Any(AudioClip clip)
    {
        if (!clip || !family.TryGetValue(clip, out List<AudioClip> list) || list.Count < 2) return clip;
        int before = last.TryGetValue(list, out int n) ? n : -1, pick = Random.Range(0, before < 0 ? list.Count : list.Count - 1);
        if (before >= 0 && pick >= before) pick++;
        last[list] = pick;
        return list[pick];
    }

    /// <summary>Plays a sound at a place. It fades out over the range, and walls in between muffle it.</summary>
    public static void At(AudioClip clip, Vector3 place, float loud = 1f, float range = 34f, float pitch = 0f)
    {
        if (!clip || !Application.isPlaying) return;
        Camera ears = Camera.main;
        float far = ears ? (ears.transform.position - place).magnitude : 0f;
        if (far > range) return;
        Speaker s = Free();
        s.source.transform.position = place;
        s.source.maxDistance = range;
        s.source.pitch = pitch > 0f ? pitch : Random.Range(0.95f, 1.05f);
        bool wall = ears && far > 0.6f && Physics.Linecast(ears.transform.position, place + (ears.transform.position - place) / far * 0.25f, 1, QueryTriggerInteraction.Ignore);
        s.muffle.enabled = wall;
        s.source.clip = Any(clip);
        s.source.volume = Mathf.Clamp01(loud) * (wall ? 0.65f : 1f);
        s.source.Play();
    }

    static Speaker Free()
    {
        speakers.RemoveAll(s => !s.source);
        foreach (Speaker s in speakers) if (!s.source.isPlaying) return s;
        // The oldest gives way, so there are never more than this many
        if (speakers.Count >= 18) return speakers[next++ % speakers.Count];
        var made = new GameObject("Speaker").AddComponent<AudioSource>();
        made.playOnAwake = false;
        Place(made);
        var muffle = made.gameObject.AddComponent<AudioLowPassFilter>();
        muffle.cutoffFrequency = 1200f;
        var speaker = new Speaker { source = made, muffle = muffle };
        speakers.Add(speaker);
        return speaker;
    }

    static readonly AnimationCurve fade = new AnimationCurve(new Keyframe(0f, 1f, 0f, 0f), new Keyframe(0.05f, 1f, 0f, -5f), new Keyframe(0.2f, 0.45f, -2f, -2f), new Keyframe(0.5f, 0.14f, -0.5f, -0.5f), new Keyframe(1f, 0f, -0.1f, 0f));

    /// <summary>Makes a source sound like it is somewhere: full up close, nothing at its longest distance.</summary>
    public static void Place(AudioSource source, float range = 34f)
    {
        source.spatialBlend = 1f;
        source.dopplerLevel = 0f;
        source.maxDistance = range;
        source.rolloffMode = AudioRolloffMode.Custom;
        source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, fade);
    }
}
