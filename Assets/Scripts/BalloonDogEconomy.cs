using System;
using UnityEngine;

public enum BalloonDogSkinRarity { Common, Uncommon, Rare, Epic, Legendary }

[Serializable]
public readonly struct BalloonDogSkinDefinition
{
    public BalloonDogSkinDefinition(
        string id,
        string displayName,
        int price,
        Color primaryColor,
        Color accentColor,
        BalloonDogSkinRarity rarity = BalloonDogSkinRarity.Common)
    {
        Id = id;
        DisplayName = displayName;
        Price = price;
        PrimaryColor = primaryColor;
        AccentColor = accentColor;
        Rarity = rarity;
    }

    public string Id { get; }
    public string DisplayName { get; }
    public int Price { get; }
    public Color PrimaryColor { get; }
    public Color AccentColor { get; }
    public BalloonDogSkinRarity Rarity { get; }
}

/// <summary>
/// Local persistent coins, gems, ownership and equipped skin.
/// </summary>
public static class BalloonDogEconomy
{
    private const string InitializedKey = "BalloonDog.Economy.Initialized";
    private const string CoinsKey = "BalloonDog.Coins";
    private const string GemsKey = "BalloonDog.Gems";
    public const double MetresPerCoin = 10d;
    public const double RunCoinMultiplier = 1.2d;
    public const int CoinScale = 10;
    private const string CoinScaleMigrationKey = "BalloonDog.Coins.Scale10.v1";
    private const string EquippedSkinKey = "BalloonDog.Skin.Equipped";
    private const string OwnedSkinPrefix = "BalloonDog.Skin.Owned.";
    private const string CaseCollectionResetKey = "BalloonDog.Skins.CaseEconomy.v1";
    private const string CasesOpenedKey = "BalloonDog.Cases.Opened.v1";
    private const string LegendaryMissesKey = "BalloonDog.Cases.LegendaryMisses.v1";
    private const int LegendaryInterval = 20;
    // Indexed by BalloonDogSkinRarity. Empty tiers contribute no weight.
    private static readonly int[] CaseWeights = { 40, 28, 17, 10, 5 };
    public const int LegendaryGemPrice = 500;
    public const int StartingCasePrice = 50 * CoinScale;
    public const int MaximumCasePrice = 600 * CoinScale;

    // The declaration order is the case reward order. CollectionOrder follows the approved gallery.
    private static readonly (BalloonDogSkinDefinition Skin, int CollectionOrder)[] SkinEntries =
    {
        (new BalloonDogSkinDefinition("classic", "CLASSIC", 0,
            new Color(.92f, .08f, .04f), new Color(1f, .38f, .10f)), 0),
        ModelSkin("skin_caramel", "CARAMEL", new Color(.85f, .49f, .16f), BalloonDogSkinRarity.Common, 1),
        ModelSkin("skin_archleenio", "ARCHLEENIO", new Color(.52f, .24f, .85f), BalloonDogSkinRarity.Legendary, 32),
        ModelSkin("skin_aurora", "AURORA", new Color(.22f, .86f, .73f), BalloonDogSkinRarity.Legendary, 33),
        ModelSkin("skin_candy", "CANDY", new Color(1f, .25f, .60f), BalloonDogSkinRarity.Epic, 31),
        ModelSkin("skin_clown", "CLOWN", new Color(1f, .75f, .15f), BalloonDogSkinRarity.Rare, 16),
        ModelSkin("skin_cyber", "CYBER", new Color(.08f, .78f, 1f), BalloonDogSkinRarity.Epic, 24),
        ModelSkin("skin_devil", "DEVIL", new Color(.70f, .05f, .12f), BalloonDogSkinRarity.Epic, 25),
        ModelSkin("skin_dino", "DINO", new Color(.26f, .68f, .18f), BalloonDogSkinRarity.Rare, 17),
        ModelSkin("skin_honey", "HONEY", new Color(1f, .65f, .08f), BalloonDogSkinRarity.Rare, 18),
        ModelSkin("skin_khora", "KHORA", new Color(.70f, .36f, .78f), BalloonDogSkinRarity.Legendary, 34),
        ModelSkin("skin_NİNETAİL", "NINETAIL", new Color(1f, .53f, .24f), BalloonDogSkinRarity.Legendary, 35),
        ModelSkin("skin_pirate", "PIRATE", new Color(.30f, .21f, .15f), BalloonDogSkinRarity.Rare, 19),
        ModelSkin("skin_rainbow", "RAINBOW", new Color(.65f, .58f, 1f), BalloonDogSkinRarity.Common, 2),
        ModelSkin("skin_traxex", "TRAXEX", new Color(.20f, .48f, .90f), BalloonDogSkinRarity.Epic, 26),
        ModelSkin("skin_watermelon", "WATERMELON", new Color(.24f, .75f, .32f), BalloonDogSkinRarity.Common, 3),
        ModelSkin("skin_Baker_Rigged", "BAKER", new Color(.93f, .51f, .58f), BalloonDogSkinRarity.Common, 4),
        ModelSkin("skin_CelestialDog_Rigged", "CELESTIAL DOG", new Color(.53f, .31f, .82f), BalloonDogSkinRarity.Epic, 30),
        ModelSkin("skin_ConstructionWorker_Rigged", "CONSTRUCTION WORKER", new Color(1f, .65f, .12f), BalloonDogSkinRarity.Uncommon, 8),
        ModelSkin("skin_EmberStripe_Rigged", "EMBER STRIPE", new Color(.87f, .14f, .11f), BalloonDogSkinRarity.Uncommon, 10),
        ModelSkin("skin_EmeraldDog_Rigged", "EMERALD DOG", new Color(.11f, .60f, .32f), BalloonDogSkinRarity.Epic, 28),
        ModelSkin("skin_Firefighter_Rigged", "FIREFIGHTER", new Color(.86f, .12f, .14f), BalloonDogSkinRarity.Uncommon, 11),
        ModelSkin("skin_FrostTrim_Rigged", "FROST TRIM", new Color(.51f, .83f, .97f), BalloonDogSkinRarity.Common, 5),
        ModelSkin("skin_Gardener_Rigged", "GARDENER", new Color(.40f, .63f, .25f), BalloonDogSkinRarity.Uncommon, 9),
        ModelSkin("skin_MidnightStars_Rigged", "MIDNIGHT STARS", new Color(.14f, .22f, .45f), BalloonDogSkinRarity.Uncommon, 13),
        ModelSkin("skin_ObsidianPhoenix_Rigged", "OBSIDIAN PHOENIX", new Color(.44f, .14f, .20f), BalloonDogSkinRarity.Epic, 27),
        ModelSkin("skin_OceanPearl_Rigged", "OCEAN PEARL", new Color(.22f, .68f, .62f), BalloonDogSkinRarity.Common, 6),
        ModelSkin("skin_PearlDog_Rigged", "PEARL DOG", new Color(.89f, .79f, .92f), BalloonDogSkinRarity.Rare, 23),
        ModelSkin("skin_PostalCarrier_Rigged", "POSTAL CARRIER", new Color(.25f, .42f, .70f), BalloonDogSkinRarity.Uncommon, 14),
        ModelSkin("skin_RainyDay_Rigged", "RAINY DAY", new Color(.96f, .77f, .14f), BalloonDogSkinRarity.Uncommon, 15),
        ModelSkin("skin_Sailor_Rigged", "SAILOR", new Color(.21f, .33f, .60f), BalloonDogSkinRarity.Common, 7),
        ModelSkin("skin_SakuraBloomDog_Rigged", "SAKURA BLOOM DOG", new Color(.95f, .57f, .75f), BalloonDogSkinRarity.Uncommon, 12),
        ModelSkin("skin_StormDog_Rigged", "STORM DOG", new Color(.39f, .45f, .67f), BalloonDogSkinRarity.Epic, 29),
        ModelSkin("skin_emeraldsmall_Rigged", "SMALL EMERALD", new Color(.18f, .70f, .39f), BalloonDogSkinRarity.Rare, 20),
        ModelSkin("skin_icecrystall", "ICE CRYSTAL", new Color(.59f, .81f, .97f), BalloonDogSkinRarity.Legendary, 36),
        ModelSkin("skin_smallstorm_Rigged", "SMALL STORM", new Color(.50f, .56f, .78f), BalloonDogSkinRarity.Rare, 21),
        ModelSkin("skin_worker", "WORKER", new Color(.84f, .58f, .29f), BalloonDogSkinRarity.Rare, 22)
    };

    private static readonly BalloonDogSkinDefinition[] SkinCatalog =
        Array.ConvertAll(SkinEntries, entry => entry.Skin);

    private static (BalloonDogSkinDefinition Skin, int CollectionOrder) ModelSkin(
        string id, string name, Color swatch, BalloonDogSkinRarity rarity, int collectionOrder) =>
        (new BalloonDogSkinDefinition(id, name, 0, swatch, Color.white, rarity), collectionOrder);

    public static BalloonDogSkinDefinition[] CollectionSkins { get; } = BuildCollectionCatalog();

    private static BalloonDogSkinDefinition[] BuildCollectionCatalog()
    {
        BalloonDogSkinDefinition[] collection = new BalloonDogSkinDefinition[SkinEntries.Length];
        foreach (var entry in SkinEntries)
        {
            collection[entry.CollectionOrder] = entry.Skin;
        }
        return collection;
    }

    public static int CasesOpened
    {
        get { EnsureInitialized(); return Mathf.Max(0, PlayerPrefs.GetInt(CasesOpenedKey, 0)); }
    }

    public static int CasePrice => CalculateCasePrice(CasesOpened);

    public static int CalculateCasePrice(int successfulOpenings) =>
        StartingCasePrice * (Mathf.Clamp(successfulOpenings, 0, MaximumCasePrice / StartingCasePrice - 1) + 1);

    public static event Action Changed;

    public static BalloonDogSkinDefinition[] Skins => SkinCatalog;

    public static int Coins
    {
        get
        {
            EnsureInitialized();
            return Mathf.Max(0, PlayerPrefs.GetInt(CoinsKey, 0));
        }
    }

    public static int Gems
    {
        get { EnsureInitialized(); return Mathf.Max(0, PlayerPrefs.GetInt(GemsKey, 0)); }
    }

    public static string EquippedSkinId
    {
        get
        {
            EnsureInitialized();
            return PlayerPrefs.GetString(EquippedSkinKey, "classic");
        }
    }

    public static BalloonDogSkinDefinition EquippedSkin =>
        FindSkin(EquippedSkinId);

    public static bool AllSkinsOwned
    {
        get
        {
            EnsureInitialized();
            foreach (BalloonDogSkinDefinition skin in SkinCatalog)
            {
                if (!IsOwned(skin.Id))
                {
                    return false;
                }
            }

            return true;
        }
    }

    public static BalloonDogSkinDefinition FindSkin(string id)
    {
        foreach (BalloonDogSkinDefinition skin in SkinCatalog)
        {
            if (string.Equals(skin.Id, id, StringComparison.Ordinal))
            {
                return skin;
            }
        }

        return SkinCatalog[0];
    }

    public static bool IsOwned(string skinId)
    {
        EnsureInitialized();
        return string.Equals(skinId, "classic", StringComparison.Ordinal) ||
               PlayerPrefs.GetInt(OwnedSkinPrefix + skinId, 0) == 1;
    }

    public static bool TryPurchase(string skinId)
    {
        EnsureInitialized();
        BalloonDogSkinDefinition skin = FindSkin(skinId);

        if (IsOwned(skin.Id))
        {
            Equip(skin.Id);
            return true;
        }

        int balance = Coins;
        if (skin.Price <= 0 || balance < skin.Price)
        {
            return false;
        }

        PlayerPrefs.SetInt(CoinsKey, balance - skin.Price);
        PlayerPrefs.SetInt(OwnedSkinPrefix + skin.Id, 1);
        PlayerPrefs.SetString(EquippedSkinKey, skin.Id);
        BalloonDogOnline.Save();
        Changed?.Invoke();
        return true;
    }

    public static bool TryBuyLegendary(string skinId)
    {
        EnsureInitialized();
        var skin = FindSkin(skinId);
        if (skin.Id != skinId || skin.Rarity != BalloonDogSkinRarity.Legendary || IsOwned(skinId))
            return false;
        int balance = Gems;
        if (balance < LegendaryGemPrice) return false;

        // Persist the debit, ownership and equipped skin together. Case counters stay unchanged.
        PlayerPrefs.SetInt(GemsKey, balance - LegendaryGemPrice);
        PlayerPrefs.SetInt(OwnedSkinPrefix + skinId, 1);
        PlayerPrefs.SetString(EquippedSkinKey, skinId);
        BalloonDogOnline.Save();
        Changed?.Invoke();
        return true;
    }

    private static int LegendaryMisses =>
        Mathf.Clamp(PlayerPrefs.GetInt(LegendaryMissesKey, 0), 0, LegendaryInterval - 1);

    public static BalloonDogSkinDefinition PeekNextLockedSkin()
    {
        EnsureInitialized();
        var counts = new int[CaseWeights.Length];
        int totalWeight = 0;
        foreach (var skin in SkinCatalog)
        {
            if (IsOwned(skin.Id)) continue;
            int tier = (int)skin.Rarity;
            if (++counts[tier] == 1) totalWeight += CaseWeights[tier];
        }
        if (totalWeight == 0) return EquippedSkin;

        int selected = (int)BalloonDogSkinRarity.Legendary;
        if (LegendaryMisses < LegendaryInterval - 1 || counts[selected] == 0)
        {
            int roll = UnityEngine.Random.Range(0, totalWeight);
            for (int tier = 0; tier < counts.Length; tier++)
            {
                if (counts[tier] == 0) continue;
                roll -= CaseWeights[tier];
                if (roll < 0)
                {
                    selected = tier;
                    break;
                }
            }
        }

        int index = UnityEngine.Random.Range(0, counts[selected]);
        foreach (var skin in SkinCatalog)
        {
            if ((int)skin.Rarity != selected || IsOwned(skin.Id)) continue;
            if (index-- == 0) return skin;
        }
        throw new InvalidOperationException("The selected case tier has no available skin.");
    }

    public static bool TryUnlockNextSkin(int tokenCost, out BalloonDogSkinDefinition unlockedSkin)
    {
        int opening = CasesOpened;
        return TryClaimCase(tokenCost, opening, PeekNextLockedSkin(), out unlockedSkin);
    }

    // A reveal must grant exactly the skin shown by the animation, even at the price cap.
    internal static bool TryClaimCase(int tokenCost, int opening, BalloonDogSkinDefinition reward,
        out BalloonDogSkinDefinition unlockedSkin)
    {
        unlockedSkin = FindSkin(reward.Id);
        if (opening != CasesOpened || tokenCost != CasePrice || Coins < tokenCost ||
            unlockedSkin.Id != reward.Id || IsOwned(reward.Id))
            return false;

        int misses = unlockedSkin.Rarity == BalloonDogSkinRarity.Legendary
            ? 0 : Mathf.Min(LegendaryInterval - 1, LegendaryMisses + 1);
        BalloonDogMissions.EnsureDay();
        PlayerPrefs.SetInt(CoinsKey, Coins - tokenCost);
        PlayerPrefs.SetInt(OwnedSkinPrefix + unlockedSkin.Id, 1);
        PlayerPrefs.SetString(EquippedSkinKey, unlockedSkin.Id);
        PlayerPrefs.SetInt(LegendaryMissesKey, misses);
        PlayerPrefs.SetInt(CasesOpenedKey, (int)Math.Min(int.MaxValue, (long)CasesOpened + 1));
        BalloonDogMissions.OpenCase();
        BalloonDogOnline.Save();
        Changed?.Invoke();
        return true;
    }

#if UNITY_EDITOR
    public static void UnlockAllSkinsForEditor()
    {
        EnsureInitialized();
        foreach (BalloonDogSkinDefinition skin in SkinCatalog)
        {
            PlayerPrefs.SetInt(OwnedSkinPrefix + skin.Id, 1);
        }

        BalloonDogOnline.Save();
        Changed?.Invoke();
    }
#endif

    public static bool Equip(string skinId)
    {
        EnsureInitialized();
        BalloonDogSkinDefinition skin = FindSkin(skinId);

        if (!IsOwned(skin.Id))
        {
            return false;
        }

        PlayerPrefs.SetString(EquippedSkinKey, skin.Id);
        BalloonDogOnline.Save();
        Changed?.Invoke();
        return true;
    }

    public static void AddCoins(int amount)
    {
        AddRewards(amount, 0);
    }

    public static void AddGems(int amount) => AddRewards(0, amount);

    public static void AddRewards(int coins, int gems)
    {
        EnsureInitialized();
        coins = Mathf.Max(0, coins);
        gems = Mathf.Max(0, gems);
        if (coins == 0 && gems == 0) return;
        PlayerPrefs.SetInt(CoinsKey, (int)Math.Min(int.MaxValue, (long)Coins + coins));
        PlayerPrefs.SetInt(GemsKey, (int)Math.Min(int.MaxValue, (long)Gems + gems));
        BalloonDogOnline.Save();
        Changed?.Invoke();
    }

    public static bool TrySpendCoins(int amount) => TrySpend(CoinsKey, Coins, amount);
    public static bool TrySpendGems(int amount) => TrySpend(GemsKey, Gems, amount);

    public static bool TryBuyCoins(int gemCost, int coinAmount)
    {
        if (gemCost <= 0 || coinAmount <= 0) return false;
        int gems = Gems;
        int coins = Coins;
        if (gems < gemCost || coins > int.MaxValue - coinAmount) return false;

        PlayerPrefs.SetInt(GemsKey, gems - gemCost);
        PlayerPrefs.SetInt(CoinsKey, coins + coinAmount);
        BalloonDogOnline.Save();
        Changed?.Invoke();
        return true;
    }

    private static bool TrySpend(string key, int balance, int amount)
    {
        if (amount < 0 || amount > balance) return false;
        if (amount == 0) return true;
        PlayerPrefs.SetInt(key, balance - amount);
        BalloonDogOnline.Save();
        Changed?.Invoke();
        return true;
    }

    // Convert base coin amounts once at their source; wallet APIs always use current units.
    public static int ScaleCoins(int baseCoins) =>
        (int)Math.Min(int.MaxValue, (long)Math.Max(0, baseCoins) * CoinScale);

    public static int CalculateRunCoins(double metres) => ScaleCoins(DistanceReward(metres, MetresPerCoin));
    private static int DistanceReward(double metres, double interval)
    {
        if (double.IsNaN(metres) || double.IsInfinity(metres) || metres <= 0d) return 0;
        // Apply the run multiplier before rounding, so partial base coins also count.
        return (int)Math.Min(int.MaxValue, Math.Floor(metres / interval * RunCoinMultiplier));
    }

    private static void EnsureInitialized()
    {
        bool changed = false;
        if (PlayerPrefs.GetInt(InitializedKey, 0) != 1)
        {
            PlayerPrefs.SetInt(InitializedKey, 1);
            if (!PlayerPrefs.HasKey(CoinsKey)) PlayerPrefs.SetInt(CoinsKey, 0);
            if (!PlayerPrefs.HasKey(GemsKey)) PlayerPrefs.SetInt(GemsKey, 0);
            PlayerPrefs.SetInt(OwnedSkinPrefix + "classic", 1);
            if (!PlayerPrefs.HasKey(EquippedSkinKey)) PlayerPrefs.SetString(EquippedSkinKey, "classic");
            changed = true;
        }

        // One-time collection reset requested when enabling paid case openings.
        // Future launches keep all newly earned skins and the next case price.
        if (PlayerPrefs.GetInt(CaseCollectionResetKey, 0) != 1)
        {
            foreach (BalloonDogSkinDefinition skin in SkinCatalog)
                PlayerPrefs.DeleteKey(OwnedSkinPrefix + skin.Id);
            foreach (string legacy in new[] { "mint", "sunset", "royal", "midnight", "candy" })
                PlayerPrefs.DeleteKey(OwnedSkinPrefix + legacy);
            PlayerPrefs.SetInt(OwnedSkinPrefix + "classic", 1);
            PlayerPrefs.SetString(EquippedSkinKey, "classic");
            PlayerPrefs.DeleteKey("BalloonDog.SelectedSkin.V5");
            PlayerPrefs.SetInt(CasesOpenedKey, 0);
            PlayerPrefs.DeleteKey(LegendaryMissesKey);
            PlayerPrefs.SetInt(CaseCollectionResetKey, 1);
            changed = true;
        }
        // Preserve purchasing power for existing saves; never multiply on subsequent launches.
        if (PlayerPrefs.GetInt(CoinScaleMigrationKey, 0) != 1)
        {
            PlayerPrefs.SetInt(CoinsKey, ScaleCoins(PlayerPrefs.GetInt(CoinsKey, 0)));
            PlayerPrefs.SetInt(CoinScaleMigrationKey, 1);
            changed = true;
        }
        if (changed) BalloonDogOnline.Save();
    }
}
