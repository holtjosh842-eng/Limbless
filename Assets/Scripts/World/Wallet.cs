using System;
using UnityEngine;

/// <summary>
/// Your coins and your hats, kept on this headset. Coins only ever buy looks, and only ever come from playing.
/// </summary>
public static class Wallet
{
    /// <summary>In the same order as the hat shapes.</summary>
    public static readonly (string name, int price)[] Hats =
    {
        ("CONE", 40), ("POT", 60), ("PLANT", 80), ("PAPER CROWN", 60), ("BOBBLES", 80), ("HARD HAT", 100), ("LAMPSHADE", 100), ("PROPELLER", 120),
        ("PLUNGER", 60), ("TOASTER", 150), ("DUCK", 180), ("WIZARD", 220), ("HORNS", 260), ("BIRTHDAY", 320), ("SAUCER", 450), ("REAL CROWN", 1000)
    };

    const string CoinsKey = "Wallet Coins", OwnedKey = "Wallet Hats", HatKey = "Wallet Wearing";

    /// <summary>How many came in, and what for.</summary>
    public static event Action<int, string> Earned;

    static bool loaded;
    static int coins, owned, hat;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Fresh()
    {
        loaded = false;
        Earned = null;
    }

    static void Load()
    {
        if (loaded) return;
        loaded = true;
        coins = Mathf.Max(0, PlayerPrefs.GetInt(CoinsKey, 0));
        owned = PlayerPrefs.GetInt(OwnedKey, 0);
        hat = PlayerPrefs.GetInt(HatKey, -1);
        if (PlayerPrefs.HasKey(OwnedKey)) return;
        // Everybody's first hat is a present: one of the plain ones
        hat = UnityEngine.Random.Range(0, 9);
        owned = 1 << hat;
        Save();
    }

    static void Save()
    {
        PlayerPrefs.SetInt(CoinsKey, coins);
        PlayerPrefs.SetInt(OwnedKey, owned);
        PlayerPrefs.SetInt(HatKey, hat);
        PlayerPrefs.Save(); // now, because a headset can be taken off at any moment
    }

    public static int Coins { get { Load(); return coins; } }
    /// <summary>The hat you are wearing, or -1 for none.</summary>
    public static int Hat { get { Load(); return hat; } }
    public static bool Owns(int which) { Load(); return which >= 0 && which < Hats.Length && (owned >> which & 1) == 1; }

    public static void Earn(int many, string why)
    {
        Load();
        if (many <= 0) return;
        coins += many;
        Save();
        Earned?.Invoke(many, why);
    }

    /// <summary>False if you have it already or can't pay.</summary>
    public static bool Buy(int which)
    {
        Load();
        if (which < 0 || which >= Hats.Length || Owns(which) || coins < Hats[which].price) return false;
        coins -= Hats[which].price;
        owned |= 1 << which;
        hat = which;
        Save();
        return true;
    }

    /// <summary>Puts on a hat you own, or takes it off with -1.</summary>
    public static void Wear(int which)
    {
        Load();
        if (which >= 0 && !Owns(which)) return;
        hat = which;
        Save();
    }
}
