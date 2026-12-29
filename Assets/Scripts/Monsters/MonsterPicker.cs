using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

/// <summary>For testing: A (or M on a keyboard) goes from player to each monster and back. Also keeps the catch count.</summary>
[DefaultExecutionOrder(105)]
public class MonsterPicker : MonoBehaviour
{
    public ArmLocomotion body;
    public Monster[] monsters;
    public TextMesh sign;
    [Tooltip("Your own body when you aren't a monster.")] public RodBody self;
    [System.NonSerialized] public string note = "";
    /// <summary>Shown instead of the usual text, during a hunt.</summary>
    [System.NonSerialized] public string headline;

    public Monster Current { get; private set; }
    public int Catches { get; private set; }

    InputAction next;

    void Awake()
    {
        next = new InputAction("Change Body", InputActionType.Button, "<XRController>{RightHand}/{PrimaryButton}");
        next.AddBinding("<Keyboard>/m");
    }

    void OnEnable() => next?.Enable();
    void OnDisable() => next?.Disable();
    void Start() => WriteSign();

    void Update()
    {
        if (!next.WasPressedThisFrame()) return;
        if (Hunt.On) { Hunt.Here.SwapMonster(); return; }
        int index = System.Array.IndexOf(monsters, Current) + 1;
        // Helpers can only be played in a hunt
        Pick(index < monsters.Length && monsters[index].Catches ? index : -1);
    }

    /// <summary>Becomes a monster by number. Anything past the end is the player.</summary>
    public void Pick(int index)
    {
        if (Current) Current.SetActive(false);
        Current = index >= 0 && index < monsters.Length ? monsters[index] : null;
        if (Current) Current.SetActive(true);
        if (self) self.gameObject.SetActive(!Current);
        WriteSign();
    }

    public void Caught()
    {
        Catches++;
        if (Hunt.On) Wallet.Earn(10, "CAUGHT ONE");
        Monster.Buzz(XRNode.LeftHand, 1f, 0.15f);
        Monster.Buzz(XRNode.RightHand, 1f, 0.15f);
        WriteSign();
    }

    public void WriteSign()
    {
        if (!sign) return;
        if (headline != null) { sign.text = headline; return; }
        sign.text = Current ? Current.Title + "   caught: " + Catches + "\n" + Current.Help : "PLAYER\npress A to become a monster";
        if (note != "") sign.text += "\n" + note;
    }
}
