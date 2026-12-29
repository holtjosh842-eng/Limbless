using UnityEngine;

/// <summary>Where blood dried long before you came. The map builder decides where.</summary>
public class OldBlood : MonoBehaviour
{
    public Gore.Mark[] marks;
    void Start() { if (Gore.Here) Gore.Here.Old(marks); }
}
