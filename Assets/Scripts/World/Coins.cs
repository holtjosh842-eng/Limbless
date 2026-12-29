using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR;

/// <summary>Coins lying about the map. Everyone has their own, so nobody can take yours. A picked-up coin turns up again somewhere else later.</summary>
public class Coins : MonoBehaviour
{
    public ArmLocomotion body;
    public Mesh coin;
    public Material gold;
    public int many = 30, worth = 2;
    [Tooltip("Seconds until a picked-up coin is somewhere else.")] public float returnAfter = 90f;
    public float shownWithin = 32f;

    class One { public Transform look; public Vector3 at; public float back; }
    One[] all;
    AudioClip ting;

    /// <summary>For tests.</summary>
    public Vector3 PlaceOf(int i) => all[i].at;
    public bool There(int i) => all[i].back <= 0f;

    void Start()
    {
        ting = Synth.Make("Coin", 0.4f, t => Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.3f * Mathf.Exp(-t * 9f));
        all = new One[many];
        for (int i = 0; i < many; i++)
        {
            var look = new GameObject("Coin", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            look.SetParent(transform, false);
            look.GetComponent<MeshFilter>().sharedMesh = coin;
            look.GetComponent<Renderer>().sharedMaterial = gold;
            look.gameObject.SetActive(false);
            all[i] = new One { look = look };
            Hide(all[i], 0f);
        }
    }

    // Somewhere on the floor, away from you and away from the others
    void Hide(One one, float away)
    {
        for (int t = 0; t < 25; t++)
        {
            if (Place.Spots.Count == 0) break;
            Vector2 side = Random.insideUnitCircle * 6f;
            Vector3 want = Place.Spots[Random.Range(0, Place.Spots.Count)] + new Vector3(side.x, 0f, side.y);
            if (!NavMesh.SamplePosition(want, out NavMeshHit hit, 1.5f, NavMesh.AllAreas) || (hit.position - body.head.position).magnitude < away) continue;
            bool crowded = false;
            foreach (One other in all) crowded |= other != null && other != one && (other.at - hit.position).sqrMagnitude < 25f;
            if (crowded && t < 20) continue;
            one.at = hit.position + Vector3.up * 0.32f;
            return;
        }
    }

    void Update()
    {
        Vector3 head = body.head.position;
        float turn = Time.time * 140f;
        foreach (One one in all)
        {
            if (one.back > 0f)
            {
                one.back -= Time.deltaTime;
                if (one.back > 0f) continue;
                Hide(one, 20f);
            }
            float far = (one.at - head).sqrMagnitude;
            bool show = far < shownWithin * shownWithin;
            if (one.look.gameObject.activeSelf != show) one.look.gameObject.SetActive(show);
            if (!show) continue;
            one.look.SetPositionAndRotation(one.at + Vector3.up * (0.04f * Mathf.Sin(Time.time * 2.5f + one.at.x)), Quaternion.Euler(0f, turn + one.at.z * 40f, 0f));
            if (far > 4f || !body.enabled) continue; // out of reach, or in a monster's hand
            bool left = (body.left.position - one.at).sqrMagnitude < 0.07f, right = (body.right.position - one.at).sqrMagnitude < 0.07f;
            if (!left && !right && (head + Vector3.down * 0.25f - one.at).sqrMagnitude > 0.16f) continue;
            one.back = returnAfter;
            one.look.gameObject.SetActive(false);
            Sounds.At(ting, one.at, 0.8f, 14f);
            Monster.Buzz(right ? XRNode.RightHand : XRNode.LeftHand, 0.4f, 0.05f);
            Wallet.Earn(worth, "");
        }
    }
}
