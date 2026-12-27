using UnityEngine;

/// <summary>A cheap mirror: a second Lope stands behind a window and copies the player backwards. Real mirrors are slow on Quest.</summary>
[DefaultExecutionOrder(115)]
public class MirrorTwin : MonoBehaviour
{
    public Lope lope;
    public LopeLook look;
    public Transform head, left, right;
    public float mirrorZ;
    public float showWithin = 9f;

    void LateUpdate() => Copy();

    public void Copy()
    {
        bool show = lope.Active && Mathf.Abs(lope.body.head.position.z - mirrorZ) < showWithin;
        if (look.gameObject.activeSelf != show) look.gameObject.SetActive(show);
        if (!show) return;
        Flip(lope.body.head, head);
        Flip(lope.body.left.visual, left);
        Flip(lope.body.right.visual, right);
    }

    void Flip(Transform from, Transform to)
    {
        Vector3 p = from.position, f = from.forward, u = from.up;
        p.z = 2f * mirrorZ - p.z;
        f.z = -f.z;
        u.z = -u.z;
        to.SetPositionAndRotation(p, Quaternion.LookRotation(f, u));
    }
}
