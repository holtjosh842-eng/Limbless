using UnityEngine;
using UnityEngine.XR;

/// <summary>A knock, a small buzz and a puff of dust when a player's hand lands. Each kind of surface sounds different.</summary>
[DefaultExecutionOrder(106)]
public class HandSounds : MonoBehaviour
{
    public ArmLocomotion body;
    public MonsterPicker picker;
    public Material dust;
    [Tooltip("Hand speed, in metres a second, for the loudest knock.")] public float loudSpeed = 4f;

    /// <summary>Tells others: left hand, kind of surface, loudness.</summary>
    public static event System.Action<bool, int, float> Tapped;

    static AudioClip[] clips;
    readonly AudioSource[] voices = new AudioSource[2];
    readonly Vector3[] before = new Vector3[2];
    readonly float[] speed = new float[2], quiet = new float[2];
    readonly bool[] held = new bool[2];
    ParticleSystem puff;

    static float Noise(float t, float rough) => (Mathf.PerlinNoise(t * rough, 3.7f) - 0.5f) * 2f;
    static float Tone(float t, float hertz, float fade) => Mathf.Sin(2f * Mathf.PI * hertz * t) * Mathf.Exp(-t * fade);

    /// <summary>In the same order as <see cref="MoveSurface.Sound"/>.</summary>
    public static AudioClip[] Clips => clips ??= new[]
    {
        Synth.Make("Stone", 0.16f, t => Noise(t, 2600f) * Mathf.Exp(-t * 55f) * 0.9f + Tone(t, 135f, 38f) * 0.6f),
        Synth.Make("Wood", 0.22f, t => Tone(t, 210f, 26f) * 0.6f + Tone(t, 523f, 45f) * 0.3f + Noise(t, 1500f) * Mathf.Exp(-t * 90f) * 0.6f),
        Synth.Make("Metal", 0.7f, t => Tone(t, 417f, 9f) * 0.3f + Tone(t, 1130f, 13f) * 0.2f + Tone(t, 1873f, 18f) * 0.12f + Noise(t, 5000f) * Mathf.Exp(-t * 120f) * 0.6f),
        Synth.Make("Soft", 0.2f, t => Noise(t, 500f) * Mathf.Exp(-t * 28f) * 0.7f + Tone(t, 80f, 24f) * 0.4f)
    };

    void Start()
    {
        for (int i = 0; i < 2; i++)
        {
            voices[i] = new GameObject("Hand Sound").AddComponent<AudioSource>();
            voices[i].transform.SetParent(i == 0 ? body.left.visual : body.right.visual, false);
            voices[i].spatialBlend = 0.7f;
            voices[i].playOnAwake = false;
        }
        _ = Clips;
        puff = MakePuff();
    }

    ParticleSystem MakePuff()
    {
        var made = new GameObject("Hand Dust").AddComponent<ParticleSystem>();
        made.Stop();
        var main = made.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = 0.45f;
        main.startSpeed = 0.5f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
        main.startColor = new Color(0.8f, 0.75f, 0.65f, 0.16f);
        main.maxParticles = 40;
        var emission = made.emission;
        emission.enabled = false;
        var shape = made.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 0.03f;
        var fade = made.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = g;
        made.GetComponent<ParticleSystemRenderer>().sharedMaterial = dust;
        return made;
    }

    void Update()
    {
        Listen(0, body.left, XRNode.LeftHand);
        Listen(1, body.right, XRNode.RightHand);
    }

    void Listen(int i, ArmLocomotion.Hand hand, XRNode node)
    {
        float dt = Mathf.Max(Time.deltaTime, 0.001f);
        // Measured from the head, so falling or being thrown doesn't count as swinging.
        Vector3 at = hand.tracked.position - body.head.position;
        speed[i] = Mathf.Max((at - before[i]).magnitude / dt, speed[i] * Mathf.Exp(-dt * 25f));
        before[i] = at;
        quiet[i] -= dt;
        bool landed = hand.touching && !held[i];
        held[i] = hand.touching;
        if (!landed || quiet[i] > 0f || picker.Current) return;

        quiet[i] = 0.08f;
        float hit = Mathf.Clamp01((speed[i] + Mathf.Max(0f, -body.Velocity.y) * 0.3f) / loudSpeed);
        if (hit < 0.06f) return;
        int kind = hand.surface ? (int)hand.surface.sound : 0;
        voices[i].pitch = Random.Range(0.92f, 1.08f);
        voices[i].PlayOneShot(Sounds.Any(Clips[kind]), 0.15f + 0.6f * hit);
        Monster.Buzz(node, 0.15f + 0.45f * hit, 0.03f);
        Tapped?.Invoke(i == 0, kind, hit);
        if (hit < 0.35f) return;
        puff.transform.SetPositionAndRotation(hand.position, Quaternion.LookRotation(hand.normal));
        puff.Emit(5);
    }
}
