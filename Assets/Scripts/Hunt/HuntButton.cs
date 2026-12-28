using UnityEngine;
using UnityEngine.XR;

/// <summary>The big button that starts and ends a hunt. Like the online board, you push a hand through one of its two keys. Its front faces its own -z.</summary>
[DefaultExecutionOrder(109)]
public class HuntButton : MonoBehaviour
{
    public Hunt hunt;
    public ArmLocomotion body;
    public Transform plate, plate2;
    public Vector2 half = new Vector2(0.45f, 0.2f);
    public TextMesh label, label2, screen;
    public Material normal, pressed;

    float left, right, wait;
    HuntMode last;
    string shown = "";

    void Update()
    {
        wait -= Time.deltaTime;
        plate.GetComponent<Renderer>().sharedMaterial = wait > 0.6f && last == HuntMode.Cores ? pressed : normal;
        plate2.GetComponent<Renderer>().sharedMaterial = wait > 0.6f && last == HuntMode.Infection ? pressed : normal;
        Touch(body.left, ref left, XRNode.LeftHand);
        Touch(body.right, ref right, XRNode.RightHand);

        bool boss = !NetMatch.IsGuest;
        string text = !Hunt.On ? hunt.Missing != "" ? hunt.Missing : "hunt: bring power cores\nto the lift and escape\ninfection: if you're caught\nyou turn into a monster" : boss ? "a round is on\npush to stop it" : "a round is on";
        if (text == shown) return;
        screen.text = shown = text;
        label.text = Hunt.On ? "END ROUND" : "START HUNT";
        label2.text = Hunt.On ? "END ROUND" : "INFECTION";
    }

    void Touch(ArmLocomotion.Hand hand, ref float before, XRNode node)
    {
        Vector3 at = transform.InverseTransformPoint(hand.position);
        bool through = before < 0f && at.z >= 0f && at.z < 0.4f;
        before = at.z;
        bool On(Transform key) => Mathf.Abs(at.x - key.localPosition.x) < half.x && Mathf.Abs(at.y - key.localPosition.y) < half.y;
        if (!through || wait > 0f || (!On(plate) && !On(plate2))) return;
        last = On(plate) ? HuntMode.Cores : HuntMode.Infection;
        wait = 1f; // long enough that one push can't start it and stop it again
        Monster.Buzz(node, 0.7f, 0.1f);
        hunt.Press(last);
    }
}
