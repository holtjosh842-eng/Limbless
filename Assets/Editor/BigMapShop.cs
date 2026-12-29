using UnityEngine;

/// <summary>The hat stall on the east wall of the Pit, and the coins that pay for it.</summary>
public static partial class StaffFloorBuilder
{
    static readonly Vector3 stall = new Vector3(11.3f, 0, 6f);
    static readonly float[] shelfTops = { 0.5f, 1.16f };

    // The part that never moves is part of the map, so it gets the map's light
    static void HatStall()
    {
        Color wood = ShapeKit.Hex("#7A4A2B"), red = ShapeKit.Hex("#A8232B"), cream_ = ShapeKit.Hex("#E9DCC0");
        ShapeKit.Feel(kit.Box("wood", new Vector3(11.9f, 1.4f, 6f), Quaternion.identity, new Vector3(0.16f, 2.8f, 6.3f), wood, true, 0.03f), MoveSurface.Sound.Wood);
        foreach (float top in shelfTops) ShapeKit.Feel(kit.Box("wood", new Vector3(11.65f, top - 0.04f, 6f), Quaternion.identity, new Vector3(0.44f, 0.08f, 6.1f), wood * 1.35f, true, 0.02f), MoveSurface.Sound.Wood);
        ShapeKit.Feel(kit.Box("wood", new Vector3(11.66f, 0.2f, 6f), Quaternion.identity, new Vector3(0.4f, 0.4f, 6.1f), wood * 0.8f, true, 0.02f), MoveSurface.Sound.Wood);
        ShapeKit.Feel(kit.Box("wood", new Vector3(11.65f, 1.68f, 6f), Quaternion.identity, new Vector3(0.44f, 0.08f, 0.9f), wood * 1.35f, true, 0.02f), MoveSurface.Sound.Wood);
        foreach (float s in new[] { -1f, 1f }) ShapeKit.Feel(kit.Box("wood", new Vector3(11.55f, 1.45f, 6f + s * 3.12f), Quaternion.identity, new Vector3(0.2f, 2.9f, 0.2f), wood * 1.2f, true, 0.03f), MoveSurface.Sound.Wood, true);
        // A striped awning
        for (int i = 0; i < 14; i++)
        {
            float z = 2.85f + i * 0.45f;
            kit.Box("fabric", new Vector3(11.25f, 2.96f, z + 0.225f), Quaternion.Euler(0, 0, 24f), new Vector3(1.5f, 0.04f, 0.45f), i % 2 == 0 ? red : cream_, false, 0.01f);
            kit.Box("fabric", new Vector3(10.56f, 2.55f, z + 0.225f), Quaternion.identity, new Vector3(0.03f, 0.24f, 0.44f), i % 2 == 0 ? red : cream_, false, 0.01f);
        }
        foreach (float z in new[] { 4.3f, 7.7f })
        {
            kit.lamps.Add(new ShapeKit.Lamp { at = new Vector3(10.5f, 2.2f, z), colour = new Color(2.6f, 2.1f, 1.3f), reach = 2.6f });
            Bar("glow", new Vector3(11.2f, 2.72f, z), Quaternion.identity, new Vector3(0.1f, 0.05f, 0.9f), ShapeKit.Glow(warm));
        }
        Fairy(0.14f, new Vector3(10.5f, 2.5f, 2.9f), new Vector3(10.5f, 2.5f, 6f), new Vector3(10.5f, 2.5f, 9.1f));
    }

    static void HatShopParts()
    {
        var picker = Object.FindAnyObjectByType<MonsterPicker>();
        var shop = new GameObject("Hat Shop").AddComponent<HatShop>();
        shop.transform.SetPositionAndRotation(stall, Quaternion.Euler(0, 90, 0));
        shop.body = picker.body;
        shop.picker = picker;
        shop.plain = GymBuilder.Plain("Key", new Color(0.30f, 0.34f, 0.42f));
        shop.lit = shop.sure = GymBuilder.Plain("Price Asked", new Color(0.72f, 0.47f, 0.05f));
        shop.worn = GymBuilder.Plain("Hat Worn", new Color(0.10f, 0.42f, 0.16f));
        Transform goods = GymBuilder.Child(shop.transform, "Goods");
        shop.goods = goods.gameObject;

        int n = Wallet.Hats.Length;
        shop.hats = new Mesh[n];
        shop.shown = new Transform[n];
        shop.keys = new Transform[n + 1];
        shop.tags = new TextMesh[n + 1];
        for (int i = 0; i <= n; i++)
        {
            bool none = i == n;
            float x = none ? 1.75f : (i % 8 - 3.5f) * 0.73f, top = none ? 0f : shelfTops[1 - i / 8]; // the cheap ones on top, where they are easy to reach
            Vector3 at = none ? new Vector3(x, 1.72f, 0.1f) : new Vector3(x, top - 0.13f, 0.03f);
            shop.keys[i] = GymBuilder.Plate(goods, "Key " + i, at, new Vector3(0.64f, 0.17f, 0.04f), shop.plain).transform;
            shop.tags[i] = GymBuilder.Label(goods, "", at + Vector3.back * 0.024f, 0.0078f);
            if (none) continue;
            shop.hats[i] = GorillaShapes.Hat(i);
            shop.shown[i] = Look(goods, "Hat " + i, shop.hats[i]);
            shop.shown[i].localPosition = new Vector3(x, top - 0.075f, 0.36f);
        }
        TextMesh sign = GymBuilder.Label(goods, "HATS", new Vector3(-1.75f, 2.28f, 0.5f), 0.045f);
        sign.color = new Color(1f, 0.82f, 0.25f);
        GymBuilder.Label(goods, "HEADS NOT INCLUDED", new Vector3(-1.75f, 1.98f, 0.5f), 0.011f);
        shop.purse = GymBuilder.Label(goods, "", new Vector3(1.75f, 2.2f, 0.5f), 0.013f);
        shop.purse.color = new Color(1f, 0.82f, 0.25f);

        shop.dummy = GymBuilder.Child(goods, "Big Head");
        shop.dummy.localPosition = new Vector3(0, 2.04f, 0.33f);
        shop.dummy.localScale = Vector3.one * 1.7f;
        Transform face = Look(shop.dummy, "Face", GorillaShapes.Head), hat = Look(shop.dummy, "Hat", null);
        shop.dummyFace = face.GetComponent<Renderer>();
        shop.dummyHat = hat.GetComponent<MeshFilter>();

        var coins = new GameObject("Coins").AddComponent<Coins>();
        coins.body = picker.body;
        coins.coin = GorillaShapes.Coin;
        coins.gold = GymBuilder.Fur;
    }
}
