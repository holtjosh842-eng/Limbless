using UnityEngine;

/// <summary>Gutter's body: flat, wide, too many elbows. It lies along whatever it is holding.</summary>
public class GutterLook : RodBody
{
    Transform shell, face;
    readonly Transform[] eyes = new Transform[5];
    readonly Vector3[] feet = new Vector3[4];

    void Build()
    {
        shell = Ball("Shell", wire);
        face = Ball("Face", wire);
        for (int i = 0; i < eyes.Length; i++) eyes[i] = Ball("Eye", eye);
        shell.gameObject.SetActive(!ownView);
        face.gameObject.SetActive(!ownView);
        foreach (Transform e in eyes) e.gameObject.SetActive(!ownView);
    }

    protected override void Draw()
    {
        if (!shell) Build();
        Vector3 up = surface.sqrMagnitude < 0.01f ? Vector3.up : surface.normalized;
        Vector3 ahead = Vector3.ProjectOnPlane(head.forward, up);
        ahead = ahead.sqrMagnitude < 1e-4f ? Vector3.Cross(up, head.right).normalized : ahead.normalized;
        Vector3 side = Vector3.Cross(up, ahead);
        Vector3 middle = head.position - ahead * 0.34f - up * 0.10f;

        // Front arms: three bones, so there's an elbow too many
        for (int s = -1; s <= 1; s += 2)
        {
            Transform hand = s < 0 ? left : right;
            Vector3 shoulder = middle + ahead * 0.12f + side * (0.24f * s);
            Vector3 mid = Vector3.Lerp(shoulder, hand.position, 0.5f) - up * 0.07f;
            Vector3 elbow1 = Bend(shoulder, mid, 0.34f, up + side * s * 0.6f), elbow2 = Bend(mid, hand.position, 0.34f, up * 0.8f + side * s);
            Rod(shoulder, elbow1, 0.022f);
            Rod(elbow1, mid, 0.018f);
            Rod(mid, elbow2, 0.018f);
            Rod(elbow2, hand.position, 0.014f);
            for (int i = 0; i < 5; i++)
            {
                float a = (i - 2) * 32f;
                Vector3 finger = Quaternion.AngleAxis(a, hand.up) * hand.forward;
                Vector3 tip = hand.position + finger * 0.13f;
                Rod(hand.position, tip, 0.009f);
            }
        }
        if (ownView) return;

        var flat = Quaternion.LookRotation(ahead, up);
        shell.SetPositionAndRotation(middle, flat);
        shell.localScale = new Vector3(0.62f, 0.12f, 0.52f);
        face.SetPositionAndRotation(head.position - head.forward * 0.03f, head.rotation);
        face.localScale = new Vector3(0.30f, 0.10f, 0.18f);
        for (int i = 0; i < eyes.Length; i++)
        {
            float x = (i - 2) * 0.052f;
            eyes[i].position = head.position + head.forward * (0.055f - Mathf.Abs(x) * 0.25f) + head.right * x + head.up * 0.012f;
            eyes[i].localScale = Vector3.one * (i == 2 ? 0.034f : 0.022f);
        }
        Rod(middle + ahead * 0.18f, head.position - head.forward * 0.08f, 0.024f);

        // Four back legs that grab the surface and skitter after it
        for (int i = 0; i < 4; i++)
        {
            float s = i % 2 == 0 ? -1f : 1f, back = i < 2 ? 0.02f : 0.22f;
            Vector3 hip = middle + side * (0.24f * s) - ahead * back;
            Vector3 want = hip + side * (0.30f * s) - ahead * (back * 1.3f);
            want = Physics.Raycast(want + up * 0.1f, -up, out RaycastHit hit, 0.9f, 1, QueryTriggerInteraction.Ignore) ? hit.point : want - up * 0.30f;
            if (!placed || (feet[i] - want).sqrMagnitude > 0.22f * 0.22f) feet[i] = want + ahead * (placed ? 0.12f : 0f);
            Vector3 mid = Vector3.Lerp(hip, feet[i], 0.45f) + up * 0.05f;
            Vector3 knee1 = Bend(hip, mid, 0.17f, up), knee2 = Bend(mid, feet[i], 0.22f, up + side * s);
            Rod(hip, knee1, 0.015f);
            Rod(knee1, mid, 0.013f);
            Rod(mid, knee2, 0.013f);
            Rod(knee2, feet[i], 0.009f);
        }
    }
}
