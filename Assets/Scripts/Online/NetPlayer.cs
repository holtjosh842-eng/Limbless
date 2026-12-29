using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// One person in the room. Your own copy sends where your head and hands are; everyone else's copy shows their body.
/// Each player moves themselves, so movement never waits for the network. The host decides who got caught.
/// </summary>
[DefaultExecutionOrder(110)]
public class NetPlayer : NetworkBehaviour
{
    public static readonly List<NetPlayer> All = new List<NetPlayer>();
    public static NetPlayer Mine { get; private set; }

    public Transform head, left, right;
    public SurvivorLook survivor;
    [Tooltip("One per monster, in the picker's order.")] public RodBody[] looks;
    public float catchDistance = 0.95f, handReach = 0.45f;
    [Tooltip("Seconds after being caught when you can't be caught again.")] public float safeTime = 3f;

    /// <summary>Which monster this person is, or -1 for a player.</summary>
    public readonly NetworkVariable<int> monster = new NetworkVariable<int>(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    readonly NetworkVariable<Vector3> surface = new NetworkVariable<Vector3>(Vector3.up, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    readonly NetworkVariable<bool> ready = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    /// <summary>Place in the room, which sets the colour and where they start. Given by the host.</summary>
    public readonly NetworkVariable<int> slot = new NetworkVariable<int>(-1);
    /// <summary>What this person is in the hunt. Given by the host.</summary>
    public readonly NetworkVariable<Role> role = new NetworkVariable<Role>();
    public readonly NetworkVariable<int> catches = new NetworkVariable<int>();

    /// <summary>Tells the others which voice belongs to this body. A random number, not a name.</summary>
    public readonly NetworkVariable<FixedString64Bytes> voiceId = new NetworkVariable<FixedString64Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    /// <summary>The hat this person chose, or -1.</summary>
    public readonly NetworkVariable<int> hat = new NetworkVariable<int>(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    static readonly Color[] colours =
    {
        new Color(0.50f, 0.20f, 0.90f), new Color(0.06f, 0.62f, 0.14f), new Color(0.95f, 0.42f, 0.08f), new Color(0.10f, 0.38f, 0.92f),
        new Color(0.86f, 0.10f, 0.12f), new Color(0.95f, 0.78f, 0.12f), new Color(0.05f, 0.68f, 0.68f), new Color(0.95f, 0.32f, 0.62f)
    };

    public Color Colour => colours[Mathf.Max(0, slot.Value) % colours.Length];

    MonsterPicker picker;
    Tonne tonne;
    AudioSource voice;
    bool placed;
    float nextCatch, safeUntil;

    ArmLocomotion Rig => picker.body;
    Vector3 Spot => new Vector3(-2.25f + slot.Value % 4 * 1.5f, 1.2f, -6f - slot.Value / 4 * 1.5f);

    public override void OnNetworkSpawn()
    {
        All.Add(this);
        picker = FindAnyObjectByType<MonsterPicker>();
        tonne = picker.GetComponent<Tonne>();
        voice = head.gameObject.AddComponent<AudioSource>();
        Sounds.Place(voice, 40f);
        if (!IsOwner) head.gameObject.AddComponent<Muffled>();
        if (IsServer) slot.Value = FreeSlot();
        if (!IsOwner) return;
        Mine = this;
        if (UnityServices.State == ServicesInitializationState.Initialized && AuthenticationService.Instance.IsSignedIn) voiceId.Value = AuthenticationService.Instance.PlayerId;
        Monster.Heard += Send;
        tonne.Slammed += SendSlam;
        HandSounds.Tapped += SendTap;
        Ripper.Held += SendHold;
        Ripper.Ripped += SendRip;
        catches.OnValueChanged += CaughtSomeone;
    }

    public override void OnNetworkDespawn()
    {
        All.Remove(this);
        if (Mine != this) return;
        Mine = null;
        Monster.Heard -= Send;
        tonne.Slammed -= SendSlam;
        HandSounds.Tapped -= SendTap;
        Ripper.Held -= SendHold;
        Ripper.Ripped -= SendRip;
        catches.OnValueChanged -= CaughtSomeone;
    }

    int FreeSlot()
    {
        for (int i = 0; ; i++)
            if (!All.Exists(p => p != this && p.slot.Value == i)) return i;
    }

    void Update()
    {
        if (!IsSpawned || slot.Value < 0) return;
        if (IsOwner) TickMine();
        else Show();
    }

    // ---- My own copy ----

    void TickMine()
    {
        if (!placed) { placed = true; GoTo(Spot); }

        head.SetPositionAndRotation(Rig.head.position, Rig.head.rotation);
        left.SetPositionAndRotation(Rig.left.visual.position, Rig.left.visual.rotation);
        right.SetPositionAndRotation(Rig.right.visual.position, Rig.right.visual.rotation);

        if (hat.Value != Wallet.Hat) hat.Value = Wallet.Hat;

        Monster me = picker.Current;
        monster.Value = System.Array.IndexOf(picker.monsters, me);
        ready.Value = me && me.look && me.look.power > 0.5f;
        if (me && Vector3.Angle(surface.Value, me.look.surface) > 10f) surface.Value = me.look.surface;

        // In a hunt a monster has to take hold of people; see Ripper. Only Scraps work by touch.
        if (!me || Time.time < nextCatch || (Hunt.On ? !Hunt.Here.Playing || me.Catches : !me.Catches)) return;
        foreach (NetPlayer other in All)
        {
            if (other == this || (Hunt.On ? other.role.Value != Role.Survivor : other.monster.Value >= 0) || !Reaches(other, me)) continue;
            nextCatch = Time.time + 0.5f;
            if (me.Catches) CatchRpc(other.NetworkObject); else TagRpc(other.NetworkObject);
            return;
        }
    }

    bool Reaches(NetPlayer other, Monster me)
    {
        Vector3 face = other.head.position, chest = face + Vector3.down * 0.28f, gap = face - Rig.head.position;
        bool near = Mathf.Abs(gap.y) < 1.2f && new Vector2(gap.x, gap.z).magnitude < catchDistance + me.ExtraReach;
        foreach (ArmLocomotion.Hand hand in new[] { Rig.left, Rig.right })
            near |= (hand.position - face).magnitude < handReach || (hand.position - chest).magnitude < handReach;
        // Not through a wall
        return near && !Physics.Linecast(Rig.head.position, face, Rig.world, QueryTriggerInteraction.Ignore);
    }

    public void GoTo(Vector3 place)
    {
        Rig.Teleport(place);
        Jump(head, Rig.head);
        Jump(left, Rig.left.visual);
        Jump(right, Rig.right.visual);
    }

    // Tells the others it was a jump, so they don't see a slide across the room.
    static void Jump(Transform part, Transform to) => part.GetComponent<NetworkTransform>().Teleport(part.parent.InverseTransformPoint(to.position), to.rotation, Vector3.one);

    void CaughtSomeone(int before, int now) => picker.Caught();

    void Send(Monster from, int clip, float volume, float pitch) => HeardRpc((byte)System.Array.IndexOf(picker.monsters, from), (byte)clip, volume, pitch);

    void SendTap(bool leftHand, int kind, float loud) => TapRpc(leftHand, (byte)kind, loud);

    void SendHold(int who, int piece, bool leftHand, bool on, Vector3 speed) => HoldRpc(who, (byte)piece, leftHand, on, speed);
    void SendRip(int who, int piece) => RipRpc(who, (byte)piece);

    void SendSlam(Vector3 at, Vector3 ground)
    {
        if (IsServer) ShakeLoose(ground);
        SlamRpc(at, ground);
    }

    // Host only: a slam makes survivors near it drop their cores.
    void ShakeLoose(Vector3 ground)
    {
        if (!Hunt.On) return;
        foreach (NetPlayer person in All)
            if (person.role.Value == Role.Survivor && tonne.Hits(ground, person.head.position + Vector3.down * 0.5f)) Hunt.Here.DropAll((int)person.OwnerClientId);
    }

    // ---- Everyone else's copy ----

    void Show()
    {
        bool known = head.position.y > 0.05f; // no pose has arrived yet
        int body = monster.Value;
        survivor.gameObject.SetActive(known && body < 0 && role.Value != Role.Held); // held: only the limp body shows
        survivor.colour = Colour;
        survivor.hat = hat.Value;
        survivor.title = SurvivorLook.NameOf(slot.Value);
        for (int i = 0; i < looks.Length; i++) looks[i].gameObject.SetActive(known && i == body);
        if (body < 0) return;
        RodBody look = looks[body];
        if (look is LopeLook ape) ape.hat = Hunt.Here ? Hunt.Here.HatOf(this) : -1;
        look.surface = Vector3.Slerp(look.surface, surface.Value, 1f - Mathf.Exp(-Time.deltaTime * 8f));
        look.power = Mathf.MoveTowards(look.power, ready.Value ? 1f : 0f, Time.deltaTime * 5f);
        look.jolt = Mathf.MoveTowards(look.jolt, 0f, Time.deltaTime * 2f);
    }

    // ---- Messages ----

    [Rpc(SendTo.NotMe, Delivery = RpcDelivery.Unreliable)]
    void HeardRpc(byte from, byte clip, float volume, float pitch)
    {
        if (from >= picker.monsters.Length) return;
        voice.pitch = pitch;
        voice.PlayOneShot(Sounds.Any(picker.monsters[from].Clip(clip)), volume);
    }

    [Rpc(SendTo.NotMe, Delivery = RpcDelivery.Unreliable)]
    void TapRpc(bool leftHand, byte kind, float loud)
    {
        if (kind >= HandSounds.Clips.Length) return;
        voice.pitch = leftHand ? 0.96f : 1.04f;
        voice.PlayOneShot(Sounds.Any(HandSounds.Clips[kind]), 0.15f + 0.6f * Mathf.Clamp01(loud));
    }

    // Someone is pulling a body about. Everyone's copy of the body follows that person's hand.
    [Rpc(SendTo.NotMe)]
    void HoldRpc(int who, byte piece, bool leftHand, bool on, Vector3 speed)
    {
        Remains body = Remains.Of(who);
        if (!body || piece > Remains.Chest) return;
        Transform hand = leftHand ? left : right;
        if (on) body.Hold(piece, hand);
        else if (body.HeldBy(piece, hand)) body.Release(piece, speed);
    }

    [Rpc(SendTo.NotMe)]
    void RipRpc(int who, byte piece)
    {
        Remains body = Remains.Of(who);
        if (body && piece < Remains.Chest) body.Rip(piece);
    }

    [Rpc(SendTo.NotMe)]
    void SlamRpc(Vector3 at, Vector3 ground)
    {
        Shockwave.Show(ground, tonne.slamRadius, 0.45f);
        looks[System.Array.IndexOf(picker.monsters, tonne)].jolt = 1f;
        if (IsServer) tonne.BreakWalls(at);
        if (IsServer) ShakeLoose(ground);
        if (picker.Current || !tonne.Hits(ground, Rig.head.position + Vector3.down * Rig.bodyLength)) return;

        // Knocked off my feet, and off whatever I was holding
        Vector3 away = Vector3.ProjectOnPlane(Rig.head.position - ground, Vector3.up).normalized;
        Rig.Launch(away * 2.5f + Vector3.up * 2.5f, 0.9f);
        Monster.Buzz(XRNode.LeftHand, 1f, 0.3f);
        Monster.Buzz(XRNode.RightHand, 1f, 0.3f);
    }

    [Rpc(SendTo.Server)]
    void CatchRpc(NetworkObjectReference target, RpcParams info = default)
    {
        if (info.Receive.SenderClientId != OwnerClientId || !target.TryGet(out NetworkObject found) || !found.TryGetComponent(out NetPlayer other)) return;
        // A little further than the real reach, because both have moved since it was sent.
        bool fair = monster.Value >= 0 && other.monster.Value < 0 && other != this && (other.head.position - head.position).magnitude < 4f;
        if (!fair || Time.time < other.safeUntil) return;
        if (Hunt.On) return;
        other.safeUntil = Time.time + safeTime;
        catches.Value++;
        other.CaughtRpc(other.head.position, other.head.rotation, other.left.position, other.left.rotation, other.right.position, other.right.rotation);
    }

    [Rpc(SendTo.Everyone)]
    void CaughtRpc(Vector3 at, Quaternion turn, Vector3 leftAt, Quaternion leftTurn, Vector3 rightAt, Quaternion rightTurn)
    {
        Remains.Drop(survivor, (int)OwnerClientId, new Remains.Pose { head = at, headTurn = turn, left = leftAt, leftTurn = leftTurn, right = rightAt, rightTurn = rightTurn }, survivor.size, Colour);
        if (!IsOwner) return;
        Monster.Buzz(XRNode.LeftHand, 1f, 0.4f);
        Monster.Buzz(XRNode.RightHand, 1f, 0.4f);
        // In a hunt, being caught changes your role, and that moves you.
        if (!Hunt.On) GoTo(AwayFromMonsters());
    }

    // ---- Being grabbed ----

    /// <summary>Host only: a monster took hold of this person.</summary>
    public void Taken(int by, bool leftHand) => TakenRpc(by, leftHand, head.position, head.rotation, left.position, left.rotation, right.position, right.rotation);

    [Rpc(SendTo.Everyone)]
    void TakenRpc(int by, bool leftHand, Vector3 at, Quaternion turn, Vector3 leftAt, Quaternion leftTurn, Vector3 rightAt, Quaternion rightTurn)
    {
        if (!Hunt.Here) return;
        survivor.hat = hat.Value;
        Remains.Drop(survivor, (int)OwnerClientId, new Remains.Pose { head = at, headTurn = turn, left = leftAt, leftTurn = leftTurn, right = rightAt, rightTurn = rightTurn }, survivor.size, Colour);
        Hunt.Here.Taken((int)OwnerClientId, by, leftHand);
    }

    /// <summary>Host only: a saw went through this person.</summary>
    public void Sliced(int first, int second) => SlicedRpc((byte)first, (byte)second, head.position, head.rotation, left.position, left.rotation, right.position, right.rotation);

    [Rpc(SendTo.Everyone)]
    void SlicedRpc(byte first, byte second, Vector3 at, Quaternion turn, Vector3 leftAt, Quaternion leftTurn, Vector3 rightAt, Quaternion rightTurn)
    {
        if (!Hunt.Here) return;
        survivor.hat = hat.Value;
        Remains.Drop(survivor, (int)OwnerClientId, new Remains.Pose { head = at, headTurn = turn, left = leftAt, leftTurn = leftTurn, right = rightAt, rightTurn = rightTurn }, survivor.size, Colour);
        Hunt.Here.Sliced((int)OwnerClientId, first, second);
        if (!IsOwner) return;
        Monster.Buzz(XRNode.LeftHand, 1f, 0.5f);
        Monster.Buzz(XRNode.RightHand, 1f, 0.5f);
    }

    [Rpc(SendTo.Server)]
    public void CutRpc(int who, RpcParams info = default)
    {
        if (!Mine_(info) || monster.Value != Hunt.SplutterBody || !ready.Value) return;
        if ((Hunt.Here.HeadOf(who) - head.position).magnitude < 4f) Hunt.Here.Cut(who, (int)OwnerClientId);
    }

    [Rpc(SendTo.Everyone)]
    public void FreedRpc(Vector3 at, Vector3 speed) { if (Hunt.Here) Hunt.Here.Freed((int)OwnerClientId, at, speed); }

    [Rpc(SendTo.Server)]
    public void TakeRpc(int who, bool leftHand, RpcParams info = default)
    {
        if (!Mine_(info)) return;
        // A little further than the real reach, because both have moved since it was sent.
        if ((Hunt.Here.HeadOf(who) - head.position).magnitude < 4f) Hunt.Here.Take(who, (int)OwnerClientId, leftHand);
    }

    [Rpc(SendTo.Server)]
    public void WriggleRpc(RpcParams info = default) { if (Mine_(info)) Hunt.Here.Free((int)OwnerClientId); }

    // ---- Shutters ----

    [Rpc(SendTo.Server)]
    public void DoorRpc(byte id, bool shut, RpcParams info = default) { if (Mine_(info)) Shutter.Ask(id, shut); }

    [Rpc(SendTo.Server)]
    public void BashRpc(byte id, byte hard, RpcParams info = default) { if (Mine_(info) && monster.Value >= 0) Shutter.AskBash(id, hard); }

    // ---- Hunt: asking the host ----

    bool Mine_(RpcParams info) => info.Receive.SenderClientId == OwnerClientId && Hunt.Here;

    [Rpc(SendTo.Server)]
    public void StartHuntRpc(byte mode, RpcParams info = default) { if (Mine_(info)) Hunt.Here.Begin((HuntMode)mode); }

    [Rpc(SendTo.Server)]
    public void GrabCoreRpc(byte core, bool leftHand, RpcParams info = default) { if (Mine_(info)) Hunt.Here.Grab((int)OwnerClientId, core, leftHand); }

    [Rpc(SendTo.Server)]
    public void DropCoreRpc(byte core, Vector3 speed, RpcParams info = default) { if (Mine_(info)) Hunt.Here.Drop((int)OwnerClientId, core, speed); }

    // A Scrap touched someone.
    [Rpc(SendTo.Server)]
    void TagRpc(NetworkObjectReference target, RpcParams info = default)
    {
        if (!Mine_(info) || role.Value != Role.Scrap || !target.TryGet(out NetworkObject found) || !found.TryGetComponent(out NetPlayer other)) return;
        if ((other.head.position - head.position).magnitude < 3f) Hunt.Here.Tag((int)other.OwnerClientId);
    }

    [Rpc(SendTo.Everyone)]
    public void MarkedRpc() { if (Hunt.Here) Hunt.Here.Mark((int)OwnerClientId); }

    // Somewhere clear on the floor, out of reach of every monster, so nobody is caught twice in a row.
    Vector3 AwayFromMonsters()
    {
        Vector3 best = Spot;
        float bestScore = float.MinValue;
        int count = Place.Spots.Count;
        for (int i = 0; i < (count > 0 ? count : 25); i++)
            {
                Vector3 place = count > 0 ? Place.Spots[i] + Vector3.up * 1.2f : new Vector3((i % 5 - 2) * 8f, 1.2f, (i / 5 - 2) * 8f);
                if (!Place.Inside(place)) continue;
                if (Physics.CheckSphere(place, 0.6f, Rig.world, QueryTriggerInteraction.Ignore)) continue;
                float nearest = 99f;
                foreach (NetPlayer other in All)
                    if (other != this && other.monster.Value >= 0) nearest = Mathf.Min(nearest, (other.head.position - place).magnitude);
                // Past 12 metres any place will do, so it can't be guessed.
                float score = Mathf.Min(nearest, 12f) + Random.value;
                if (score > bestScore) { bestScore = score; best = place; }
            }
        return best;
    }
}
