using UnityEngine;

/// <summary>A cheap mirror: a second monster stands behind a window and copies the player backwards. Real mirrors are slow on Quest.</summary>
[DefaultExecutionOrder(115)]
public class MirrorTwin : MonoBehaviour
{
    public MonsterPicker picker;
    [Tooltip("One per monster, in the picker's order.")] public RodBody[] looks;
    [Tooltip("When you aren't a monster.")] public RodBody self;
    public Transform head, left, right;
    public float mirrorZ;
    public float showWithin = 9f;

    void LateUpdate() => Copy();

    public void Copy()
    {
        ArmLocomotion body = picker.body;
        bool near = Mathf.Abs(body.head.position.z - mirrorZ) < showWithin;
        for (int i = 0; i < looks.Length; i++)
        {
            bool show = near && picker.monsters[i] == picker.Current;
            if (looks[i].gameObject.activeSelf != show) looks[i].gameObject.SetActive(show);
            Vector3 surface = picker.monsters[i].look.surface;
            looks[i].power = picker.monsters[i].look.power;
            looks[i].jolt = picker.monsters[i].look.jolt;
            looks[i].surface = new Vector3(surface.x, surface.y, -surface.z);
        }
        bool plain = near && !picker.Current;
        if (self.gameObject.activeSelf != plain) self.gameObject.SetActive(plain);
        if (!near) return;
        Flip(body.head, head);
        // A reflection's right hand is your left, or its arms would cross.
        Flip(body.left.visual, right);
        Flip(body.right.visual, left);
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
