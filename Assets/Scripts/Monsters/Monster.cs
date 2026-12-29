using UnityEngine;
using UnityEngine.XR;

/// <summary>What every monster shares: its arms, its body, its sounds and its buzzes.</summary>
public abstract class Monster : MonoBehaviour
{
    public ArmLocomotion body;
    public RodBody look;
    [Tooltip("Arm length as this monster.")] public float arms = 1.35f;

    public bool Active { get; private set; }
    public abstract string Title { get; }
    public abstract string Help { get; }
    /// <summary>True while survivors wouldn't notice it.</summary>
    public virtual bool Unseen => false;
    /// <summary>How much further away survivors notice it. 1 is normal.</summary>
    public virtual float Loudness => 1f;
    /// <summary>False for helpers, whose touch does something else.</summary>
    public virtual bool Catches => true;
    /// <summary>This hand is busy with something of its own and can't grab people.</summary>
    public virtual bool HandFull(bool leftHand) => false;
    /// <summary>Extra metres it can catch from right now.</summary>
    public virtual float ExtraReach => 0f;

    /// <summary>Tells others about a sound: which monster, which of its sounds, volume and pitch.</summary>
    public static event System.Action<Monster, int, float, float> Heard;

    readonly System.Collections.Generic.List<AudioClip> clips = new System.Collections.Generic.List<AudioClip>();
    float playerArms;
    AudioSource voice;

    protected virtual void Awake()
    {
        voice = gameObject.AddComponent<AudioSource>();
        voice.spatialBlend = 0f;
        voice.playOnAwake = false;
    }

    public void SetActive(bool on)
    {
        if (on == Active) return;
        Active = on;
        if (on) { playerArms = body.armScale; body.armScale = arms; }
        else body.armScale = playerArms;
        body.stride = 1f;
        if (look) look.gameObject.SetActive(on);
        body.left.visual.GetComponent<Renderer>().enabled = !on;
        body.right.visual.GetComponent<Renderer>().enabled = !on;
        Changed(on);
    }

    protected abstract void Changed(bool on);

    public AudioClip Clip(int index) => clips[index];

    protected AudioClip Make(string name, float seconds, System.Func<float, float> wave)
    {
        clips.Add(Synth.Make(name, seconds, wave));
        return clips[clips.Count - 1];
    }

    protected void Play(AudioClip clip, float volume, float pitch)
    {
        if (!voice || !clip) return;
        voice.pitch = pitch;
        voice.PlayOneShot(Sounds.Any(clip), volume);
        Heard?.Invoke(this, clips.IndexOf(clip), volume, pitch);
    }

    public static void Buzz(XRNode node, float strength, float seconds)
    {
        if (!Application.isPlaying) return;
        var device = InputDevices.GetDeviceAtXRNode(node);
        if (device.isValid) device.SendHapticImpulse(0, Mathf.Clamp01(strength), seconds);
    }
}
