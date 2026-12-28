using UnityEngine;

/// <summary>Makes a TextMesh hide behind things. The font's picture only exists while running, so it is hooked up here.</summary>
[RequireComponent(typeof(TextMesh))]
public class SolidText : MonoBehaviour
{
    public Material material;
    static Material shared;

    void Awake()
    {
        Texture letters = GetComponent<TextMesh>().font.material.mainTexture;
        if (!shared) shared = new Material(material);
        shared.mainTexture = letters;
        GetComponent<Renderer>().sharedMaterial = shared;
    }
}
