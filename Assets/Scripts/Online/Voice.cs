using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Vivox;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Talking to the others in a room. You hear people from where they are, up to 32 metres away; walls muffle them, and
/// monsters sound like monsters. Y on the left controller switches your own microphone. It joins and leaves with the room.
/// </summary>
public class Voice : MonoBehaviour
{
    public enum State { Off, Joining, On, NoMicrophone, Failed }

    public static Voice Here { get; private set; }

    public Online online;
    public MonsterPicker picker;
    public float carries = 32f;
    [Tooltip("How monsters and Scraps sound: 1 is their own voice, lower is deeper.")] public float monsterPitch = 0.68f, scrapPitch = 1.5f;

    public State Now { get; private set; }
    /// <summary>What the player wants. Remembered for next time.</summary>
    public bool MicOn { get; private set; } = true;

    class Person
    {
        public VivoxParticipant who;
        public AudioSource source;
        public AudioLowPassFilter muffle;
        public VoicePitch pitch;
        public bool behindWall;
        public float spoke;
    }

    readonly Dictionary<string, Person> people = new Dictionary<string, Person>();
    readonly HashSet<string> muted = new HashSet<string>();
    string joined = "", failed = "";
    bool working, listening, paused;
    float nextLook;
    InputAction toggle;
    AnimationCurve fade;

    void Awake()
    {
        Here = this;
        MicOn = PlayerPrefs.GetInt("Mic", 1) == 1;
        toggle = new InputAction("Microphone", InputActionType.Button, "<XRController>{LeftHand}/{SecondaryButton}");
        toggle.AddBinding("<Keyboard>/v");
        // Full up close, then falling away to nothing
        fade = new AnimationCurve(new Keyframe(0f, 1f, 0f, 0f), new Keyframe(0.06f, 1f, 0f, -4f), new Keyframe(0.22f, 0.45f, -2f, -2f), new Keyframe(0.5f, 0.15f, -0.5f, -0.5f), new Keyframe(1f, 0f, -0.1f, 0f));
    }

    void OnEnable() => toggle?.Enable();
    void OnDisable() => toggle?.Disable();

    void OnDestroy()
    {
        if (Here == this) Here = null;
        if (!listening || VivoxService.Instance == null) return;
        VivoxService.Instance.ParticipantAddedToChannel -= Added;
        VivoxService.Instance.ParticipantRemovedFromChannel -= Removed;
        VivoxService.Instance.ChannelLeft -= Left;
        if (joined != "") _ = VivoxService.Instance.LeaveAllChannelsAsync();
    }

    // Headset taken off: nobody should be listening to the room it lies in
    void OnApplicationPause(bool stopped)
    {
        paused = stopped;
        ApplyMic();
    }

    // ---- The microphone ----

    /// <summary>Asks to use the microphone, once, before going online. People who say no can still listen.</summary>
    public static async Task AskForMicrophone()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone)) return;
        var answered = new TaskCompletionSource<bool>();
        var ask = new UnityEngine.Android.PermissionCallbacks();
        ask.PermissionGranted += _ => answered.TrySetResult(true);
        ask.PermissionDenied += _ => answered.TrySetResult(false);
        UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone, ask);
        await Task.WhenAny(answered.Task, Task.Delay(30000));
#else
        await Task.CompletedTask;
#endif
    }

    static bool MayRecord
    {
        get
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone);
#else
            return true;
#endif
        }
    }

    public void SetMic(bool on)
    {
        MicOn = on;
        PlayerPrefs.SetInt("Mic", on ? 1 : 0);
        ApplyMic();
    }

    void ApplyMic()
    {
        if (!listening) return;
        bool on = MicOn && !paused && MayRecord;
        if (on) VivoxService.Instance.UnmuteInputDevice(); else VivoxService.Instance.MuteInputDevice();
        SendNothingIfOff();
    }

    // Two locks on the same door: the microphone is off, and nothing is sent either
    async void SendNothingIfOff()
    {
        if (joined == "" || !VivoxService.Instance.IsLoggedIn) return;
        bool on = MicOn && !paused && MayRecord;
        try { await VivoxService.Instance.SetChannelTransmissionModeAsync(on ? TransmissionMode.All : TransmissionMode.None); }
        catch (Exception problem) { Debug.LogWarning("Voice: " + problem.Message); }
    }

    // ---- Joining and leaving ----

    async void Follow(string room)
    {
        working = true;
        try
        {
            if (joined != "")
            {
                string old = joined;
                joined = "";
                Forget();
                await VivoxService.Instance.LeaveChannelAsync(old);
                Forget();
                Now = State.Off;
            }
            if (room == "") return;
            Now = State.Joining;
            if (!listening)
            {
                await VivoxService.Instance.InitializeAsync();
                listening = true;
                VivoxService.Instance.ParticipantAddedToChannel += Added;
                VivoxService.Instance.ParticipantRemovedFromChannel += Removed;
                VivoxService.Instance.ChannelLeft += Left;
                VivoxService.Instance.EnableAcousticEchoCancellation();
            }
            ApplyMic(); // before joining, so nothing slips out
            if (!VivoxService.Instance.IsLoggedIn) await VivoxService.Instance.LoginAsync(new LoginOptions { DisplayName = "player" });
            joined = room;
            await VivoxService.Instance.JoinGroupChannelAsync(room, ChatCapability.AudioOnly);
            ApplyMic(); // joining switches sending on
            Now = MayRecord ? State.On : State.NoMicrophone;
        }
        catch (Exception problem)
        {
            // The room works without it
            Debug.LogWarning("Voice: " + problem.Message);
            joined = "";
            failed = room;
            Now = State.Failed;
        }
        finally { working = false; }
    }

    void Left(string channel)
    {
        if (channel != joined) return;
        joined = ""; // dropped: Update joins again
        Forget();
    }

    void Forget()
    {
        foreach (Person person in new List<Person>(people.Values)) person.who.DestroyVivoxParticipantTap();
        people.Clear();
    }

    void Added(VivoxParticipant who)
    {
        if (who.IsSelf) return;
        Removed(who);
        GameObject tap = who.CreateVivoxParticipantTap("Voice");
        if (!tap) return;
        var person = new Person { who = who, source = who.ParticipantTapAudioSource };
        person.source.spatialBlend = 1f;
        person.source.dopplerLevel = 0f;
        person.source.maxDistance = carries;
        person.source.rolloffMode = AudioRolloffMode.Custom;
        person.source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, fade);
        person.source.volume = 0f; // until we know whose it is
        person.muffle = tap.AddComponent<AudioLowPassFilter>();
        person.muffle.cutoffFrequency = 22000f;
        person.pitch = tap.AddComponent<VoicePitch>();
        people[who.PlayerId] = person;
        if (muted.Contains(who.PlayerId)) who.MutePlayerLocally();
    }

    void Removed(VivoxParticipant who)
    {
        if (!people.TryGetValue(who.PlayerId, out Person person)) return;
        people.Remove(who.PlayerId);
        person.who.DestroyVivoxParticipantTap();
    }

    // ---- Each frame ----

    void Update()
    {
        string room = online.InRoom && online.RoomId != "" ? "room-" + online.RoomId : "";
        if (room == "") failed = "";
        if (!working && room != joined && (room == "" || room != failed)) Follow(room);

        if (toggle.WasPressedThisFrame() && online.InRoom)
        {
            SetMic(!MicOn);
            if (Hunt.Here) Hunt.Here.hud.Say(MicOn ? "MICROPHONE ON" : "MICROPHONE OFF", 1.2f, MicOn ? "#54E36B" : HuntHud.Red);
        }

        bool look = Time.time >= nextLook;
        if (look) nextLook = Time.time + 0.12f;
        Vector3 ears = picker.body.head.position;
        foreach (KeyValuePair<string, Person> one in people)
        {
            Person person = one.Value;
            NetPlayer body = BodyOf(one.Key);
            if (!person.source) continue;
            // Waiting under the floor after being caught: nobody hears you, and it would give away nothing useful
            bool heard = body && !(Hunt.On && body.role.Value == Role.Caught);
            if (body)
            {
                person.source.transform.position = body.head.position;
                if (look) person.behindWall = Physics.Linecast(ears, body.head.position, 1, QueryTriggerInteraction.Ignore);
                int shape = body.monster.Value;
                person.pitch.pitch = shape < 0 ? 1f : shape == Hunt.ScrapBody ? scrapPitch : monsterPitch;
                if (person.pitch.Level > 0.02f) person.spoke = Time.time;
                body.survivor.talking = Time.time - person.spoke < 0.35f && !muted.Contains(one.Key);
            }
            float ease = 1f - Mathf.Exp(-Time.deltaTime * 8f);
            person.source.volume = Mathf.Lerp(person.source.volume, !heard ? 0f : person.behindWall ? 0.6f : 1f, ease);
            person.muffle.cutoffFrequency = Mathf.Lerp(person.muffle.cutoffFrequency, person.behindWall ? 1100f : 20000f, ease);
        }
    }

    static NetPlayer BodyOf(string id) => NetPlayer.All.Find(p => p.voiceId.Value == id);

    // ---- Not wanting to hear somebody ----

    public bool IsMuted(NetPlayer person) => muted.Contains(person.voiceId.Value.ToString());

    /// <summary>Only for you. They aren't told.</summary>
    public void ToggleMute(NetPlayer person)
    {
        string id = person.voiceId.Value.ToString();
        if (person == NetPlayer.Mine || id == "") return;
        bool off = muted.Add(id);
        if (!off) muted.Remove(id);
        if (!people.TryGetValue(id, out Person known)) return;
        if (off) known.who.MutePlayerLocally(); else known.who.UnmutePlayerLocally();
    }

    /// <summary>For the board.</summary>
    public string Text => Now switch
    {
        State.Joining => "VOICE: connecting",
        State.On => MicOn ? "MIC ON" : "MIC OFF",
        State.NoMicrophone => "NO MIC: only listening",
        State.Failed => "VOICE isn't working",
        _ => ""
    };

    /// <summary>For tests: how many voices are here, and how loud each one is.</summary>
    public string Report()
    {
        string text = Now + " mic " + MicOn + " joined " + (joined != "") + " voices " + people.Count;
        foreach (Person p in people.Values) text += " | speaking " + (Time.time - p.spoke < 0.35f) + " level " + p.pitch.Level.ToString("F3") + " volume " + p.source.volume.ToString("F2") + " wall " + p.behindWall + " pitch " + p.pitch.pitch + " at " + p.source.transform.position.ToString("F1");
        return text;
    }
}
