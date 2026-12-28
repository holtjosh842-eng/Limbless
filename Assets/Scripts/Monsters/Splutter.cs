using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

/// <summary>
/// Splutter, the one with the chainsaw. The saw is stuck to its right hand and has to be started like a real one: grip
/// the red handle on the saw with the left hand and yank it away. It runs for a while, cuts whoever it touches, goes
/// through shutters, and everyone hears it coming. Then it is out of puff and the cord has to be pulled again.
/// </summary>
[DefaultExecutionOrder(110)]
public class Splutter : Monster
{
    public float runTime = 10f;
    [Tooltip("How far, and how fast in metres a second, the cord has to be pulled.")] public float pull = 0.3f, pullSpeed = 1.1f;
    public float runningStride = 1.2f;
    /// <summary>The blade, from the hand outwards.</summary>
    public const float BladeFrom = 0.22f, BladeTo = 0.86f;
    /// <summary>Where the red handle sits on the saw.</summary>
    public static readonly Vector3 Handle = new Vector3(-0.1f, 0.07f, 0.08f);

    public float Left { get; private set; }
    public bool Running => Left > 0f;

    public override string Title => "SPLUTTER";
    public override string Help => "left hand: grip the red handle and yank it\nto start the saw. it cuts whoever it touches";
    public override float Loudness => Running ? 1.7f : 1f;
    public override bool HandFull(bool leftHand) => !leftHand || pulling;

    bool pulling, gripWas;
    float rate, nextCut, buzz;
    Vector3 leftWas;
    AudioClip cough, start, stop, cut;

    protected override void Awake()
    {
        base.Awake();
        cough = Make("Saw Cough", 0.45f, t => Engine(t, 38f + 60f * t) * 0.9f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t / 0.45f)));
        start = Make("Saw Starts", 0.8f, t => Engine(t, 40f + 90f * Mathf.Min(1f, t * 1.6f)) * Mathf.Min(1f, t * 8f));
        stop = Make("Saw Dies", 0.9f, t => Engine(t, 110f - 95f * t) * (1f - t / 0.9f));
        cut = Make("Saw Cuts", 0.6f, t => ((Mathf.PerlinNoise(t * 2600f, 3f) - 0.5f) * 1.4f + Mathf.Sin(2f * Mathf.PI * 690f * t) * 0.25f) * Mathf.Exp(-t * 3.5f));
    }

    /// <summary>A rough two-stroke sound.</summary>
    public static float Engine(float t, float hertz)
    {
        float turn = hertz * t % 1f;
        return (Mathf.Exp(-turn * 5f) * 1.5f - 0.35f) * 0.55f + Mathf.Sin(2f * Mathf.PI * hertz * 3f * t) * 0.18f + (Mathf.PerlinNoise(t * 2300f, 1f) - 0.5f) * 0.35f;
    }

    protected override void Changed(bool on)
    {
        Left = 0f;
        pulling = false;
        if (look) look.power = 0f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (!Active || dt <= 0f) return;
        Pull(dt);
        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame && !Running) StartSaw();
        bool ran = Running;
        Left = Mathf.Max(0f, Left - dt);
        if (ran && !Running) Play(stop, 0.9f, 1f);
        body.stride = Mathf.MoveTowards(body.stride, Running ? runningStride : 1f, dt);
        if (look)
        {
            look.power = Running ? 1f : 0f;
            ((SplutterLook)look).pulling = pulling;
        }
        if (Running) Saw(dt);
    }

    void Pull(float dt)
    {
        Transform saw = body.right.visual;
        Vector3 handle = saw.TransformPoint(Handle), at = body.left.visual.position, from = body.left.tracked.position - body.right.tracked.position;
        rate = Mathf.Max((from - leftWas).magnitude / dt, rate * Mathf.Exp(-dt * 10f));
        leftWas = from;
        bool pressed = body.left.gripHeld && !gripWas;
        gripWas = body.left.gripHeld;
        if (!pulling)
        {
            if (!pressed || Running || (at - handle).magnitude > 0.24f) return;
            pulling = true;
            Buzz(XRNode.LeftHand, 0.4f, 0.05f);
            return;
        }
        if (!body.left.gripHeld) { pulling = false; return; }
        if ((at - handle).magnitude < pull) return;
        pulling = false;
        if (rate > pullSpeed) StartSaw();
        else { Play(cough, 0.8f, 1f); Buzz(XRNode.RightHand, 0.5f, 0.15f); } // too gentle
    }

    /// <summary>Public for tests.</summary>
    public void StartSaw()
    {
        Left = runTime;
        Play(start, 1f, 1f);
        Buzz(XRNode.LeftHand, 0.8f, 0.1f);
        Buzz(XRNode.RightHand, 1f, 0.3f);
    }

    void Saw(float dt)
    {
        buzz -= dt;
        if (buzz <= 0f) { buzz = 0.05f; Buzz(XRNode.RightHand, 0.22f, 0.06f); }
        Transform hand = body.right.visual;
        Vector3 a = hand.position + hand.forward * BladeFrom, b = hand.position + hand.forward * BladeTo;
        if (Time.time < nextCut) return;
        // Bodies first: whatever is still on comes off
        foreach (Remains one in Remains.All)
            for (int i = 0; i <= 4; i++)
            {
                int piece = one.Near(Vector3.Lerp(a, b, i / 4f), 0.07f, out _);
                if (piece < 0 || piece == Remains.Chest || !one.Attached(piece)) continue;
                Ripper.Tear(one, piece);
                Bite();
                return;
            }
        if (Hunt.On && Hunt.Here.TryCut(a, b)) Bite();
    }

    void Bite()
    {
        nextCut = Time.time + 0.25f;
        Play(cut, 1f, 1f);
        Buzz(XRNode.RightHand, 1f, 0.2f);
    }
}
