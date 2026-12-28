using UnityEngine;

/// <summary>A Scrap's body: a dented tin with one lamp eye, a bent aerial, a cog on its back, and arms made of pipe.</summary>
public class ScrapLook : RodBody
{
    public Material tin, trim;
    Transform box, lid, lamp, rim, cog, tip, clawL, clawR;

    void Build()
    {
        box = Shape("Tin", PrimitiveType.Cube, tin);
        lid = Shape("Lid", PrimitiveType.Cube, trim);
        rim = Shape("Rim", PrimitiveType.Cylinder, wire);
        lamp = Ball("Lamp", eye);
        cog = Shape("Cog", PrimitiveType.Cylinder, trim);
        tip = Ball("Tip", eye);
        clawL = Shape("Claw", PrimitiveType.Cube, trim);
        clawR = Shape("Claw", PrimitiveType.Cube, trim);
        if (!ownView) return;
        foreach (Transform part in new[] { box, lid, rim, lamp, cog, tip }) part.gameObject.SetActive(false);
    }

    protected override void Draw()
    {
        if (!box) Build();
        Vector3 ahead = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        ahead = ahead.sqrMagnitude < 1e-4f ? Vector3.forward : ahead.normalized;
        Quaternion facing = Quaternion.LookRotation(ahead), tilt = Quaternion.Slerp(facing, head.rotation, 0.6f);
        Vector3 middle = head.position - ahead * 0.06f - Vector3.up * 0.05f;
        box.SetPositionAndRotation(middle, tilt * Quaternion.Euler(0, 0, 5));
        box.localScale = new Vector3(0.24f, 0.22f, 0.2f);
        lid.SetPositionAndRotation(middle + tilt * new Vector3(0.01f, 0.125f, -0.01f), tilt * Quaternion.Euler(-8, 6, 5));
        lid.localScale = new Vector3(0.26f, 0.03f, 0.22f);
        rim.SetPositionAndRotation(middle + tilt * new Vector3(0, 0.03f, 0.105f), tilt * Quaternion.Euler(90, 0, 0));
        rim.localScale = new Vector3(0.14f, 0.02f, 0.14f);
        lamp.SetPositionAndRotation(middle + tilt * new Vector3(0, 0.03f, 0.115f), tilt);
        lamp.localScale = new Vector3(0.1f, 0.1f, 0.06f);
        cog.SetPositionAndRotation(middle + tilt * new Vector3(0, 0, -0.13f), tilt * Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, Time.time * 120f, 0));
        cog.localScale = new Vector3(0.13f, 0.02f, 0.13f);
        Vector3 aerial = middle + tilt * new Vector3(0.07f, 0.14f, -0.04f), bent = aerial + tilt * new Vector3(0.05f, 0.12f, 0), end = bent + tilt * new Vector3(-0.04f, 0.09f, 0.03f);
        tip.position = end;
        tip.localScale = Vector3.one * 0.035f;
        if (!ownView) { Rod(aerial, bent, 0.007f); Rod(bent, end, 0.007f); }
        for (int s = -1; s <= 1; s += 2)
        {
            Transform hand = s < 0 ? left : right, claw = s < 0 ? clawL : clawR;
            Vector3 shoulder = middle + facing * new Vector3(0.13f * s, -0.04f, 0);
            Vector3 elbow = Bend(shoulder, hand.position, 0.4f, facing * new Vector3(s, 0.4f, -0.4f));
            Rod(shoulder, elbow, 0.02f);
            Rod(elbow, hand.position, 0.017f);
            claw.SetPositionAndRotation(hand.position, hand.rotation);
            claw.localScale = new Vector3(0.075f, 0.05f, 0.07f);
            for (int f = -1; f <= 1; f += 2) Rod(hand.position + hand.right * (0.03f * f), hand.position + hand.right * (0.02f * f) + hand.forward * 0.1f - hand.up * 0.02f, 0.011f);
        }
    }
}
