using UnityEngine;

/// <summary>Tonne's body: a walking boiler with stone arms, a glowing grate and stubby legs. Rods are drawn in stone.</summary>
public class TonneLook : RodBody
{
    public Material iron;

    Transform boiler, lid, belly, pipe, fistL, fistR;
    readonly Transform[] eyes = new Transform[2], grate = new Transform[4], bands = new Transform[2];
    readonly Vector3[] feet = new Vector3[2];

    void Build()
    {
        fistL = Ball("Fist", wire);
        fistR = Ball("Fist", wire);
        if (ownView) return;
        boiler = Shape("Boiler", PrimitiveType.Cylinder, iron);
        lid = Ball("Lid", iron);
        belly = Ball("Belly", iron);
        pipe = Shape("Pipe", PrimitiveType.Cylinder, iron);
        for (int i = 0; i < 2; i++)
        {
            eyes[i] = Ball("Eye", eye);
            bands[i] = Shape("Band", PrimitiveType.Cylinder, wire);
        }
        for (int i = 0; i < grate.Length; i++) grate[i] = Shape("Grate", PrimitiveType.Cube, eye);
    }

    protected override void Draw()
    {
        if (!fistL) Build();
        Vector3 ahead = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        ahead = ahead.sqrMagnitude < 1e-4f ? Vector3.ProjectOnPlane(head.up, Vector3.up).normalized : ahead.normalized;
        Vector3 side = Vector3.Cross(Vector3.up, ahead);
        var facing = Quaternion.LookRotation(ahead, Vector3.up);
        Vector3 middle = head.position - Vector3.up * 0.30f - ahead * 0.24f;

        for (int s = -1; s <= 1; s += 2)
        {
            Transform hand = s < 0 ? left : right, fist = s < 0 ? fistL : fistR;
            Vector3 shoulder = middle + Vector3.up * 0.14f + side * (0.40f * s);
            Vector3 elbow = Bend(shoulder, hand.position, 0.55f, side * s + Vector3.down * 0.3f);
            Rod(shoulder, elbow, 0.065f);
            Rod(elbow, hand.position, 0.085f);
            fist.SetPositionAndRotation(hand.position, hand.rotation);
            fist.localScale = new Vector3(0.24f, 0.22f, 0.27f);
        }
        if (ownView) return;

        boiler.SetPositionAndRotation(middle, facing);
        boiler.localScale = new Vector3(0.72f, 0.26f, 0.62f);
        lid.SetPositionAndRotation(middle + Vector3.up * 0.26f, facing);
        lid.localScale = new Vector3(0.70f, 0.34f, 0.60f);
        belly.SetPositionAndRotation(middle - Vector3.up * 0.26f, facing);
        belly.localScale = new Vector3(0.70f, 0.24f, 0.60f);
        pipe.SetPositionAndRotation(middle + Vector3.up * 0.48f - ahead * 0.16f + side * 0.16f, facing * Quaternion.Euler(-10f, 0f, -8f));
        pipe.localScale = new Vector3(0.12f, 0.17f, 0.12f);
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1f : 1f;
            bands[i].SetPositionAndRotation(middle + Vector3.up * (0.2f * s), facing);
            bands[i].localScale = new Vector3(0.75f, 0.018f, 0.65f);
            // small sulky eyes, close together
            eyes[i].position = middle + Vector3.up * 0.30f + ahead * 0.275f + side * (0.075f * s);
            eyes[i].rotation = facing;
            eyes[i].localScale = new Vector3(0.06f, 0.035f, 0.05f);

            Vector3 hip = middle - Vector3.up * 0.28f + side * (0.18f * s);
            Vector3 want = Physics.Raycast(hip, Vector3.down, out RaycastHit hit, 0.7f, 1, QueryTriggerInteraction.Ignore) ? hit.point : hip + Vector3.down * 0.3f;
            if (!placed || (feet[i] - want).sqrMagnitude > 0.2f * 0.2f) feet[i] = want + (placed ? ahead * 0.08f : Vector3.zero);
            Rod(hip, feet[i] + Vector3.up * 0.06f, 0.075f);
        }
        for (int i = 0; i < grate.Length; i++)
        {
            float x = (i - 1.5f) * 0.075f;
            grate[i].SetPositionAndRotation(middle - Vector3.up * 0.02f + ahead * (0.305f - Mathf.Abs(x) * 0.12f) + side * x, facing);
            grate[i].localScale = new Vector3(0.032f, 0.2f, 0.03f);
        }
    }
}
