using UnityEngine;
using UnityEngine.AI;

/// <summary>Finds the way for workers and the computer monster, using the walking map saved with the level.</summary>
public class Walker
{
    NavMeshPath path; // Unity only allows making this once the game is running
    float next;
    Vector3 wanted;

    static bool? known;
    /// <summary>False on maps without a walking map, such as the test gym.</summary>
    public static bool HasGround => known ??= NavMesh.CalculateTriangulation().vertices.Length > 0;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() => known = null;

    /// <summary>Which way to go from here to get there. Zero when there is no way, or it has arrived.</summary>
    public Vector3 Direction(Vector3 from, Vector3 to)
    {
        if (Time.time >= next || (to - wanted).sqrMagnitude > 1f)
        {
            next = Time.time + 0.25f;
            wanted = to;
            path ??= new NavMeshPath();
            path.ClearCorners();
            if (NavMesh.SamplePosition(from, out NavMeshHit a, 2f, NavMesh.AllAreas) && NavMesh.SamplePosition(to, out NavMeshHit b, 2.5f, NavMesh.AllAreas))
                NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
        }
        if (path == null) return Vector3.zero;
        foreach (Vector3 corner in path.corners)
        {
            Vector3 way = corner - from;
            way.y = 0f;
            if (way.magnitude > 0.25f) return way.normalized;
        }
        return Vector3.zero;
    }

    /// <summary>Takes a step, staying on the walking map. False if it couldn't move.</summary>
    public static bool Step(ref Vector3 at, Vector3 by)
    {
        if (!NavMesh.SamplePosition(at + by, out NavMeshHit hit, 0.8f, NavMesh.AllAreas)) return false;
        bool moved = (hit.position - at).sqrMagnitude > by.sqrMagnitude * 0.05f;
        at = hit.position;
        return moved;
    }
}
