using UnityEngine;
using UnityEngine.XR;

/// <summary>Lets a monster grab a caught monkey's body with the grip buttons and pull pieces off it.</summary>
[DefaultExecutionOrder(105)]
public class Ripper : MonoBehaviour
{
    public MonsterPicker picker;
    public float reach = 0.24f;

    /// <summary>For telling other players. Whose body, which piece, left hand, held or let go, how fast it was thrown.</summary>
    public static event System.Action<int, int, bool, bool, Vector3> Held;
    public static event System.Action<int, int> Ripped;

    readonly Remains[] body = new Remains[2];
    readonly int[] piece = new int[2];
    readonly bool[] was = new bool[2];
    readonly Vector3[] before = new Vector3[2], speed = new Vector3[2];

    void Update()
    {
        bool can = picker.Current && picker.Current.Catches;
        for (int h = 0; h < 2; h++)
        {
            ArmLocomotion.Hand hand = h == 0 ? picker.body.left : picker.body.right;
            Vector3 at = hand.visual.position;
            speed[h] = Vector3.Lerp(speed[h], (at - before[h]) / Mathf.Max(Time.deltaTime, 0.001f), 0.4f);
            before[h] = at;
            bool pressed = hand.gripHeld && !was[h];
            was[h] = hand.gripHeld;

            if (body[h])
            {
                if (!can || !hand.gripHeld || !body[h].HeldBy(piece[h], hand.visual)) { LetGo(h); continue; }
                if (!body[h].Attached(piece[h])) continue;
                float strain = body[h].Strain(piece[h]);
                XRNode node = h == 0 ? XRNode.LeftHand : XRNode.RightHand;
                if (strain > 0.15f) Monster.Buzz(node, strain * 0.5f, 0.03f);
                if (strain < 1f) continue;
                Tear(body[h], piece[h]);
                Monster.Buzz(node, 1f, 0.18f);
                continue;
            }
            body[h] = null;
            if (!can || !hand.gripHeld || picker.Current.HandFull(h == 0)) continue;
            // Someone alive: holding the grip is enough, so you can grab in the middle of a leap
            if (Hunt.On && Hunt.Here.TryGrab(at, reach + 0.28f + picker.Current.ExtraReach * 0.3f, h == 0)) continue;
            if (!pressed) continue;
            float best = reach + picker.Current.ExtraReach * 0.3f;
            foreach (Remains one in Remains.All)
            {
                int near = one.Near(at, best, out float far);
                if (near < 0) continue;
                best = far;
                body[h] = one;
                piece[h] = near;
            }
            if (!body[h]) continue;
            body[h].Hold(piece[h], hand.visual);
            Held?.Invoke(body[h].Who, piece[h], h == 0, true, Vector3.zero);
            Monster.Buzz(h == 0 ? XRNode.LeftHand : XRNode.RightHand, 0.5f, 0.06f);
        }
    }

    /// <summary>The host says you have hold of someone.</summary>
    public void Adopt(Remains one, bool leftHand)
    {
        int h = leftHand ? 0 : 1;
        body[h] = one;
        piece[h] = Remains.Chest;
        Monster.Buzz(leftHand ? XRNode.LeftHand : XRNode.RightHand, 1f, 0.12f);
    }

    /// <summary>Takes a piece off, here and for everybody else.</summary>
    public static void Tear(Remains one, int piece)
    {
        one.Rip(piece);
        Ripped?.Invoke(one.Who, piece);
    }

    void LetGo(int h)
    {
        body[h].Release(piece[h], speed[h]);
        Held?.Invoke(body[h].Who, piece[h], h == 0, false, speed[h]);
        body[h] = null;
    }
}
