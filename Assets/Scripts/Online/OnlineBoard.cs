using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// The board for playing with friends: host, leave, and a keypad for a code. You push a hand through a key to press it.
/// The board isn't solid, because pushing on something solid moves your body instead.
/// </summary>
[DefaultExecutionOrder(105)]
public class OnlineBoard : MonoBehaviour
{
    [System.Serializable]
    public class Key
    {
        public string name;
        public Transform plate;
        public Vector2 half;
        [System.NonSerialized] public float flash;
    }

    public Online online;
    public ArmLocomotion body;
    public Key[] keys;
    public TextMesh screen;
    public Material normal, pressed;
    public int codeLength = 6;

    public string Typed { get; private set; } = "";

    float depthLeft, depthRight, wait;
    AudioSource voice;
    AudioClip click;

    void Start()
    {
        voice = gameObject.AddComponent<AudioSource>();
        voice.spatialBlend = 1f;
        voice.minDistance = 2f;
        click = Synth.Make("Click", 0.05f, t => Mathf.Sin(2f * Mathf.PI * 900f * t) * 0.4f * Mathf.Exp(-t * 80f));
    }

    void Update()
    {
        wait -= Time.deltaTime;
        Touch(body.left, ref depthLeft, XRNode.LeftHand);
        Touch(body.right, ref depthRight, XRNode.RightHand);

        foreach (Key key in keys)
        {
            if (key.flash <= 0f) continue;
            key.flash -= Time.deltaTime;
            if (key.flash <= 0f) key.plate.GetComponent<Renderer>().sharedMaterial = normal;
        }

        string text = online.InRoom ? "TELL YOUR FRIENDS THIS CODE\n" + online.Code + "\nplayers: " + NetPlayer.All.Count
            : online.Busy ? online.Status
            : (online.Status != "" ? online.Status : "PLAY WITH FRIENDS") + "\npush HOST, or type a friend's code\n" + Typed.PadRight(codeLength, '_');
        if (screen.text != text) screen.text = text;
    }

    // The front of the board faces its own -z. A key is pressed when a hand goes through it from the front.
    void Touch(ArmLocomotion.Hand hand, ref float before, XRNode node)
    {
        Vector3 at = transform.InverseTransformPoint(hand.position);
        bool through = before < 0f && at.z >= 0f && at.z < 0.4f;
        before = at.z;
        if (!through || wait > 0f) return;
        foreach (Key key in keys)
        {
            Vector3 centre = key.plate.localPosition;
            if (Mathf.Abs(at.x - centre.x) > key.half.x || Mathf.Abs(at.y - centre.y) > key.half.y) continue;
            wait = 0.12f;
            key.flash = 0.2f;
            key.plate.GetComponent<Renderer>().sharedMaterial = pressed;
            voice.PlayOneShot(click);
            Monster.Buzz(node, 0.5f, 0.05f);
            Press(key.name);
            return;
        }
    }

    public void Press(string key)
    {
        if (key == "LEAVE") { _ = online.Leave(); return; }
        if (online.Busy || online.InRoom) return;
        if (key == "HOST") _ = online.Host();
        else if (key == "DEL") Typed = Typed.Length > 0 ? Typed.Substring(0, Typed.Length - 1) : "";
        else if (Typed.Length < codeLength)
        {
            Typed += key;
            if (Typed.Length < codeLength) return;
            string code = Typed;
            Typed = "";
            _ = online.Join(code);
        }
    }
}
