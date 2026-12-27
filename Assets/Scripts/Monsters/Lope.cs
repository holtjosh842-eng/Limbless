using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

/// <summary>
/// Lope, the fast hunter. Slap the floor with one hand then the other in a steady rhythm and every clean beat makes it
/// faster. A broken rhythm or a sharp corner costs speed. Hold both grips, pull both hands back, then throw them
/// forward to pounce. A (or M on a keyboard) switches between player and monster while testing.
/// </summary>
[DefaultExecutionOrder(110)]
public class Lope : MonoBehaviour
{
    public ArmLocomotion body;
    public LopeLook look;
    public TextMesh sign;

    [Header("Gallop")]
    public int maxBeats = 8;
    public float topStride = 1.75f;
    [Tooltip("Shortest and longest time between slaps that still counts as a rhythm.")] public Vector2 beatTime = new Vector2(0.14f, 0.7f);
    [Tooltip("How uneven the rhythm may be. 0.4 is 40% early or late.")] public float forgiveness = 0.4f;
    [Tooltip("Turning more than this between beats costs speed.")] public float cornerDegrees = 40f;

    [Header("Pounce")]
    public float chargeTime = 0.2f;
    public float pounceSpeed = 9f;
    public float pounceLift = 3.6f;
    public float cooldown = 3f;

    [Header("Arms")]
    public float monsterArms = 1.35f;

    public bool Active { get; private set; }
    public int Beats { get; private set; }
    public bool Charged { get; private set; }
    public int Catches { get; private set; }
    public float Cooling { get; private set; }

    float playerArms, sinceBeat, lastGap, charge, forgetCharge, thrust, reachWas, offLeft, offRight;
    int lastHand;
    Vector3 beatPlace, beatHeading;
    InputAction swap;
    AudioSource voice;
    AudioClip thud, ready, leap;

    void Awake()
    {
        swap = new InputAction("Change Body", InputActionType.Button, "<XRController>{RightHand}/{PrimaryButton}");
        swap.AddBinding("<Keyboard>/m");
        voice = gameObject.AddComponent<AudioSource>();
        voice.spatialBlend = 0f;
        voice.playOnAwake = false;
        thud = Synth.Make("Thud", 0.16f, t => Mathf.Sin(2f * Mathf.PI * (52f * t + 2.2f * (1f - Mathf.Exp(-t * 40f)))) * Mathf.Exp(-t * 26f));
        ready = Synth.Make("Ready", 0.25f, t => Mathf.Sin(2f * Mathf.PI * (180f + 500f * t) * t) * 0.35f * Mathf.Exp(-t * 8f));
        leap = Synth.Make("Leap", 0.5f, t => (Mathf.PerlinNoise(t * 900f, 0f) - 0.5f) * 1.2f * Mathf.Sin(Mathf.PI * t / 0.5f));
    }

    void OnEnable() => swap?.Enable();
    void OnDisable() => swap?.Disable();
    void Start() => WriteSign();

    void Update()
    {
        if (swap.WasPressedThisFrame()) SetActive(!Active);
        Tick(Time.deltaTime);
        if (Active && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame && Cooling <= 0f) Pounce();
    }

    public void SetActive(bool on)
    {
        if (on == Active) return;
        Active = on;
        if (on) { playerArms = body.armScale; body.armScale = monsterArms; }
        else body.armScale = playerArms;
        Lose(0);
        Charged = false;
        charge = Cooling = 0f;
        if (look) look.gameObject.SetActive(on);
        body.left.visual.GetComponent<Renderer>().enabled = !on;
        body.right.visual.GetComponent<Renderer>().enabled = !on;
        WriteSign();
    }

    /// <summary>One frame of monster rules, after the body has moved. Public for tests.</summary>
    public void Tick(float dt)
    {
        if (!Active || dt <= 0f) return;
        Cooling = Mathf.Max(0f, Cooling - dt);
        Gallop(dt);
        WatchForPounce(dt);
        // Ease into the new speed, so a beat feels like a shove and not a jerk.
        float want = Mathf.Lerp(1f, topStride, Beats / (float)maxBeats);
        body.stride = Mathf.MoveTowards(body.stride, want, dt * 1.5f);
    }

    void Gallop(float dt)
    {
        sinceBeat += dt;
        if (Landed(body.left, ref offLeft, dt)) Beat(1);
        if (Landed(body.right, ref offRight, dt)) Beat(2);
        if (sinceBeat > beatTime.y * 1.4f && Beats > 0) Lose(0);
    }

    // A hand counts as landing only if it was really lifted first, so a shaky hold isn't a drum roll.
    static bool Landed(ArmLocomotion.Hand hand, ref float off, float dt)
    {
        if (!hand.touching) { off += dt; return false; }
        bool landed = off > 0.05f && hand.normal.y > 0.6f;
        off = 0f;
        return landed;
    }

    void Beat(int hand)
    {
        float gap = sinceBeat;
        if (gap < 0.08f) { lastHand = 0; return; } // both hands together is a jump, not a beat

        Vector3 here = body.head.position, heading = here - beatPlace;
        heading.y = 0f;
        bool other = lastHand != 0 && hand != lastHand;
        bool steady = lastGap <= 0f || Mathf.Abs(gap - lastGap) <= lastGap * forgiveness;
        bool inTime = gap >= beatTime.x && gap <= beatTime.y;
        bool corner = beatHeading.sqrMagnitude > 0.04f && heading.sqrMagnitude > 0.04f && Vector3.Angle(beatHeading, heading) > cornerDegrees;

        if (corner) Lose(Beats / 2);
        else if (other && steady && inTime) Beats = Mathf.Min(maxBeats, Beats + 1);
        else if (lastHand != 0) Lose(Beats / 2);

        lastHand = hand;
        lastGap = gap;
        sinceBeat = 0f;
        beatPlace = here;
        beatHeading = heading;

        float power = Beats / (float)maxBeats;
        Buzz(hand == 1 ? XRNode.LeftHand : XRNode.RightHand, 0.15f + 0.45f * power, 0.05f);
        Play(thud, 0.35f + 0.5f * power, 0.9f + 0.5f * power);
    }

    void Lose(int left)
    {
        Beats = left;
        if (left > 0) return;
        lastHand = 0;
        lastGap = 0f;
        sinceBeat = 0f;
        beatHeading = Vector3.zero;
        beatPlace = body.head.position;
        body.stride = 1f;
    }

    void WatchForPounce(float dt)
    {
        Vector3 ahead = Vector3.ProjectOnPlane(body.head.forward, Vector3.up).normalized;
        float l = Vector3.Dot(body.left.tracked.position - body.head.position, ahead);
        float r = Vector3.Dot(body.right.tracked.position - body.head.position, ahead);
        float reach = (l + r) * 0.5f;
        thrust = Mathf.Lerp(thrust, (reach - reachWas) / dt, 1f - Mathf.Exp(-dt * 40f));
        reachWas = reach;

        bool gripping = body.left.gripHeld && body.right.gripHeld;
        if (gripping && Mathf.Max(l, r) < 0.08f && Cooling <= 0f)
        {
            charge += dt;
            if (charge >= chargeTime)
            {
                if (!Charged)
                {
                    Play(ready, 0.6f, 1f);
                    Buzz(XRNode.LeftHand, 0.5f, 0.12f);
                    Buzz(XRNode.RightHand, 0.5f, 0.12f);
                }
                Charged = true;
                forgetCharge = 0.6f;
            }
        }
        else charge = 0f;

        if (!Charged) return;
        if (thrust > 1.2f && reach > 0.05f) { Pounce(); return; }
        forgetCharge -= dt;
        if (forgetCharge <= 0f) Charged = false;
    }

    /// <summary>Leaps where the player is looking.</summary>
    public void Pounce()
    {
        Vector3 look = body.head.forward;
        Vector3 ahead = Vector3.ProjectOnPlane(look, Vector3.up).normalized;
        float up = pounceLift + Mathf.Clamp(look.y, 0f, 0.8f) * 4f;
        body.Launch(ahead * pounceSpeed + Vector3.up * up);
        Charged = false;
        charge = 0f;
        Cooling = cooldown;
        Play(leap, 0.8f, 1f);
        Buzz(XRNode.LeftHand, 0.9f, 0.2f);
        Buzz(XRNode.RightHand, 0.9f, 0.2f);
    }

    public void Caught()
    {
        Catches++;
        Buzz(XRNode.LeftHand, 1f, 0.15f);
        Buzz(XRNode.RightHand, 1f, 0.15f);
        WriteSign();
    }

    void WriteSign()
    {
        if (!sign) return;
        sign.text = Active ? "LOPE   caught: " + Catches + "\nslap the floor in rhythm to speed up\ngrip both, pull back, throw forward to pounce"
                           : "press A to become LOPE";
    }

    void Play(AudioClip clip, float volume, float pitch)
    {
        if (!voice || !clip) return;
        voice.pitch = pitch;
        voice.PlayOneShot(clip, volume);
    }

    static void Buzz(XRNode node, float strength, float seconds)
    {
        if (!Application.isPlaying) return;
        var device = InputDevices.GetDeviceAtXRNode(node);
        if (device.isValid) device.SendHapticImpulse(0, Mathf.Clamp01(strength), seconds);
    }
}

/// <summary>Makes placeholder sounds from maths, so the prototype needs no sound files.</summary>
public static class Synth
{
    public static AudioClip Make(string name, float seconds, Func<float, float> wave)
    {
        const int rate = 44100;
        var data = new float[(int)(seconds * rate)];
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)rate;
            data[i] = Mathf.Clamp(wave(t) * Mathf.Clamp01((seconds - t) * 100f), -1f, 1f);
        }
        var clip = AudioClip.Create(name, data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
