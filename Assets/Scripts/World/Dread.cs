using UnityEngine;

/// <summary>What being hunted sounds like from inside: your heart beats faster the nearer a monster is, and there is a low drone while one is after you.</summary>
public class Dread : MonoBehaviour
{
    public Hunt hunt;
    public float hears = 17f;

    AudioSource heart, chase;
    AudioClip beat;
    float nextBeat, after;

    /// <summary>For tests: how near it feels, from 0 to 1, and how loud the drone is.</summary>
    public float Near { get; private set; }
    public float Drone => chase ? chase.volume : 0f;

    void Start()
    {
        heart = Inside();
        chase = Inside();
        chase.clip = Sounds.Get("Chase");
        chase.loop = true;
        chase.volume = 0f;
        // Lub-dub. No recording needed: it is only two soft thumps
        beat = Synth.Make("Heart", 0.45f, t => Thump(t, 58f) + 0.75f * Thump(t - 0.17f, 68f));
    }

    static float Thump(float t, float hertz) => t < 0f ? 0f : Mathf.Sin(2f * Mathf.PI * (hertz * t + 0.9f * (1f - Mathf.Exp(-t * 40f)))) * Mathf.Exp(-t * 22f) * 0.9f;

    AudioSource Inside()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.spatialBlend = 0f;
        source.playOnAwake = false;
        source.bypassListenerEffects = true;
        return source;
    }

    void Update()
    {
        bool prey = hunt.Playing && (hunt.MyRole == Role.Survivor || hunt.MyRole == Role.Held);
        Vector3 me = hunt.picker.body.head.position;
        float near = float.MaxValue;
        bool hunted = hunt.MyRole == Role.Held;
        if (prey)
        {
            foreach (HuntBot bot in hunt.bots)
            {
                if (!bot.isActiveAndEnabled) continue;
                near = Mathf.Min(near, (bot.head.position - me).magnitude);
                hunted |= bot.Target == hunt.MyId;
            }
            foreach (NetPlayer person in NetPlayer.All)
            {
                if (person.role.Value != Role.Monster || person == NetPlayer.Mine) continue;
                float far = (person.head.position - me).magnitude;
                near = Mathf.Min(near, far);
                hunted |= far < 9f && !Physics.Linecast(me, person.head.position, 1, QueryTriggerInteraction.Ignore);
            }
        }
        Near = Mathf.Clamp01(1f - (near - 2.5f) / (hears - 2.5f));
        if (Near > 0.02f && Time.time > nextBeat)
        {
            nextBeat = Time.time + Mathf.Lerp(1.15f, 0.42f, Near);
            heart.PlayOneShot(beat, 0.15f + 0.6f * Near);
            if (Near > 0.6f) { Monster.Buzz(UnityEngine.XR.XRNode.LeftHand, 0.12f * Near, 0.04f); Monster.Buzz(UnityEngine.XR.XRNode.RightHand, 0.12f * Near, 0.04f); }
        }
        // Quick to come, slow to leave
        after = hunted ? 2.5f : after - Time.deltaTime;
        float want = prey && after > 0f ? 0.5f : 0f;
        chase.volume = Mathf.MoveTowards(chase.volume, want, Time.deltaTime * (want > chase.volume ? 0.6f : 0.14f));
        if (chase.volume > 0f != chase.isPlaying) { if (chase.volume > 0f) chase.Play(); else chase.Stop(); }
    }
}
