using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Management;

/// <summary>Stops the extra test players from taking over the headset. Only the main Editor uses it.</summary>
static class CloneSetup
{
    static bool IsClone => Application.dataPath.Contains("/Library/VP/");

    [InitializeOnLoadMethod]
    static void OnLoad()
    {
        if (!IsClone) return;
        NoHeadset();
        EditorApplication.playModeStateChanged += _ => NoHeadset();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void OnPlay() { if (IsClone) NoHeadset(); }

    static void NoHeadset()
    {
        if (XRGeneralSettings.Instance) XRGeneralSettings.Instance.InitManagerOnStart = false;
    }
}
