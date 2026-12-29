using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

/// <summary>
/// Opens a private room and gets a code for it, or joins a friend's room by code, over the internet. The session starts
/// the networking by itself. Practice workers go away while online, because real players replace them.
/// </summary>
public class Online : MonoBehaviour
{
    public const int MaxPlayers = 8;

    public NetworkManager network;
    public MonsterPicker picker;
    public GameObject matchPrefab;

    /// <summary>The code friends type to get in, or empty.</summary>
    public string Code => session != null ? session.Code : "";
    /// <summary>The room's own long name, or empty. Only people in the room know it.</summary>
    public string RoomId => session != null ? session.Id : "";
    public bool Busy { get; private set; }
    public bool InRoom => session != null;
    /// <summary>What to tell the player, in plain words.</summary>
    public string Status { get; private set; } = "";

    readonly List<GameObject> workers = new List<GameObject>();
    ISession session;
    bool wasOnline;
    string shown = "";

    void Start()
    {
        network.OnServerStarted += () => Instantiate(matchPrefab).GetComponent<NetworkObject>().Spawn();
    }

    /// <summary>Opens a room. Only people with the code can get in; it isn't listed anywhere.</summary>
    public Task Host() => Enter("Opening a room...", "Couldn't open a room. Is the internet on?", async () =>
        await MultiplayerService.Instance.CreateSessionAsync(new SessionOptions { MaxPlayers = MaxPlayers, IsPrivate = true }.WithRelayNetwork()));

    public Task Join(string code) => Enter("Joining " + code + "...", "Couldn't join. Check the code.", async () =>
        await MultiplayerService.Instance.JoinSessionByCodeAsync(code));

    async Task Enter(string doing, string failed, Func<Task<ISession>> enter)
    {
        if (Busy || InRoom) return;
        Busy = true;
        Status = doing;
        try
        {
            if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
            // No name, email or password: just a random number for this device.
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
            await Voice.AskForMicrophone(); // first, because the question covers the game
            session = await enter();
            session.Deleted += Gone;
            session.RemovedFromSession += Gone;
            Status = "";
        }
        catch (Exception problem)
        {
            Debug.LogWarning("Online: " + problem.Message);
            session = null;
            Status = failed;
        }
        finally { Busy = false; }
    }

    public async Task Leave()
    {
        if (Busy || session == null) return;
        Busy = true;
        ISession old = Forget();
        try
        {
            if (old.IsHost) await old.AsHost().DeleteAsync();
            else await old.LeaveAsync();
        }
        catch (Exception problem) { Debug.LogWarning("Online: " + problem.Message); }
        finally
        {
            if (network && network.IsListening) network.Shutdown();
            Status = "You left the room.";
            Busy = false;
        }
    }

    ISession Forget()
    {
        ISession old = session;
        session = null;
        if (old == null) return null;
        old.Deleted -= Gone;
        old.RemovedFromSession -= Gone;
        return old;
    }

    // The host closed the room, or the service took us out of it.
    void Gone()
    {
        Forget();
        if (network && network.IsListening) network.Shutdown();
        Status = "The room closed.";
    }

    void Update()
    {
        bool online = network.IsListening;
        if (online != wasOnline)
        {
            wasOnline = online;
            ShowWorkers(!online);
            // Dropped by the network, without the service telling us
            if (!online && session != null && !Busy) LostConnection();
        }

        string now = !InRoom || !NetPlayer.Mine ? "" : "room " + Code + ", players: " + NetPlayer.All.Count;
        if (now == shown) return;
        shown = picker.note = now;
        picker.WriteSign();
    }

    async void LostConnection()
    {
        await Leave();
        Status = "Lost the connection to the room.";
    }

    void ShowWorkers(bool show)
    {
        if (!show) foreach (Runner runner in Runner.All) workers.Add(runner.gameObject);
        foreach (GameObject worker in workers) if (worker) worker.SetActive(show);
        if (show) workers.Clear();
    }
}
