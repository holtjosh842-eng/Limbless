using UnityEditor;
using UnityEngine;

/// <summary>Makes the game's own blocky lettering. Each letter is five dots wide and seven tall; small letters look like capitals.</summary>
public static class PixelLetters
{
    const string Path = "Assets/Materials/Gym/Pixel Letters";
    /// <summary>Old labels were sized for a normal font. This makes a letter here about as tall.</summary>
    public const float Scale = 8.2f;

    // Five columns for each letter; the lowest bit is the top dot
    const string Letters = " !\"'()+,-./0123456789:?ABCDEFGHIJKLMNOPQRSTUVWXYZ%&>";
    const string Dots =
        "0000000000" + "00005F0000" + "0007000700" + "0000030000" + "001C224100" + "0041221C00" + "08083E0808" + "0050300000" + "0808080808" + "0060600000" + "2010080402" +
        "3E5149453E" + "00427F4000" + "4261514946" + "2141454B31" + "1814127F10" + "2745454539" + "3C4A494930" + "0171090503" + "3649494936" + "064949291E" + "0036360000" + "0201510906" +
        "7E1111117E" + "7F49494936" + "3E41414122" + "7F4141221C" + "7F49494941" + "7F09090901" + "3E4149497A" + "7F0808087F" + "00417F4100" + "2040413F01" + "7F08142241" + "7F40404040" + "7F020C027F" +
        "7F0408107F" + "3E4141413E" + "7F09090906" + "3E4151215E" + "7F09192946" + "4649494931" + "01017F0101" + "3F4040403F" + "1F2040201F" + "3F4038403F" + "6314081463" + "0708700807" + "6151494543" +
        "2313086462" + "3649552250" + "0041221408";

    static Font font;
    static Material ink;

    public static Font Font { get { Make(); return font; } }
    public static Material Ink { get { Make(); return ink; } }

    static void Make()
    {
        if (font && ink) return;
        font = AssetDatabase.LoadAssetAtPath<Font>(Path + ".fontsettings");
        ink = AssetDatabase.LoadAssetAtPath<Material>(Path + ".mat");
        if (font && ink) return;

        // Each dot is several real pixels, so the edges stay clean when it is seen from the side
        const int dot = 6, across = 8, cellX = 8 * dot, cellY = 10 * dot, wide = 512, tall = 512;
        var picture = new Texture2D(wide, tall, TextureFormat.RGBA32, true, true) { name = "Pixel Letters", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
        var pixels = new Color32[wide * tall];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 0);
        var info = new System.Collections.Generic.List<CharacterInfo>();
        for (int k = 0; k < Letters.Length; k++)
        {
            int x0 = k % across * cellX + dot, y0 = k / across * cellY + dot;
            for (int column = 0; column < 5; column++)
            {
                int bits = System.Convert.ToInt32(Dots.Substring(k * 10 + column * 2, 2), 16);
                for (int row = 0; row < 7; row++)
                {
                    if ((bits >> row & 1) == 0) continue;
                    for (int a = 0; a < dot; a++) for (int b = 0; b < dot; b++) pixels[(y0 + (6 - row) * dot + b) * wide + x0 + column * dot + a].a = 255;
                }
            }
            // Half a dot of room on every side, so soft edges aren't cut off
            const float m = dot * 0.5f;
            Vector2 low = new Vector2((x0 - m) / wide, (y0 - m) / tall), high = new Vector2((x0 + 5 * dot + m) / wide, (y0 + 7 * dot + m) / tall);
            void Add(char letter) => info.Add(new CharacterInfo
            {
                index = letter, advance = 6 * 2, minX = -1, maxX = 11, minY = -1, maxY = 15,
                uvBottomLeft = low, uvTopRight = high, uvBottomRight = new Vector2(high.x, low.y), uvTopLeft = new Vector2(low.x, high.y)
            });
            Add(Letters[k]);
            if (char.IsLetter(Letters[k])) Add(char.ToLowerInvariant(Letters[k]));
        }
        picture.SetPixels32(pixels);
        picture.Apply(true);
        AssetDatabase.CreateAsset(picture, Path + " Picture.asset"); // first, or the material forgets it

        ink = new Material(Shader.Find("VR Game/Solid Text")) { mainTexture = picture };
        AssetDatabase.CreateAsset(ink, Path + ".mat");
        font = new Font("Pixel Letters") { material = ink, characterInfo = info.ToArray() };
        AssetDatabase.CreateAsset(font, Path + ".fontsettings");
        var inside = new SerializedObject(font);
        inside.FindProperty("m_LineSpacing").floatValue = 22f;
        SerializedProperty ascent = inside.FindProperty("m_Ascent");
        if (ascent != null) ascent.floatValue = 14f;
        inside.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }

    /// <summary>Dresses a text in these letters. "size" is as for a normal font at 90.</summary>
    public static void Use(TextMesh text, float size)
    {
        text.font = Font;
        text.fontSize = 0;
        text.characterSize = size * Scale * 0.5f; // a dot is two units here
        text.GetComponent<Renderer>().sharedMaterial = Ink;
    }
}
