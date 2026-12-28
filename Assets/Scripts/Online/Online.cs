using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Hosts, joins and leaves a room. For now both players must be on the same PC (H hosts, J joins, L leaves); join codes
/// for playing over the internet come next. Practice workers go away while online, because real players replace them.
/// </summary>
public class Online : MonoBehaviour
{
    public const int MaxPlayers = 8;

    public NetworkManager network;
    public MonsterPicker picker;
    public GameObject matchPrefab;
    public ushort port = 7777;

    readonly List<GameObject> workers = new List<GameObject>();
    string shown = "";

    void Start()
    {
        network.ConnectionApprovalCallback = (request, response) =>
        {
            response.Approved = network.ConnectedClientsIds.Count < MaxPlayers;
            response.CreatePlayerObject = response.Approved;
            if (!response.Approved) response.Reason = "The room is full";
        };
        network.OnServerStarted += () => Instantiate(matchPrefab).GetComponent<NetworkObject>().Spawn();
        network.OnClientStopped += _ => BackToSolo();
    }

    public bool Host()
    {
        if (network.IsListening) return false;
        Connect();
        if (network.StartHost()) return true;
        BackToSolo();
        return false;
    }

    public bool Join()
    {
        if (network.IsListening) return false;
        Connect();
        if (network.StartClient()) return true;
        BackToSolo();
        return false;
    }

    public void Leave() => network.Shutdown();

    void Connect()
    {
        network.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", port, "127.0.0.1");
        foreach (Runner runner in Runner.All) workers.Add(runner.gameObject);
        foreach (GameObject worker in workers) worker.SetActive(false);
    }

    void BackToSolo()
    {
        foreach (GameObject worker in workers) if (worker) worker.SetActive(true);
        workers.Clear();
    }

    void Update()
    {
        Keyboard keys = Keyboard.current;
        if (keys != null)
        {
            if (keys.hKey.wasPressedThisFrame) Host();
            if (keys.jKey.wasPressedThisFrame) Join();
            if (keys.lKey.wasPressedThisFrame) Leave();
        }

        string now = !network.IsListening ? "" : NetPlayer.Mine ? "online, players: " + NetPlayer.All.Count : "joining...";
        if (now == shown) return;
        shown = picker.note = now;
        picker.WriteSign();
    }
}
