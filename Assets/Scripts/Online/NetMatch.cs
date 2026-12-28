using Unity.Netcode;

/// <summary>What everyone in the room must agree on. The host decides; anyone who joins late gets the current state.</summary>
public class NetMatch : NetworkBehaviour
{
    public static NetMatch Live { get; private set; }

    /// <summary>In someone else's room, where the host decides what breaks.</summary>
    public static bool IsGuest => Live && !Live.IsServer;

    /// <summary>One bit for each weak wall that is down.</summary>
    public readonly NetworkVariable<int> brokenWalls = new NetworkVariable<int>();

    /// <summary>The round of Hunt being played.</summary>
    public readonly NetworkVariable<HuntState> hunt = new NetworkVariable<HuntState>();

    public override void OnNetworkSpawn()
    {
        Live = this;
        if (IsServer) return;
        brokenWalls.OnValueChanged += Show;
        Show(0, brokenWalls.Value);
    }

    public override void OnNetworkDespawn()
    {
        brokenWalls.OnValueChanged -= Show;
        if (Live == this) Live = null;
    }

    void Update()
    {
        if (!IsSpawned || !IsServer) return;
        int mask = 0;
        foreach (WeakWall wall in WeakWall.All) if (wall.Broken) mask |= 1 << wall.id;
        brokenWalls.Value = mask;
    }

    static void Show(int before, int now)
    {
        foreach (WeakWall wall in WeakWall.All)
        {
            bool down = (now & (1 << wall.id)) != 0;
            if (down) wall.Break(wall.transform.position);
            else wall.Restore();
        }
    }
}
