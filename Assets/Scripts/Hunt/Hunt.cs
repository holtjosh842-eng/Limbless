using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR;

/// <summary>
/// Hunt: one monster, everyone else carries power cores to the lift and leaves on it. Caught players come back as
/// Scraps. The host runs the rules. Alone, the same rules run here with workers and a computer monster.
/// Infection is the same without cores: whoever is caught gets up again as another monster, until time runs out.
/// People are known by a number: online it is their network number; alone you are 0, workers 10 and up, computer monsters 50 and up.
/// </summary>
[DefaultExecutionOrder(108)]
public class Hunt : MonoBehaviour
{
    public const int ScrapBody = 4, SplutterBody = 3, Me = 0, FirstWorker = 10, Robot = 50;
    public static Hunt Here { get; private set; }
    /// <summary>A round is going on, or its result is showing.</summary>
    public static bool On => Here && Here.State.phase != HuntPhase.Off;

    public MonsterPicker picker;
    public Online online;
    [Tooltip("The first is the monster of a hunt. The others are workers who were caught in an infection round.")] public HuntBot[] bots;
    public HuntBot bot => bots[0];
    public HuntHud hud;
    public Lift lift;
    public NavMeshData ground;
    public Transform[] cores, sockets;
    public Renderer[] lamps;
    public Material lampOff, lampOn, markMaterial;
    public Vector3[] coreSpots;
    [Tooltip("A closed room under the floor, for the monster before a round and for people who were just caught.")] public Vector3 den;

    [Header("Rules")]
    public float readyTime = 10f;
    public float playTime = 300f, liftTime = 25f, overTime = 12f, scrapWait = 5f, infectionTime = 240f, turnWait = 3f, grabReach = 0.32f;

    HuntState local;
    readonly Dictionary<int, Role> roles = new Dictionary<int, Role>();
    readonly Dictionary<int, double> back = new Dictionary<int, double>(), safe = new Dictionary<int, double>();
    readonly Dictionary<int, int> lastTurn = new Dictionary<int, int>();
    readonly Dictionary<int, float> marks = new Dictionary<int, float>();
    readonly Dictionary<int, Transform> markLooks = new Dictionary<int, Transform>();
    readonly Vector3[] coreSpeed = new Vector3[3], handWas = new Vector3[2], handSpeed = new Vector3[2];
    readonly bool[] gripWas = new bool[2];
    readonly int[] mine = { -1, -1 };
    readonly float[] asked = new float[2];
    readonly AudioSource[] hums = new AudioSource[3];
    Runner[] workers;
    float[] workerRest;
    NavMeshDataInstance walking;
    bool wasNet;
    HuntState seen;
    Role seenRole;
    AudioSource voice;
    AudioClip grab, placed, power, tick, squeal, win, lose, begin;
    int lastTick;

    // Someone alive in a monster's hand
    class Grip { public int by; public double since; public float loose; }
    readonly Dictionary<int, Grip> held = new Dictionary<int, Grip>();
    readonly Dictionary<int, double> slippery = new Dictionary<int, double>();
    bool riding;
    /// <summary>You are in a monster's hand.</summary>
    public bool Riding => riding;
    float shake, askedFree, rideFrom;
    readonly float[] askedGrab = new float[2];
    readonly Vector3[] armWas = new Vector3[2];
    [Tooltip("Seconds of hard shaking it takes to wriggle out of a monster's hand.")] public float wriggleTime = 1.2f;

    // ---- Who and what ----

    static NetMatch Net => NetMatch.Live;
    public HuntState State => Net ? Net.hunt.Value : local;
    bool Boss => !Net || Net.IsServer;
    public double Now => Net ? Net.NetworkManager.ServerTime.Time : Time.timeAsDouble;
    public float TimeLeft => Mathf.Max(0f, (float)(State.ends - Now));
    public bool Playing => State.phase == HuntPhase.Play || State.phase == HuntPhase.Lift;
    public int MyId => Net ? (int)Net.NetworkManager.LocalClientId : Me;
    public Role MyRole => RoleOf(MyId);

    void Set(HuntState state)
    {
        if (Net) Net.hunt.Value = state;
        else local = state;
    }

    List<int> Ids()
    {
        var ids = new List<int>();
        if (Net) foreach (NetPlayer p in NetPlayer.All) ids.Add((int)p.OwnerClientId);
        else
        {
            ids.Add(Me);
            for (int i = 0; i < workers.Length; i++) ids.Add(FirstWorker + i);
            for (int i = 0; i < bots.Length; i++) ids.Add(Robot + i);
        }
        return ids;
    }

    static NetPlayer Person(int id) => NetPlayer.All.Find(p => (int)p.OwnerClientId == id);
    Runner Worker(int id) => !Net && id >= FirstWorker && id < FirstWorker + workers.Length ? workers[id - FirstWorker] : null;

    HuntBot Bot(int id) => !Net && id >= Robot && id < Robot + bots.Length ? bots[id - Robot] : null;
    public bool Infection => State.mode == HuntMode.Infection && On;

    public Role RoleOf(int id)
    {
        if (!Net) return roles.TryGetValue(id, out Role role) ? role : Role.None;
        NetPlayer person = Person(id);
        return person ? person.role.Value : Role.None;
    }

    void SetRole(int id, Role role)
    {
        if (!Net) { roles[id] = role; return; }
        NetPlayer person = Person(id);
        if (person) person.role.Value = role;
    }

    public Vector3 HeadOf(int id)
    {
        if (id == MyId) return picker.body.head.position;
        if (Net) { NetPlayer person = Person(id); return person ? person.head.position : Vector3.zero; }
        if (id >= Robot) return Bot(id).head.position;
        return Worker(id).transform.position + Vector3.up * 0.92f;
    }

    Vector3 HandOf(int id, bool left)
    {
        if (id == MyId) return (left ? picker.body.left : picker.body.right).visual.position;
        if (Net) { NetPlayer person = Person(id); return person ? (left ? person.left : person.right).position : Vector3.zero; }
        Runner worker = Worker(id);
        return worker ? worker.CarryPoint : Vector3.zero;
    }

    Vector3 CorePlace(CoreState core) => core.state == CoreState.Held ? HandOf(core.holder, core.left == 1) + Vector3.up * 0.05f : core.at;

    /// <summary>What workers should be afraid of right now.</summary>
    public static bool Threat(MonsterPicker picker, Vector3 from, out Vector3 where, out float loud)
    {
        where = picker.body.head.position;
        loud = 1f;
        Monster monster = picker.Current;
        // The nearest one, when there are several
        float near = monster && monster.Catches && !monster.Unseen ? (where - from).sqrMagnitude : float.MaxValue;
        HuntBot closest = null;
        if (On)
            foreach (HuntBot one in Here.bots)
                if (one.isActiveAndEnabled && (one.head.position - from).sqrMagnitude < near) { near = (one.head.position - from).sqrMagnitude; closest = one; }
        if (closest) { where = closest.head.position; loud = closest.Sawing ? 1.6f : 1f; return Here.Playing; }
        if (!monster || !monster.Catches || monster.Unseen || (On && !Here.Playing)) return false;
        loud = monster.Loudness;
        return true;
    }

    // ---- Starting and stopping ----

    void Awake()
    {
        Here = this;
        if (ground) walking = NavMesh.AddNavMeshData(ground);
        voice = gameObject.AddComponent<AudioSource>();
        voice.spatialBlend = 0f;
        voice.volume = 0.6f;
        voice.bypassListenerEffects = true;
        gameObject.AddComponent<Dread>().hunt = this;
        float S(float t, float hertz) => Mathf.Sin(2f * Mathf.PI * hertz * t);
        grab = Synth.Make("Grab", 0.18f, t => S(t, 500f + 1800f * t) * 0.4f * Mathf.Exp(-t * 14f));
        placed = Synth.Make("Placed", 0.7f, t => (S(t, 110f) * 0.7f + S(t, 220f) * 0.3f) * Mathf.Exp(-t * 7f) + S(t, 660f) * 0.2f * Mathf.Exp(-t * 4f));
        power = Synth.Make("Power", 2.4f, t => S(t, t % 0.6f < 0.3f ? 392f : 523f) * 0.28f * Mathf.Min(1f, t * 8f));
        tick = Synth.Make("Tick", 0.06f, t => S(t, 1200f) * 0.35f * Mathf.Exp(-t * 60f));
        squeal = Synth.Make("Squeal", 0.6f, t => S(t, 900f + 260f * Mathf.Sin(t * 60f)) * 0.35f * Mathf.Exp(-t * 4f));
        win = Synth.Make("Win", 1.4f, t => S(t, t < 0.2f ? 523f : t < 0.4f ? 659f : t < 0.6f ? 784f : 1047f) * 0.35f * Mathf.Exp(-Mathf.Max(0f, t - 0.6f) * 3f));
        lose = Synth.Make("Lose", 1.4f, t => S(t, t < 0.3f ? 330f : t < 0.6f ? 294f : 220f) * 0.35f * Mathf.Exp(-Mathf.Max(0f, t - 0.6f) * 3f));
        begin = Synth.Make("Begin", 1.6f, t => (S(t, 73f) + S(t, 110f) * 0.6f + S(t, 78f) * 0.4f) * 0.35f * Mathf.Sin(Mathf.PI * t / 1.6f));
        AudioClip hum = Synth.Make("Hum", 1f, t => (S(t, 96f) * 0.5f + S(t, 192f) * 0.25f + S(t, 384f) * 0.12f * (1f + S(t, 4f))) * Mathf.Min(1f, t * 100f));
        for (int i = 0; i < 3; i++)
        {
            hums[i] = cores[i].gameObject.AddComponent<AudioSource>();
            hums[i].clip = hum;
            hums[i].loop = true;
            hums[i].spatialBlend = 1f;
            hums[i].minDistance = 1.2f;
            hums[i].maxDistance = 14f;
            hums[i].rolloffMode = AudioRolloffMode.Linear;
            hums[i].volume = 0.5f;
        }
    }

    void OnDestroy()
    {
        walking.Remove();
        if (Here == this) Here = null;
    }

    void Start()
    {
        workers = FindObjectsByType<Runner>();
        workerRest = new float[workers.Length];
        RestBots();
        ShowCores();
    }

    void RestBots() { foreach (HuntBot one in bots) one.gameObject.SetActive(false); }

    /// <summary>The big button: starts a hunt, or ends it. Anyone may start; only the host may end.</summary>
    public void Press(HuntMode mode = HuntMode.Cores)
    {
        if (!Boss) { NetPlayer.Mine.StartHuntRpc((byte)mode); return; }
        if (On) Stop(); else Begin(mode);
    }

    /// <summary>Why a hunt can't start, or empty.</summary>
    public string Missing => Net && NetPlayer.All.Count < 2 ? "a friend has to join first" : "";

    HuntMode chosen;

    public void Begin(HuntMode mode = HuntMode.Cores)
    {
        if (!Boss || On || Missing != "") return;
        chosen = mode;
        lastTurn.Clear();
        local.round = 0;
        NewRound();
    }

    public void Stop()
    {
        if (!Boss) return;
        foreach (int id in Ids()) SetRole(id, Role.None);
        Set(new HuntState { round = State.round });
        ClearUp();
    }

    void ClearUp()
    {
        back.Clear();
        safe.Clear();
        roles.Clear();
        held.Clear();
        slippery.Clear();
        rising.Clear();
        Shutter.OpenAll();
        RestBots();
        foreach (Runner worker in workers) worker.ComeBack();
    }

    void NewRound()
    {
        ClearUp();
        var s = new HuntState { round = State.round + 1, phase = HuntPhase.Ready, mode = chosen, ends = Now + readyTime };
        List<int> ids = Ids();
        // Whoever has waited longest is the monster. Alone, you and the computer take turns.
        if (Net)
        {
            float best = float.MaxValue;
            foreach (int id in ids)
            {
                float score = (lastTurn.TryGetValue(id, out int turn) ? turn : -1) + Random.value * 0.5f;
                if (score < best) { best = score; s.monster = id; }
            }
        }
        else s.monster = s.round % 2 == 1 ? Robot : Me;
        lastTurn[s.monster] = s.round;

        s.choiceA = (byte)Random.Range(0, ScrapBody);
        s.choiceB = (byte)((s.choiceA + Random.Range(1, ScrapBody)) % ScrapBody);
        int survivors = 0;
        foreach (int id in ids)
        {
            bool plays = id == s.monster || (Bot(id) == null && (s.monster == Me || chosen == HuntMode.Infection || id != FirstWorker + workers.Length - 1));
            SetRole(id, id == s.monster ? Role.Monster : plays ? Role.Survivor : Role.None);
            if (id != s.monster && plays) survivors++;
            Runner worker = Worker(id);
            if (worker && !plays) worker.SitOut();
        }
        s.needed = (byte)(survivors == 1 ? 2 : 3);

        // Cores start in different places, away from the lift
        var spots = new List<Vector3>(coreSpots);
        for (int i = 0; i < 3; i++)
        {
            int pick = Random.Range(0, spots.Count);
            // With only one survivor there are only two cores, so the third stays in its socket.
            s[i] = i < s.needed ? new CoreState { at = spots[pick] } : new CoreState { state = CoreState.Placed, at = sockets[i].position };
            if (i >= s.needed) s.needed = 3;
            coreSpeed[i] = Vector3.zero;
            spots.RemoveAt(pick);
        }
        for (int i = 0; i < workers.Length; i++)
        {
            workerRest[i] = Random.Range(6f, 18f);
            if (RoleOf(FirstWorker + i) == Role.Survivor) workers[i].PutAt(StartSpot(i + 1) - Vector3.up * 0.8f);
        }
        Set(s);
    }

    void Finish(HuntState s, HuntResult result)
    {
        if (!Net && s.monster == Robot)
        {
            if (MyRole == Role.Escaped) bot.escapes = Mathf.Min(3, bot.escapes + 1);
            else if (MyRole == Role.Scrap || MyRole == Role.Caught) bot.escapes = Mathf.Max(0, bot.escapes - 1);
        }
        foreach (int id in new List<int>(held.Keys)) Free(id);
        s.phase = HuntPhase.Over;
        s.result = result;
        s.ends = Now + overTime;
        Set(s);
        RestBots();
    }

    // ---- The rules, run by the host ----

    void Run(float dt)
    {
        HuntState s = State;
        if (s.phase == HuntPhase.Off) return;
        if (Net && NetPlayer.All.Count < 2) { Stop(); return; }

        if (s.phase == HuntPhase.Over)
        {
            if (Now >= s.ends) NewRound();
            return;
        }

        // People who join late, and people whose wait is over
        foreach (int id in Ids())
        {
            Role role = RoleOf(id);
            Role turned = s.mode == HuntMode.Infection ? Role.Monster : Role.Scrap;
            if (Net && role == Role.None) SetRole(id, s.phase == HuntPhase.Ready ? Role.Survivor : turned);
            if (role == Role.Caught && back.TryGetValue(id, out double when) && Now >= when) { back.Remove(id); SetRole(id, turned); }
        }
        if (Net && (s.mode == HuntMode.Infection ? !Ids().Exists(id => RoleOf(id) == Role.Monster || RoleOf(id) == Role.Caught) : !Person(s.monster))) { Finish(s, HuntResult.MonsterLeft); return; }

        if (s.phase == HuntPhase.Ready)
        {
            if (Now < s.ends) return;
            s.phase = HuntPhase.Play;
            s.ends = Now + (s.mode == HuntMode.Infection ? infectionTime : playTime);
            if (s.monster == Robot) bot.Appear(FarFrom(Role.Survivor), s.choiceA == SplutterBody || s.choiceB == SplutterBody);
            Set(s);
            return;
        }

        bool infection = s.mode == HuntMode.Infection;
        if (!infection) MoveCores(ref s, dt);
        if (!Net) ThinkForWorkers(ref s, dt);
        if (infection) RaiseWorkers();

        WatchHeld(dt);
        int alive = 0, aboard = 0;
        foreach (int id in Ids())
            if (RoleOf(id) == Role.Held) alive++;
            else if (RoleOf(id) == Role.Survivor)
            {
                alive++;
                if (OnLift(HeadOf(id))) aboard++;
            }

        if (infection)
        {
            s.escaped = (byte)alive; // how many are still themselves
            if (alive == 0) Finish(s, HuntResult.AllTurned);
            else if (Now >= s.ends) Finish(s, HuntResult.Lasted);
            else Set(s);
            return;
        }
        if (alive == 0) { Finish(s, HuntResult.AllCaught); return; }
        if (s.phase == HuntPhase.Play && s.Placed >= s.needed)
        {
            s.phase = HuntPhase.Lift;
            s.ends = Now + liftTime;
        }
        else if (s.phase == HuntPhase.Lift)
        {
            // Nobody left to wait for
            if (aboard == alive) s.ends = System.Math.Min(s.ends, Now + 3.0);
            if (Now >= s.ends)
            {
                foreach (int id in Ids())
                    if (RoleOf(id) == Role.Survivor && OnLift(HeadOf(id))) SetRole(id, Role.Escaped);
                s.escaped = (byte)aboard;
                Finish(s, aboard > 0 ? HuntResult.Escaped : HuntResult.LiftEmpty);
                return;
            }
        }
        else if (Now >= s.ends) { Finish(s, HuntResult.TimeUp); return; }
        Set(s);
    }

    // ---- Infection ----

    class Riser { public double when; public Vector3 at; }
    readonly Dictionary<int, Riser> rising = new Dictionary<int, Riser>();
    Vector3 fell;

    // A caught worker gets up again as a computer monster, in the place where it fell and with its hat still on
    void RaiseWorkers()
    {
        foreach (int id in new List<int>(rising.Keys))
        {
            Riser riser = rising[id];
            if (Now < riser.when) continue;
            rising.Remove(id);
            int k = 1 + id - FirstWorker;
            if (k >= bots.Length) continue;
            SetRole(Robot + k, Role.Monster);
            bots[k].Appear(riser.at + Vector3.up * 0.8f, k == 2, Worker(id).look.hat);
        }
    }

    /// <summary>Host only: somebody is out, and may come back as something else.</summary>
    void Out(int id, int by, Vector3 at)
    {
        SetRole(id, Role.Caught);
        bool infection = State.mode == HuntMode.Infection;
        // In a hunt workers stay out for the rest of the round. People come back as Scraps.
        if (!Worker(id)) back[id] = Now + (infection ? turnWait : scrapWait);
        else if (infection) rising[id] = new Riser { when = Now + turnWait, at = NavMesh.SamplePosition(at, out NavMeshHit floor, 6f, NavMesh.AllAreas) ? floor.position : at };
        if (Net) { NetPlayer killer = Person(by); if (killer) killer.catches.Value++; }
        else if (by == Me) picker.Caught();
    }

    /// <summary>Hats stay on in infection rounds, so you can see who it was. -1 is none.</summary>
    public int HatOf(NetPlayer person) => Infection ? person.hat.Value : -1;

    // ---- The saw: no holding, straight to pieces ----

    static float FromLine(Vector3 p, Vector3 a, Vector3 b) => (p - a - (b - a) * Mathf.Clamp01(Vector3.Dot(p - a, b - a) / (b - a).sqrMagnitude)).magnitude;

    /// <summary>A running saw on this computer is here, from a to b. True if it cut somebody.</summary>
    public bool TryCut(Vector3 a, Vector3 b)
    {
        if (!Playing || MyRole != Role.Monster) return false;
        foreach (int id in Ids())
        {
            if (RoleOf(id) != Role.Survivor) continue;
            float wide = Worker(id) ? 0.34f : 0.24f;
            Vector3 face = HeadOf(id), chest = face + Vector3.down * (Worker(id) ? 0.42f : 0.28f);
            if (Mathf.Min(FromLine(face, a, b), FromLine(chest, a, b)) > wide || Physics.Linecast(picker.body.head.position, face, 1, QueryTriggerInteraction.Ignore)) continue;
            if (Boss) return Cut(id, MyId);
            NetPlayer.Mine.CutRpc(id);
            return true;
        }
        return false;
    }

    /// <summary>Host only: a saw went through somebody. False if that isn't allowed right now.</summary>
    public bool Cut(int id, int by)
    {
        if (!Boss || !Playing || RoleOf(id) != Role.Survivor || RoleOf(by) != Role.Monster || (slippery.TryGetValue(id, out double until) && Now < until)) return false;
        DropAll(id);
        int first = Random.Range(0, 3), second = (first + Random.Range(1, 3)) % 3;
        Vector3 at = Worker(id) ? Worker(id).transform.position : HeadOf(id);
        if (Net) Person(id).Sliced(first, second);
        else { LeaveBody(id); Sliced(id, first, second); }
        Out(id, by, at);
        return true;
    }

    /// <summary>On every computer: the body is there, and two pieces come off it.</summary>
    public void Sliced(int id, int first, int second)
    {
        if (id == MyId) fell = picker.body.head.position;
        Remains body = Remains.Of(id);
        if (!body) return;
        body.Rip(first);
        body.Rip(second);
        Sounds.At(squeal, body.PlaceOf(Remains.Chest));
    }

    public bool OnLift(Vector3 head) => lift.Holds(head);

    void MoveCores(ref HuntState s, float dt)
    {
        const float r = 0.13f;
        for (int i = 0; i < 3; i++)
        {
            CoreState core = s[i];
            if (core.state == CoreState.Placed) continue;
            if (core.state == CoreState.Held)
            {
                if (RoleOf(core.holder) != Role.Survivor) core = LetGo(core, i, Vector3.zero);
            }
            else if (coreSpeed[i] != Vector3.zero)
            {
                coreSpeed[i] += Vector3.down * (9.81f * dt);
                Vector3 step = coreSpeed[i] * dt;
                if (Physics.SphereCast(core.at, r * 0.95f, step.normalized, out RaycastHit hit, step.magnitude + 0.01f, 1, QueryTriggerInteraction.Ignore))
                {
                    core.at += step.normalized * Mathf.Max(0f, hit.distance - 0.01f) + hit.normal * 0.002f;
                    Vector3 into = Vector3.Project(coreSpeed[i], hit.normal);
                    coreSpeed[i] = (coreSpeed[i] - into) * 0.8f - into * 0.35f;
                    if (hit.normal.y > 0.6f && coreSpeed[i].magnitude < 0.35f) coreSpeed[i] = Vector3.zero;
                }
                else core.at += step;
                if (core.at.y < -1f) { core.at = coreSpots[Random.Range(0, coreSpots.Length)]; coreSpeed[i] = Vector3.zero; }
            }

            Vector3 at = CorePlace(core);
            float reach = core.state == CoreState.Held && Worker(core.holder) ? 1.3f : 0.5f;
            for (int k = 0; k < sockets.Length; k++)
            {
                if ((at - sockets[k].position).magnitude > reach || Filled(s, k)) continue;
                core = new CoreState { state = CoreState.Placed, at = sockets[k].position };
                break;
            }
            s[i] = core;
        }
    }

    bool Filled(HuntState s, int socket)
    {
        for (int i = 0; i < 3; i++)
            if (s[i].state == CoreState.Placed && (s[i].at - sockets[socket].position).sqrMagnitude < 0.01f) return true;
        return false;
    }

    public bool SocketFilled(Transform socket) => Filled(State, System.Array.IndexOf(sockets, socket));

    CoreState LetGo(CoreState core, int index, Vector3 speed)
    {
        Vector3 at = CorePlace(core), head = HeadOf(core.holder);
        // Never let go of it inside a wall, or down where caught people wait
        if (at.y < 0.14f || Physics.CheckSphere(at, 0.12f, 1, QueryTriggerInteraction.Ignore)) at = head.y > 0.2f ? head : core.at;
        coreSpeed[index] = Vector3.ClampMagnitude(speed, 8f) + Vector3.up * 0.01f;
        return new CoreState { at = at };
    }

    /// <summary>Host only: someone wants to pick up a core.</summary>
    public void Grab(int id, int index, bool left)
    {
        HuntState s = State;
        if (!Boss || !Playing || index < 0 || index > 2 || s[index].state != CoreState.Loose || RoleOf(id) != Role.Survivor) return;
        if ((HeadOf(id) - s[index].at).magnitude > 2.5f) return;
        s[index] = new CoreState { state = CoreState.Held, holder = id, left = (byte)(left ? 1 : 0), at = s[index].at };
        Set(s);
    }

    /// <summary>Host only: someone let go of a core.</summary>
    public void Drop(int id, int index, Vector3 speed)
    {
        HuntState s = State;
        if (!Boss || !On || index < 0 || index > 2 || s[index].state != CoreState.Held || s[index].holder != id) return;
        s[index] = LetGo(s[index], index, speed);
        Set(s);
    }

    /// <summary>Host only: makes someone drop whatever they are carrying.</summary>
    public void DropAll(int id)
    {
        for (int i = 0; i < 3; i++) Drop(id, i, Vector3.up * 2f + Random.insideUnitSphere);
    }

    // ---- Being grabbed. You are still alive in the monster's hand: you can shake loose, be let go, or be pulled apart. ----

    /// <summary>A monster on this computer has a gripping hand here. Takes hold of a survivor if one is close enough.</summary>
    public bool TryGrab(Vector3 hand, float reach, bool left)
    {
        if (!Playing || MyRole != Role.Monster || Time.time < askedGrab[left ? 0 : 1]) return false;
        int best = -1;
        foreach (int id in Ids())
        {
            if (RoleOf(id) != Role.Survivor) continue;
            Vector3 face = HeadOf(id), chest = face + Vector3.down * (Worker(id) ? 0.42f : 0.28f);
            float far = Mathf.Min((hand - face).magnitude, (hand - chest).magnitude) - (Worker(id) ? 0.12f : 0f);
            if (far > reach || Physics.Linecast(picker.body.head.position, face, 1, QueryTriggerInteraction.Ignore)) continue;
            reach = far;
            best = id;
        }
        if (best < 0) return false;
        askedGrab[left ? 0 : 1] = Time.time + 0.5f;
        if (Boss) return Take(best, MyId, left);
        NetPlayer.Mine.TakeRpc(best, left);
        return true;
    }

    /// <summary>Host only: a monster takes hold of someone. False if that isn't allowed right now.</summary>
    public bool Take(int id, int by, bool left)
    {
        if (!Boss || !Playing || RoleOf(id) != Role.Survivor || RoleOf(by) != Role.Monster || (slippery.TryGetValue(id, out double until) && Now < until)) return false;
        DropAll(id);
        SetRole(id, Role.Held);
        held[id] = new Grip { by = by, since = Now };
        if (Net) Person(id).Taken(by, left);
        else { LeaveBody(id); Taken(id, by, left); }
        return true;
    }

    /// <summary>On every computer: the limp body is there, and hangs from a hand.</summary>
    public void Taken(int id, int by, bool left)
    {
        Remains body = Remains.Of(id);
        if (!body) return;
        NetPlayer person = Net && by != MyId ? Person(by) : null;
        HuntBot robot = Bot(by);
        Transform hand = robot ? (left ? robot.left : robot.right) : person ? (left ? person.left : person.right) : (left ? picker.body.left : picker.body.right).visual;
        body.alive = true;
        body.facing = robot ? robot.head : person ? person.head : picker.body.head;
        body.Hold(Remains.Chest, hand);
        if (Gore.Here) Gore.Here.Spray(hand.position, Vector3.up * 0.6f, 9, 0.9f, 0.009f);
        Sounds.At(squeal, body.PlaceOf(Remains.Chest));
        if (by == MyId) picker.GetComponent<Ripper>().Adopt(body, left);
        if (id == MyId) StartRide(body);
    }

    // Host only. Who holds what is read from the bodies themselves.
    void WatchHeld(float dt)
    {
        foreach (int id in new List<int>(held.Keys))
        {
            if (RoleOf(id) != Role.Held) { held.Remove(id); continue; }
            Grip grip = held[id];
            Remains body = Remains.Of(id);
            grip.loose = body && body.InHand ? 0f : grip.loose + dt;
            if (!body) Free(id);
            else if (!body.Attached(Remains.Head)) Kill(id, body, grip);
            else if (grip.loose > 0.25f) { if (body.Whole) Free(id); else Kill(id, body, grip); }
            else if (Worker(id) && body.Whole && !Bot(grip.by) && Now - grip.since > 8.0) Free(id); // workers wriggle too
        }
    }

    void Kill(int id, Remains body, Grip grip)
    {
        held.Remove(id);
        body.alive = false;
        Out(id, grip.by, body.PlaceOf(Remains.Chest));
    }

    /// <summary>Host only: let go, or wriggled out. Only somebody who is still in one piece gets away.</summary>
    public void Free(int id)
    {
        if (!Boss || RoleOf(id) != Role.Held) return;
        Remains body = Remains.Of(id);
        if (body && !body.Whole && Playing) return;
        held.Remove(id);
        slippery[id] = Now + 2.5;
        Vector3 at = body ? body.PlaceOf(Remains.Chest) + Vector3.up * 0.25f : HeadOf(id), speed = body ? Vector3.ClampMagnitude(body.SpeedOf(Remains.Chest), 8f) : Vector3.zero;
        SetRole(id, Role.Survivor);
        if (Net) Person(id).FreedRpc(at, speed); else Freed(id, at, speed);
    }

    /// <summary>On every computer: they are back on their own hands, flying off if they were thrown.</summary>
    public void Freed(int id, Vector3 at, Vector3 speed)
    {
        Remains body = Remains.Of(id);
        if (body) { body.alive = false; Destroy(body.gameObject); }
        // Never put down inside a wall
        if (Physics.CheckSphere(at, 0.3f, 1, QueryTriggerInteraction.Ignore) || Physics.CheckSphere(at + Vector3.down * 0.3f, 0.2f, 1, QueryTriggerInteraction.Ignore))
            if (NavMesh.SamplePosition(at, out NavMeshHit hit, 6f, NavMesh.AllAreas)) { at = hit.position + Vector3.up * 0.8f; speed = Vector3.zero; }
        Runner worker = Worker(id);
        if (worker)
        {
            Vector3 feet = NavMesh.SamplePosition(at, out NavMeshHit floor, 6f, NavMesh.AllAreas) ? floor.position : at;
            worker.PutAt(feet);
            worker.Knock(0.9f);
        }
        if (id != MyId) return;
        StopRide();
        GoTo(at);
        picker.body.Launch(speed + Vector3.up * 1.5f, 0.25f);
        hud.Say("YOU GOT AWAY!\nrun", 2f, HuntHud.Blue);
    }

    void StartRide(Remains body)
    {
        riding = true;
        rideFrom = Time.time;
        shake = 0f;
        askedFree = 0f;
        body.ShowHead(false);
        picker.body.enabled = false;
        picker.self.gameObject.SetActive(false);
        picker.body.left.visual.GetComponent<Renderer>().enabled = picker.body.right.visual.GetComponent<Renderer>().enabled = false;
        for (int h = 0; h < 2; h++) armWas[h] = ArmAt(h);
        hud.Say("IT HAS YOU!\nshake your hands to get loose", 2.5f, HuntHud.Red);
        Monster.Buzz(XRNode.LeftHand, 1f, 0.4f);
        Monster.Buzz(XRNode.RightHand, 1f, 0.4f);
    }

    void StopRide()
    {
        if (!riding) return;
        fell = picker.body.head.position;
        riding = false;
        picker.body.enabled = true;
        picker.body.Teleport(picker.body.head.position);
        Remains body = Remains.Of(MyId);
        if (body) body.ShowHead(true);
        if (picker.Current) return;
        picker.self.gameObject.SetActive(true);
        picker.body.left.visual.GetComponent<Renderer>().enabled = picker.body.right.visual.GetComponent<Renderer>().enabled = true;
    }

    Vector3 ArmAt(int h) => picker.body.transform.InverseTransformPoint((h == 0 ? picker.body.left : picker.body.right).tracked.position) - picker.body.transform.InverseTransformPoint(picker.body.head.position);

    // You go where your body goes, but which way you look stays yours.
    void Ride()
    {
        Remains body = Remains.Of(MyId);
        if (!body) return;
        float dt = Mathf.Max(Time.deltaTime, 0.001f);
        Vector3 eyes = body.PartOf(Remains.Head).position + Vector3.up * 0.04f, head = picker.body.head.position;
        picker.body.transform.position += (eyes - head).magnitude > 3f ? eyes - head : (eyes - head) * (1f - Mathf.Exp(-dt * 14f));

        float wild = 0f;
        for (int h = 0; h < 2; h++)
        {
            Vector3 at = ArmAt(h);
            wild += Mathf.Clamp01(((at - armWas[h]).magnitude / dt - 0.8f) / 1.2f) * 0.5f;
            armWas[h] = at;
        }
        shake = Mathf.Max(0f, shake + dt * (wild / wriggleTime - 0.08f));
        if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame) shake += 0.14f; // without a headset
        if (wild > 0.2f) { Monster.Buzz(XRNode.LeftHand, 0.2f + 0.7f * shake, 0.03f); Monster.Buzz(XRNode.RightHand, 0.2f + 0.7f * shake, 0.03f); }
        if (shake < 1f || !body.Whole || Time.time < askedFree) return;
        askedFree = Time.time + 0.5f;
        if (Boss) Free(MyId); else NetPlayer.Mine.WriggleRpc();
    }

    /// <summary>Host only: a Scrap touched someone. They drop their core and everyone can see where they are.</summary>
    public void Tag(int id)
    {
        if (!Boss || !Playing || RoleOf(id) != Role.Survivor || (safe.TryGetValue(id, out double until) && Now < until)) return;
        safe[id] = Now + 4.0;
        DropAll(id);
        Runner worker = Worker(id);
        if (worker) worker.Knock(1.2f);
        if (Net) Person(id).MarkedRpc(); else Mark(id);
    }

    /// <summary>Shows a mark over someone's head for a few seconds.</summary>
    public void Mark(int id)
    {
        marks[id] = Time.time + 4f;
        Sounds.At(squeal, HeadOf(id));
        if (id != MyId) return;
        hud.Say("A SCRAP GOT YOU!\neveryone can see you", 2.5f);
        Monster.Buzz(XRNode.LeftHand, 0.8f, 0.3f);
        Monster.Buzz(XRNode.RightHand, 0.8f, 0.3f);
    }

    readonly Dictionary<int, Vector3> roam = new Dictionary<int, Vector3>();

    // Workers fetch cores, bring them to the lift, and get on it when it has power.
    void ThinkForWorkers(ref HuntState s, float dt)
    {
        for (int w = 0; w < workers.Length; w++)
        {
            int id = FirstWorker + w;
            Runner worker = workers[w];
            worker.goal = null;
            worker.carrying = false;
            if (RoleOf(id) != Role.Survivor) continue;
            if (s.mode == HuntMode.Infection)
            {
                // Spreads out over the map and keeps moving
                Vector3 to = roam.TryGetValue(id, out Vector3 r) ? r : worker.transform.position;
                if ((to - worker.transform.position).sqrMagnitude < 4f || (workerRest[w] -= dt) < 0f)
                {
                    workerRest[w] = 40f;
                    to = Place.Spots.Count > 0 ? Place.Spots[Random.Range(0, Place.Spots.Count)] : to;
                    for (int i = 0; i < 6 && Place.Spots.Count > 0 && (to - worker.transform.position).magnitude > 60f; i++) to = Place.Spots[Random.Range(0, Place.Spots.Count)];
                    roam[id] = to;
                }
                worker.goal = to;
                continue;
            }
            if (s.phase == HuntPhase.Lift)
            {
                worker.goal = Quaternion.Euler(0, w * 120f + 60f, 0) * Vector3.forward * 1.9f;
                continue;
            }
            workerRest[w] -= dt;
            int carrying = -1, nearest = -1;
            float best = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                if (s[i].state == CoreState.Held && s[i].holder == id)
                {
                    if (worker.Down) { s[i] = LetGo(s[i], i, Vector3.up * 2f + Random.insideUnitSphere); workerRest[w] = 2f; }
                    else carrying = i;
                }
                if (s[i].state != CoreState.Loose) continue;
                float far = (s[i].at - worker.transform.position).magnitude;
                for (int other = 0; other < w; other++) if (workers[other].goal is Vector3 g && (g - s[i].at).magnitude < 1f) far += 100f;
                if (far < best) { best = far; nearest = i; }
            }
            worker.carrying = carrying >= 0;
            if (carrying >= 0)
            {
                best = float.MaxValue;
                for (int k = 0; k < sockets.Length; k++)
                {
                    float far = (sockets[k].position - worker.transform.position).magnitude;
                    if (!Filled(s, k) && far < best) { best = far; worker.goal = sockets[k].position; }
                }
                workerRest[w] = Random.Range(6f, 16f);
            }
            else if (nearest >= 0 && best < 90f && workerRest[w] <= 0f)
            {
                worker.goal = s[nearest].at;
                if (best < 1.5f && !worker.Down) s[nearest] = new CoreState { state = CoreState.Held, holder = id, at = s[nearest].at };
            }
        }
    }

    // ---- What this player sees and does ----

    void Update()
    {
        if (wasNet != (bool)Net)
        {
            // Went online or left: whatever was going on here is over.
            wasNet = Net;
            local = default;
            ClearUp();
        }
        else if (!Net && On && online.network.IsListening) { local = default; ClearUp(); }

        if (Boss) Run(Mathf.Min(Time.deltaTime, 0.05f));
        HuntState s = State;
        MoveLift(s); // before anyone is moved for a new round
        Role role = s.phase == HuntPhase.Off ? Role.None : MyRole;
        if (role != seenRole || s.round != seen.round || s.phase != seen.phase) Change(s, role);
        Listen(s);
        seen = s;
        seenRole = role;
        UseHands(s, role);
        // Online, the grab and the new role can arrive in either order
        if (role == Role.Held && !riding && Remains.Of(MyId) is Remains mine_ && mine_ && mine_.alive) StartRide(mine_);
        if (riding) { if (role == Role.Held || Time.time < rideFrom + 1f) Ride(); else StopRide(); }
        ShowCores();
        ShowMarks();
        hud.Show(this, s, role);
    }

    // Everyone works out the same height from the shared clock, so nothing extra has to be sent.
    void MoveLift(HuntState s)
    {
        bool leaving = s.phase == HuntPhase.Over && s.result == HuntResult.Escaped;
        Vector3 head = picker.body.head.position;
        bool aboard = lift.Holds(head);
        float by = lift.MoveTo(leaving ? lift.At(overTime - TimeLeft) : 0f, leaving);
        // Riders are sent as "this far above the deck", so nobody looks sunk into it when the network is slow.
        foreach (NetPlayer person in NetPlayer.All) person.transform.position = Vector3.up * (person.role.Value == Role.Escaped ? lift.Height : 0f);
        if (by > 0f)
        {
            if (aboard)
            {
                // In from the edge a little, clear of the shaft wall
                var out_ = new Vector3(head.x, 0f, head.z);
                Vector3 inward = out_.magnitude > 2.2f ? -out_.normalized * Mathf.Min(out_.magnitude - 2.2f, Time.deltaTime) : Vector3.zero;
                picker.body.Carry(Vector3.up * by + inward);
                hud.banner.transform.position += Vector3.up * by;
            }
            for (int i = 0; !Net && i < workers.Length; i++) if (RoleOf(FirstWorker + i) == Role.Escaped) workers[i].Ride(by);
        }
        // Stopped with someone still up there, or walking about underneath
        else if (by < 0f && new Vector2(head.x, head.z).magnitude < 4.5f) GoTo(StartSpot(0));
    }

    void Change(HuntState s, Role role)
    {
        bool newRound = s.round != seen.round && s.phase != HuntPhase.Off;
        if (role != seenRole || newRound)
            switch (role)
            {
                case Role.None:
                    StopRide();
                    picker.Pick(-1);
                    // Stopped while waiting under the floor
                    if (picker.body.head.position.y < 0f) GoTo(StartSpot(0));
                    break;
                case Role.Held:
                    break;
                case Role.Survivor:
                    if (seenRole == Role.Held && !newRound) break; // got away
                    StopRide();
                    picker.Pick(-1);
                    GoTo(StartSpot(Net ? NetPlayer.Mine.slot.Value : 0));
                    if (s.mode == HuntMode.Infection) hud.Say("INFECTION\nwhoever is caught becomes a monster\nlast until time runs out", 5f, HuntHud.Blue);
                    else hud.Say("SURVIVOR\ncarry the power cores to the lift\ngrip a core to hold it", 5f, HuntHud.Blue);
                    break;
                case Role.Monster:
                    if (s.phase == HuntPhase.Play)
                    {
                        // Just turned: up again where you fell
                        StopRide();
                        picker.Pick(0);
                        GoTo(NavMesh.SamplePosition(fell, out NavMeshHit floor, 6f, NavMesh.AllAreas) ? floor.position + Vector3.up * 0.8f : FarFrom(Role.Survivor));
                        hud.Say("YOU ARE A MONSTER NOW\ngrip the others to get them\nyour wrist arrow points to the nearest", 5f, HuntHud.Red);
                        break;
                    }
                    picker.Pick(s.choiceA);
                    GoTo(den);
                    hud.Say("YOU ARE THE MONSTER\n" + Name(s.choiceA) + "   press A for " + Name(s.choiceB) + "\ngrip someone to grab them, then pull", 6f, HuntHud.Red);
                    break;
                case Role.Caught:
                    StopRide();
                    picker.Pick(-1);
                    GoTo(den);
                    if (s.mode == HuntMode.Infection) hud.Say("CAUGHT!\nyou are turning into one of them", turnWait - 0.3f, HuntHud.Red);
                    else hud.Say("CAUGHT!\nyou come back as a Scrap", scrapWait - 0.5f, HuntHud.Red);
                    break;
                case Role.Scrap:
                    picker.Pick(ScrapBody);
                    GoTo(FarFrom(Role.Survivor));
                    hud.Say("SCRAP\ntouch survivors: they drop their core\nand the monster sees them", 5f);
                    break;
            }
        if (s.phase == HuntPhase.Play && seen.phase == HuntPhase.Ready)
        {
            voice.PlayOneShot(Sounds.Any(begin));
            if (role == Role.Monster && MyId == s.monster) { GoTo(FarFrom(Role.Survivor)); hud.Say("YOU ARE THE MONSTER\n" + Clock(TimeLeft) + " LEFT IN THE HUNT", 3.5f, HuntHud.Red); }
            else if (role == Role.Survivor) hud.Say("YOU ARE THE SURVIVOR\n" + Clock(TimeLeft) + " LEFT IN THE HUNT", 3.5f, HuntHud.Blue);
        }
        if (s.phase == HuntPhase.Lift && seen.phase == HuntPhase.Play)
            hud.Say(role == Role.Survivor ? "THE LIFT HAS POWER\nget on it!" : "THE LIFT HAS POWER\nstop them!", 4f);
        if (s.phase == HuntPhase.Over && seen.phase != HuntPhase.Over)
        {
            bool survivorsWon = s.result == HuntResult.Escaped || s.result == HuntResult.Lasted || s.result == HuntResult.MonsterLeft;
            bool good = role == Role.Escaped || (survivorsWon && role == Role.Survivor && (s.result == HuntResult.MonsterLeft || s.result == HuntResult.Lasted)) || (!survivorsWon && (role == Role.Monster || role == Role.Scrap));
            voice.PlayOneShot(Sounds.Any(good ? win : lose));
            if (role != Role.None)
            {
                bool lasted = role == Role.Escaped || (role == Role.Survivor && s.result == HuntResult.Lasted), won = role == Role.Monster && good;
                Wallet.Earn(10 + (lasted ? 30 : won ? 20 : 0), lasted ? "SURVIVED" : won ? "MONSTERS WIN" : "PLAYED");
            }
            hud.Say((role == Role.Escaped ? "YOU GOT OUT!\n" : "") + Result(s) + (role == Role.Survivor && s.result == HuntResult.Escaped ? "\nyou missed the lift" : ""), overTime - 2f);
            if (role == Role.Caught) GoTo(StartSpot(0));
        }
    }

    static string Clock(float seconds) => (int)(seconds + 0.5f) / 60 + ":" + ((int)(seconds + 0.5f) % 60).ToString("00");

    public static string Result(HuntState s) => s.result switch
    {
        HuntResult.Escaped => (s.escaped == 1 ? "1 SURVIVOR" : s.escaped + " SURVIVORS") + " ESCAPED",
        HuntResult.AllCaught => "MONSTER WINS\neveryone was caught",
        HuntResult.TimeUp => "MONSTER WINS\nout of time",
        HuntResult.LiftEmpty => "MONSTER WINS\nthe lift left empty",
        HuntResult.Lasted => "SURVIVORS WIN\n" + s.escaped + (s.escaped == 1 ? " is" : " are") + " still themselves",
        HuntResult.AllTurned => "MONSTERS WIN\neverybody turned",
        HuntResult.MonsterLeft => "THE MONSTER LEFT\nsurvivors win",
        _ => ""
    };

    public string Name(int body) => picker.monsters[body].Title;

    void Listen(HuntState s)
    {
        for (int i = 0; i < 3; i++)
        {
            if (s[i].state == seen[i].state || s.round != seen.round) continue;
            if (s[i].state == CoreState.Placed && seen[i].state == CoreState.Held && seen[i].holder == MyId && s.round == seen.round) Wallet.Earn(15, "CORE");
            if (s[i].state == CoreState.Placed) voice.PlayOneShot(Sounds.Any(placed));
            else if (s[i].state == CoreState.Held) Sounds.At(grab, cores[i].position);
        }
        if (s.phase == HuntPhase.Lift && seen.phase != HuntPhase.Lift) voice.PlayOneShot(Sounds.Any(power));
        int left = Mathf.CeilToInt(TimeLeft);
        bool hurry = s.phase == HuntPhase.Lift || s.phase == HuntPhase.Ready || s.phase == HuntPhase.Play;
        if (hurry && left != lastTick && left > 0 && left <= 5) voice.PlayOneShot(Sounds.Any(tick));
        lastTick = left;
    }

    void UseHands(HuntState s, Role role)
    {
        for (int h = 0; h < 2; h++)
        {
            ArmLocomotion.Hand hand = h == 0 ? picker.body.left : picker.body.right;
            Vector3 at = hand.visual.position;
            handSpeed[h] = Vector3.Lerp(handSpeed[h], (at - handWas[h]) / Mathf.Max(Time.deltaTime, 0.001f), 0.4f);
            handWas[h] = at;
            bool pressed = hand.gripHeld && !gripWas[h];
            gripWas[h] = hand.gripHeld;

            if (mine[h] >= 0)
            {
                CoreState core = s[mine[h]];
                bool have = core.state == CoreState.Held && core.holder == MyId && core.left == (h == 0 ? 1 : 0);
                if (have && !hand.gripHeld)
                {
                    if (Boss) Drop(MyId, mine[h], handSpeed[h] * 1.2f); else NetPlayer.Mine.DropCoreRpc((byte)mine[h], handSpeed[h] * 1.2f);
                    mine[h] = -1;
                }
                // Lost it, or the host never gave it to us
                else if (!have && Time.time - asked[h] > 1f) mine[h] = -1;
                continue;
            }
            if (!pressed || role != Role.Survivor || !Playing) continue;
            int best = -1;
            float near = grabReach;
            for (int i = 0; i < 3; i++)
            {
                float far = (s[i].at - at).magnitude;
                if (s[i].state == CoreState.Loose && far < near) { near = far; best = i; }
            }
            if (best < 0) continue;
            mine[h] = best;
            asked[h] = Time.time;
            Monster.Buzz(h == 0 ? XRNode.LeftHand : XRNode.RightHand, 0.6f, 0.08f);
            if (Boss) Grab(MyId, best, h == 0); else NetPlayer.Mine.GrabCoreRpc((byte)best, h == 0);
        }
    }

    /// <summary>A button press as the monster, before the round starts: swap between the two on offer.</summary>
    public void SwapMonster()
    {
        HuntState s = State;
        if (s.phase != HuntPhase.Ready || MyRole != Role.Monster) return;
        int now = System.Array.IndexOf(picker.monsters, picker.Current), other = now == s.choiceA ? s.choiceB : s.choiceA;
        picker.Pick(other);
        hud.Say(Name(other) + "\n" + picker.Current.Help, 4f);
    }

    void ShowCores()
    {
        HuntState s = State;
        for (int i = 0; i < 3; i++)
        {
            bool show = s.phase != HuntPhase.Off && s.mode == HuntMode.Cores;
            if (cores[i].gameObject.activeSelf != show) cores[i].gameObject.SetActive(show);
            if (!show) continue;
            Vector3 want = CorePlace(s[i]);
            bool smooth = s[i].state == CoreState.Loose && !Boss && (cores[i].position - want).magnitude < 2f;
            cores[i].position = smooth ? Vector3.Lerp(cores[i].position, want, 1f - Mathf.Exp(-Time.deltaTime * 20f)) : want;
            if (s[i].state == CoreState.Placed) cores[i].rotation = Quaternion.Euler(0, Time.time * 90f, 0);
            else if (s[i].state == CoreState.Held && s[i].holder == MyId) cores[i].rotation = (s[i].left == 1 ? picker.body.left : picker.body.right).visual.rotation;
            bool hum = s[i].state != CoreState.Placed;
            if (hums[i].isPlaying != hum) { if (hum) hums[i].Play(); else hums[i].Stop(); }
        }
        for (int k = 0; k < lamps.Length; k++)
        {
            Material want = s.phase != HuntPhase.Off && Filled(s, k) ? lampOn : lampOff;
            if (lamps[k].sharedMaterial != want) lamps[k].sharedMaterial = want;
        }
    }

    void ShowMarks()
    {
        foreach (KeyValuePair<int, float> mark in marks)
        {
            bool show = Playing && Time.time < mark.Value && mark.Key != MyId && RoleOf(mark.Key) == Role.Survivor;
            if (!markLooks.TryGetValue(mark.Key, out Transform look))
            {
                if (!show) continue;
                look = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                Destroy(look.GetComponent<Collider>());
                look.localScale = new Vector3(0.14f, 0.5f, 0.14f);
                look.GetComponent<Renderer>().sharedMaterial = markMaterial;
                markLooks[mark.Key] = look;
            }
            look.gameObject.SetActive(show);
            if (show) look.SetPositionAndRotation(HeadOf(mark.Key) + Vector3.up * (0.75f + 0.08f * Mathf.Sin(Time.time * 8f)), Quaternion.Euler(0, Time.time * 200f, 0));
        }
    }

    /// <summary>Everyone the monster can still catch.</summary>
    public void Survivors(List<int> into)
    {
        foreach (int id in Ids()) if (RoleOf(id) == Role.Survivor) into.Add(id);
    }

    /// <summary>The computer monster caught someone: leaves their body behind for it.</summary>
    public Remains LeaveBody(int id)
    {
        Runner worker = Worker(id);
        if (worker) worker.FallAway();
        else
        {
            ArmLocomotion me = picker.body;
            var mine = (SurvivorLook)picker.self;
            Remains.Drop(mine, id, new Remains.Pose { head = me.head.position, headTurn = me.head.rotation, left = me.left.visual.position, leftTurn = me.left.visual.rotation, right = me.right.visual.position, rightTurn = me.right.visual.rotation }, 1f, mine.colour);
        }
        return Remains.Of(id);
    }

    public int NumberOf(Runner worker) => FirstWorker + System.Array.IndexOf(workers, worker);

    /// <summary>Somewhere worth looking: often near a core that hasn't been delivered.</summary>
    public Vector3 Prowl()
    {
        CoreState core = State[Random.Range(0, 3)];
        if (core.state != CoreState.Placed && Random.value < 0.4f) return CorePlace(core) + Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward * 3f;
        if (Place.Spots.Count > 0)
        {
            // On a big map it drifts towards people, without knowing exactly where they are
            var near = new List<int>();
            Survivors(near);
            Vector3 any = Place.Spots[Random.Range(0, Place.Spots.Count)];
            if (near.Count == 0 || Random.value < 0.4f) return any;
            Vector3 who = HeadOf(near[Random.Range(0, near.Count)]);
            for (int i = 0; i < Place.Spots.Count / 12; i++)
            {
                Vector3 other = Place.Spots[Random.Range(0, Place.Spots.Count)];
                if ((other - who).sqrMagnitude < (any - who).sqrMagnitude) any = other;
            }
            return any;
        }
        return Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward * Random.Range(6f, 17f);
    }

    // ---- Places ----

    void GoTo(Vector3 place)
    {
        if (NetPlayer.Mine) NetPlayer.Mine.GoTo(place);
        else picker.body.Teleport(place);
    }

    static Vector3 StartSpot(int index) => Quaternion.Euler(0, 180f + (index % 2 == 0 ? 1 : -1) * ((index + 1) / 2) * 18f, 0) * new Vector3(0, 0.8f, 6.3f);

    /// <summary>A clear place on the floor as far as possible from everyone with this role.</summary>
    public Vector3 FarFrom(Role role)
    {
        Vector3 best = StartSpot(0);
        float bestScore = float.MinValue;
        int count = Place.Spots.Count;
        for (int i = 0; i < (count > 0 ? count : 32); i++)
        {
            Vector3 place = count > 0 ? Place.Spots[i] + Vector3.up * 0.8f : Quaternion.Euler(0, i * 22.5f, 0) * new Vector3(0, 0.8f, i < 16 ? 9.5f : 13.5f);
            if (Physics.CheckSphere(place, 0.55f, 1, QueryTriggerInteraction.Ignore)) continue;
            float near = 99f;
            foreach (int id in Ids()) if (RoleOf(id) == role) near = Mathf.Min(near, (HeadOf(id) - place).magnitude);
            float score = Mathf.Min(near, count > 0 ? 34f : 16f) + Random.value * (count > 0 ? 8f : 1f);
            if (score > bestScore) { bestScore = score; best = place; }
        }
        return best;
    }
}
