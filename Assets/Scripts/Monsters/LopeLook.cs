using UnityEngine;

/// <summary>Lope's body: long, thin, front-heavy, a greyhound made of coat hangers. </summary>
public class LopeLook : RodBody
{
    Transform skull, eyeL, eyeR;
    Vector3 footL, footR, hips;

    void Build()
    {
        skull = Ball("Skull", wire);
        eyeL = Ball("Eye", eye);
        eyeR = Ball("Eye", eye);
        if (ownView) { skull.gameObject.SetActive(false); eyeL.gameObject.SetActive(false); eyeR.gameObject.SetActive(false); }
    }

    protected override void Draw()
    {
        if (!skull) Build();
        Vector3 eyes = head.position, up = Vector3.up;
        Vector3 ahead = Vector3.ProjectOnPlane(head.forward, up);
        ahead = ahead.sqrMagnitude < 1e-4f ? Vector3.forward : ahead.normalized;
        Vector3 side = Vector3.Cross(up, ahead);

        Vector3 neck = eyes - ahead * 0.22f - up * 0.12f;
        Vector3 chest = neck - ahead * 0.10f - up * 0.10f;
        Vector3 wantHips = chest - ahead * 0.75f - up * 0.02f;
        hips = placed ? Vector3.Lerp(hips, wantHips, 0.25f) : wantHips;

        for (int s = -1; s <= 1; s += 2)
        {
            Transform hand = s < 0 ? left : right;
            Vector3 shoulder = chest + side * (0.17f * s);
            Vector3 elbow = Bend(shoulder, hand.position, 0.62f, side * s * 0.7f - ahead * 0.6f + up * 0.3f);
            Rod(shoulder, elbow, 0.016f);
            Rod(elbow, hand.position, 0.013f);
            Vector3 f = hand.forward, w = hand.right;
            for (int i = -1; i <= 1; i++)
            {
                Vector3 knuckle = hand.position + f * 0.09f + w * (i * 0.045f) + hand.up * 0.02f;
                Rod(hand.position, knuckle, 0.010f);
                Rod(knuckle, knuckle + f * 0.10f + w * (i * 0.02f) - hand.up * 0.05f, 0.007f);
            }
        }

        if (!ownView)
        {
            skull.SetPositionAndRotation(eyes - head.forward * 0.02f, head.rotation);
            skull.localScale = new Vector3(0.10f, 0.12f, 0.34f);
            for (int s = -1; s <= 1; s += 2)
            {
                Transform ball = s < 0 ? eyeL : eyeR;
                ball.position = eyes + head.forward * 0.09f + head.right * (0.042f * s) + head.up * 0.025f;
                ball.localScale = Vector3.one * 0.026f;
            }
            Rod(eyes - head.forward * 0.12f, neck, 0.014f);
            Rod(neck, chest, 0.014f);

            // the coat hanger hook over its shoulders
            Vector3 hook = chest + up * 0.05f, was = hook;
            for (int i = 1; i <= 7; i++)
            {
                float a = i / 7f * 4.4f;
                Vector3 next = hook + up * (0.10f + 0.07f * Mathf.Sin(a)) + ahead * (0.07f - 0.07f * Mathf.Cos(a));
                Rod(was, next, 0.009f);
                was = next;
            }

            // ribs: hangers getting smaller towards the hips
            Rod(chest, hips, 0.013f);
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f;
                Vector3 top = Vector3.Lerp(chest, hips, t * 0.85f);
                float w = Mathf.Lerp(0.19f, 0.07f, t), d = Mathf.Lerp(0.24f, 0.07f, t);
                Vector3 a = top - side * w - up * d * 0.55f, b = top + side * w - up * d * 0.55f;
                Rod(top, a, 0.009f);
                Rod(top, b, 0.009f);
                Rod(a, b, 0.007f);
            }
            Legs(side, ahead);
        }
    }

    // Back feet stay planted, then hop to catch up.
    void Legs(Vector3 side, Vector3 ahead)
    {
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 hip = hips + side * (0.07f * s);
            Vector3 want = hip + side * (0.05f * s) + Vector3.down * 0.42f - ahead * 0.05f;
            if (Physics.Raycast(hip, Vector3.down, out RaycastHit hit, 0.9f, 1, QueryTriggerInteraction.Ignore)) want.y = hit.point.y;
            Vector3 foot = s < 0 ? footL : footR;
            if (!placed || (foot - want).sqrMagnitude > 0.3f * 0.3f) foot = want + ahead * (placed ? 0.18f : 0f);
            if (s < 0) footL = foot; else footR = foot;
            Vector3 knee = Bend(hip, foot, 0.36f, -ahead);
            Rod(hip, knee, 0.013f);
            Rod(knee, foot, 0.010f);
            Rod(foot, foot + ahead * 0.13f, 0.009f);
        }
    }
}
