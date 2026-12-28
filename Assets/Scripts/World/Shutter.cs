using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// A steel shutter that rolls down across a way. Push the lit button on either side: green when it is open, red when it
/// is shut. Monsters can't work the button; they have to break it down. The host decides, like the weak walls.
/// </summary>
[DefaultExecutionOrder(109)]
public class Shutter : MonoBehaviour
{
    public static readonly List<Shutter> All = new List<Shutter>();
    public const int Strength = 3;
    const float RollTime = 0.4f, GoneFor = 30f;

    [Tooltip("Different for each one, from 0 to 15.")] public int id;
    [Tooltip("How wide the way is, and how high the shutter hangs.")] public float wide = 3.4f, high = 2.7f;
    [Tooltip("Hangs from its top edge.")] public Transform panel;
    public Collider solid;
    public MeshFilter[] buttons;
    public Mesh go, stop, dead;
    public ArmLocomotion body;
    public MonsterPicker picker;

    public bool Shut { get; private set; }
    public bool Smashed { get; private set; }
    int hits, heard;
    float down, gone, wait, jolt;
    bool wasShut, wasSmashed;
    readonly float[] rest = new float[2], fast = new float[2];
    readonly Vector3[] was = new Vector3[2];
    static AudioClip roll, bang, burst;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => All.Clear();
    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Awake()
    {
        solid.enabled = false;
        panel.gameObject.SetActive(false);
        if (roll) return;
        roll = Synth.Make("Shutter", 0.45f, t => (Mathf.PerlinNoise(t * 1400f, 2f) - 0.5f) * 0.9f * (Mathf.Sin(t * 150f) > 0f ? 1f : 0.35f) + (t > 0.38f ? Mathf.Sin(t * 420f) * 0.6f : 0f));
        bang = Synth.Make("Shutter Bang", 0.7f, t => (Mathf.Sin(2f * Mathf.PI * 88f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 311f * t) * 0.3f + Mathf.Sin(2f * Mathf.PI * 743f * t) * 0.2f) * Mathf.Exp(-t * 8f) + (Mathf.PerlinNoise(t * 3000f, 5f) - 0.5f) * Mathf.Exp(-t * 40f));
        burst = Synth.Make("Shutter Burst", 1.2f, t => (Mathf.PerlinNoise(t * 1900f, 8f) - 0.5f) * 1.8f * Mathf.Exp(-t * 4f) + Mathf.Sin(2f * Mathf.PI * (120f - 50f * t) * t) * 0.6f * Mathf.Exp(-t * 5f));
    }

    // ---- For everyone ----

    static Shutter Get(int id) => All.Find(s => s.id == id);

    /// <summary>Somebody pushed the button.</summary>
    public static void Ask(int id, bool shut)
    {
        if (NetMatch.IsGuest) { NetPlayer.Mine.DoorRpc((byte)id, shut); return; }
        Shutter door = Get(id);
        if (!door || door.Smashed || door.Shut == shut) return;
        door.Shut = shut;
        door.hits = 0;
    }

    /// <summary>A monster hit it.</summary>
    public static void AskBash(int id, int hard)
    {
        if (NetMatch.IsGuest) { NetPlayer.Mine.BashRpc((byte)id, (byte)hard); return; }
        Shutter door = Get(id);
        if (!door || !door.Shut || door.Smashed) return;
        door.hits += hard;
        if (door.hits < Strength) return;
        door.hits = 0;
        door.Shut = false;
        door.Smashed = true;
        door.gone = GoneFor;
    }

    public static void OpenAll()
    {
        if (NetMatch.IsGuest) return;
        foreach (Shutter door in All) { door.Shut = door.Smashed = false; door.hits = 0; }
    }

    /// <summary>Everything the others need to know, in three numbers.</summary>
    public static void Pack(out int shut, out int smashed, out int hits)
    {
        shut = smashed = hits = 0;
        foreach (Shutter door in All)
        {
            if (door.Shut) shut |= 1 << door.id;
            if (door.Smashed) smashed |= 1 << door.id;
            hits |= Mathf.Min(door.hits, 3) << (door.id * 2);
        }
    }

    /// <summary>A shut one right in front of somebody walking.</summary>
    public static Shutter Ahead(Vector3 feet, Vector3 way, float reach)
    {
        foreach (Shutter door in All)
            if (door.Shut && door.solid.enabled && door.Crosses(feet, feet + way * reach)) return door;
        return null;
    }

    /// <summary>The one whose line was stepped over, if any.</summary>
    public static Shutter Crossed(Vector3 before, Vector3 after)
    {
        foreach (Shutter door in All) if (door.Crosses(before, after)) return door;
        return null;
    }

    bool Crosses(Vector3 a, Vector3 b)
    {
        if ((a - transform.position).sqrMagnitude > 36f) return false;
        Vector3 p = transform.InverseTransformPoint(a), q = transform.InverseTransformPoint(b);
        return p.z > 0f != q.z > 0f && Mathf.Abs(p.x) < wide * 0.5f + 0.3f && Mathf.Abs(p.y) < 1.5f;
    }

    // ---- Each frame ----

    void Update()
    {
        float dt = Time.deltaTime;
        if (NetMatch.IsGuest)
        {
            Shut = (NetMatch.Live.shut.Value >> id & 1) == 1;
            Smashed = (NetMatch.Live.smashed.Value >> id & 1) == 1;
            hits = NetMatch.Live.hits.Value >> (id * 2) & 3;
        }
        else if (Smashed && (gone -= dt) <= 0f) Smashed = false;

        if (Smashed && !wasSmashed) Burst();
        else if (Shut != wasShut) Say(roll, 0.8f);
        if (hits > heard) { Say(bang, 1f); jolt = 1f; }
        wasShut = Shut;
        wasSmashed = Smashed;
        heard = hits;

        // Waits above anybody who is standing under it
        if (!Shut) down = Mathf.MoveTowards(down, 0f, dt / RollTime);
        else if (down >= 1f || !SomebodyUnder()) down = Mathf.MoveTowards(down, 1f, dt / RollTime);
        if (Smashed) down = 0f;
        bool show = down > 0.01f, block = down >= 1f;
        if (panel.gameObject.activeSelf != show) panel.gameObject.SetActive(show);
        if (solid.enabled != block) solid.enabled = block;
        if (show)
        {
            jolt = Mathf.MoveTowards(jolt, 0f, dt * 4f);
            panel.localScale = new Vector3(1f, down, 1f);
            panel.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 70f) * 1.6f * jolt + hits * 1.3f, 0f, 0f);
        }
        Mesh want = Smashed ? dead : Shut ? stop : go;
        foreach (MeshFilter button in buttons) if (button.sharedMesh != want) button.sharedMesh = want;

        wait -= dt;
        if ((body.head.position - transform.position).sqrMagnitude > 16f) { was[0] = was[1] = Vector3.zero; return; }
        Touch(0, body.left, XRNode.LeftHand, dt);
        Touch(1, body.right, XRNode.RightHand, dt);
    }

    void Touch(int h, ArmLocomotion.Hand hand, XRNode node, float dt)
    {
        // How fast the arm swings, whatever the body is doing
        Vector3 arm = hand.tracked.position - body.head.position;
        if (was[h] != Vector3.zero && dt > 0f) fast[h] = Mathf.Max((arm - was[h]).magnitude / dt, fast[h] * Mathf.Exp(-dt * 12f));
        was[h] = arm;
        rest[h] -= dt;
        if (!body.enabled) return; // in a monster's hand

        if (picker.Current && picker.Current.Catches)
        {
            Vector3 at = transform.InverseTransformPoint(hand.position);
            if (h == 1 && picker.Current is Splutter { Running: true })
            {
                // The saw goes through it in about a second, as long as the blade is in it
                Vector3 tip = transform.InverseTransformPoint(hand.position + hand.visual.forward * Splutter.BladeTo);
                if (!Shut || down < 1f || rest[h] > 0f || (at.z > 0f == tip.z > 0f && Mathf.Abs(tip.z) > 0.1f) || Mathf.Abs(at.x) > wide * 0.5f) return;
                rest[h] = 0.35f;
                Monster.Buzz(node, 1f, 0.3f);
                AskBash(id, 1);
                return;
            }
            if (!Shut || down < 1f || rest[h] > 0f || fast[h] < 2f || Mathf.Abs(at.z) > 0.22f || Mathf.Abs(at.x) > wide * 0.5f || at.y > high) return;
            rest[h] = 0.35f;
            Monster.Buzz(node, 1f, 0.12f);
            AskBash(id, picker.Current is Tonne ? Strength : 1);
            return;
        }
        if (wait > 0f || Smashed) return;
        foreach (MeshFilter button in buttons)
        {
            if ((hand.position - button.transform.position).magnitude > 0.19f) continue;
            if (rest[h] > 0f) { rest[h] = 0.12f; return; } // has to be taken away first
            rest[h] = 0.12f;
            wait = 0.5f;
            Monster.Buzz(node, 0.7f, 0.08f);
            Ask(id, !Shut);
            return;
        }
    }

    bool SomebodyUnder()
    {
        bool At(Vector3 p)
        {
            Vector3 q = transform.InverseTransformPoint(p);
            return Mathf.Abs(q.z) < 0.42f && Mathf.Abs(q.x) < wide * 0.5f + 0.2f && q.y > -0.5f && q.y < high + 0.6f;
        }
        if (At(body.head.position)) return true;
        foreach (NetPlayer person in NetPlayer.All) if (At(person.head.position)) return true;
        foreach (Runner runner in Runner.All) if (At(runner.transform.position + Vector3.up * 0.5f)) return true;
        if (Hunt.Here) foreach (HuntBot bot in Hunt.Here.bots) if (bot.isActiveAndEnabled && At(bot.head.position)) return true;
        return false;
    }

    void Say(AudioClip clip, float loud) => AudioSource.PlayClipAtPoint(clip, transform.position + Vector3.up * 1.2f, loud);

    // It comes off and falls over, away from whoever is nearest
    void Burst()
    {
        Say(burst, 1f);
        Transform sheet = Instantiate(panel.gameObject, panel.position, panel.rotation).transform;
        sheet.localScale = Vector3.one;
        sheet.gameObject.SetActive(true);
        foreach (Transform part in sheet.GetComponentsInChildren<Transform>()) part.gameObject.layer = 2; // hands pass through it
        var box = sheet.gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, -high * 0.5f, 0f);
        box.size = new Vector3(wide * 0.9f, high * 0.96f, 0.06f);
        var weight = sheet.gameObject.AddComponent<Rigidbody>();
        weight.mass = 30f;
        float side = Mathf.Sign(transform.InverseTransformPoint(Pusher()).z);
        weight.linearVelocity = transform.forward * (-side * 3.2f) + Vector3.up * 0.8f;
        weight.angularVelocity = transform.right * (-side * 1.6f);
        Destroy(sheet.gameObject, 7f);
    }

    Vector3 Pusher()
    {
        Vector3 best = body.head.position;
        float near = picker.Current ? (best - transform.position).sqrMagnitude : 1e9f;
        if (Hunt.Here) foreach (HuntBot bot in Hunt.Here.bots)
            if (bot.isActiveAndEnabled && (bot.head.position - transform.position).sqrMagnitude is float a && a < near) { near = a; best = bot.head.position; }
        foreach (NetPlayer person in NetPlayer.All)
            if (person.monster.Value >= 0 && (person.head.position - transform.position).sqrMagnitude is float b && b < near) { near = b; best = person.head.position; }
        return best;
    }
}
