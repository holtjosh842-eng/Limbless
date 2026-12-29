using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// The hat stall. Under every hat is a key with its price: push it once to see the hat on the big head, and again to buy
/// it. Hats you own go on and off with one push. Its front faces its own -z.
/// </summary>
[DefaultExecutionOrder(109)]
public class HatShop : MonoBehaviour
{
    public ArmLocomotion body;
    public MonsterPicker picker;
    public Transform[] keys, shown;
    public TextMesh[] tags;
    public TextMesh purse;
    [Tooltip("The big head on top, and the hat it is trying on.")] public Transform dummy;
    public MeshFilter dummyHat;
    public Renderer dummyFace;
    public Mesh[] hats;
    public Material plain, lit, worn, sure;
    public Vector2 half = new Vector2(0.32f, 0.085f);
    public GameObject goods;

    float left, right, wait, sureUntil, purseSays;
    int asking = -1, trying = -1, coins = -1;
    string purseText = "";
    Material skin;
    AudioClip buy, nope, click;

    void Start()
    {
        buy = Synth.Make("Buy", 0.8f, t => Mathf.Sin(2f * Mathf.PI * (t < 0.15f ? 880f : 1320f) * t) * 0.3f * Mathf.Exp(-t * 5f));
        nope = Synth.Make("Nope", 0.3f, t => Mathf.Sin(2f * Mathf.PI * 150f * t) * 0.4f * Mathf.Exp(-t * 9f));
        click = Synth.Make("Click", 0.05f, t => 0f);
        skin = new Material(dummyFace.sharedMaterial);
        dummyFace.sharedMaterial = skin;
        Try(Wallet.Hat);
        Write();
    }

    void OnDestroy() { if (skin) Destroy(skin); }

    void Update()
    {
        bool near = (body.head.position - transform.position).sqrMagnitude < 22f * 22f;
        if (goods.activeSelf != near) goods.SetActive(near);
        if (!near) { left = right = 0f; return; }

        wait -= Time.deltaTime;
        if (asking >= 0 && Time.time > sureUntil)
        {
            asking = -1;
            Try(Wallet.Hat);
            Write();
        }
        if (coins != Wallet.Coins) Write();
        if (purseText != "" && Time.time > purseSays) { purseText = ""; Write(); }
        dummy.localRotation = Quaternion.Euler(0f, 180f + 35f * Mathf.Sin(Time.time * 0.8f), 0f);
        skin.SetColor("_BaseColor", SurvivorLook.Dirty(NetPlayer.Mine ? NetPlayer.Mine.Colour : ((SurvivorLook)picker.self).alone));
        for (int i = 0; i < shown.Length; i++) shown[i].localRotation = Quaternion.Euler(0f, 180f + (i == trying ? Time.time * 90f : 12f * Mathf.Sin(Time.time * 0.6f + i)), 0f);

        Touch(body.left, ref left, XRNode.LeftHand);
        Touch(body.right, ref right, XRNode.RightHand);
    }

    void Touch(ArmLocomotion.Hand hand, ref float before, XRNode node)
    {
        Vector3 at = transform.InverseTransformPoint(hand.position);
        bool through = before < 0f && at.z >= 0f && at.z < 0.3f;
        before = at.z;
        if (!through || wait > 0f || !body.enabled) return;
        for (int i = 0; i < keys.Length; i++)
        {
            Vector3 key = keys[i].localPosition;
            if (Mathf.Abs(at.x - key.x) > half.x || Mathf.Abs(at.y - key.y) > half.y) continue;
            wait = 0.35f;
            Monster.Buzz(node, 0.5f, 0.06f);
            Push(i);
            return;
        }
    }

    /// <summary>The last key is "no hat". Public for tests.</summary>
    public void Push(int key)
    {
        int hat = key < Wallet.Hats.Length ? key : -1;
        AudioClip sound = click;
        if (hat < 0 || Wallet.Owns(hat))
        {
            Wallet.Wear(hat == Wallet.Hat ? -1 : hat);
            asking = -1;
            Try(Wallet.Hat);
        }
        else if (asking != hat)
        {
            // First push only shows it, so nobody spends coins by brushing past
            asking = hat;
            sureUntil = Time.time + 5f;
            Try(hat);
        }
        else if (Wallet.Buy(hat))
        {
            asking = -1;
            sound = buy;
            Tell("IT SUITS YOU!");
        }
        else
        {
            sound = nope;
            sureUntil = Time.time + 2f;
            Tell((Wallet.Hats[hat].price - Wallet.Coins) + " MORE COINS NEEDED");
        }
        Sounds.At(sound, keys[key].position, 0.9f, 16f);
        Write();
    }

    void Tell(string text)
    {
        purseText = text;
        purseSays = Time.time + 2.5f;
    }

    void Try(int hat)
    {
        trying = hat;
        dummyHat.sharedMesh = hat >= 0 && hat < hats.Length ? hats[hat] : null;
    }

    void Write()
    {
        coins = Wallet.Coins;
        purse.text = purseText != "" ? purseText : "YOU HAVE " + coins + (coins == 1 ? " COIN" : " COINS");
        for (int i = 0; i < keys.Length; i++)
        {
            bool none = i >= Wallet.Hats.Length, on = none ? Wallet.Hat < 0 : Wallet.Hat == i;
            string name = none ? "NO HAT" : Wallet.Hats[i].name;
            tags[i].text = none ? name : name + "\n" + (on ? "WEARING" : Wallet.Owns(i) ? "PUT ON" : asking == i ? "BUY? " + Wallet.Hats[i].price : Wallet.Hats[i].price.ToString());
            keys[i].GetComponent<Renderer>().sharedMaterial = on ? worn : asking == i ? sure : plain;
        }
    }
}
