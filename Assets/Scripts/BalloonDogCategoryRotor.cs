using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

internal static class BalloonDogCategoryRotor
{
    public enum Variant
    {
        Legacy, Common, Uncommon, Rare, Epic, Aurora, IceCrystal, Khora, Ninetail, Arlecchino,
        Classic, Caramel, Watermelon, Rainbow, FrostTrim, OceanPearl, Sailor, Baker,
        ConstructionWorker, Gardener, EmberStripe, Firefighter, SakuraBloomDog, MidnightStars, PostalCarrier, RainyDay,
        Clown, Dino, Honey, Pirate, SmallEmerald, SmallStorm, Worker, PearlDog, Cyber, Devil, Traxex,
        EmeraldDog, StormDog, CelestialDog, Candy, Winged
    }

    private static readonly Color[] ArlecchinoColors =
    {
        new Color(.071f, .059f, .081f),
        new Color(.88f, .83f, .81f),
        new Color(.45f, .021f, .049f),
        new Color(.97f, .045f, .080f)
    };

    private static readonly Color[] NinetailColors =
    {
        new Color(.81f, .51f, .38f),
        new Color(.99f, .83f, .85f),
        new Color(.94f, .26f, .51f),
        new Color(.23f, .88f, .90f),
        new Color(.99f, .27f, .16f),
        new Color(1f, .86f, .51f),
        new Color(.47f, .19f, .116f)
    };

    private static readonly Color[] KhoraColors =
    {
        new Color(.86f, .61f, .292f),
        new Color(.32f, .104f, .49f),
        new Color(.176f, .056f, .282f),
        new Color(.66f, .36f, .82f),
        new Color(.72f, .16f, .98f)
    };

    private static readonly Color[] IceCrystalColors =
    {
        new Color(.58f, .77f, .94f),
        new Color(.85f, .94f, 1f),
        new Color(.43f, .54f, .69f),
        new Color(.16f, .72f, .98f)
    };

    private static readonly Color[] CommonColors =
    {
        new Color(.96f, .84f, .64f),
        new Color(.96f, .61f, .105f),
        new Color(.78f, .44f, .115f),
        new Color(.72f, .50f, .32f)
    };
    private static readonly Color ClassicRed = new Color(.90f, .038f, .047f);
    private static readonly Color[] ClassicColors = { ClassicRed, ClassicRed, ClassicRed, ClassicRed };
    private static readonly Color CaramelGold = new Color(.855f, .455f, .075f);
    private static readonly Color CaramelBrown = new Color(.205f, .075f, .035f);
    private static readonly Color[] CaramelColors = { CaramelGold, CaramelGold, CaramelBrown, CaramelBrown };
    private static readonly Color[] RainbowColors =
    {
        new Color(.42f, .16f, .82f),
        new Color(.018f, .24f, .78f),
        new Color(.01f, .60f, .94f),
        new Color(.12f, .84f, .02f),
        new Color(1f, .72f, .012f),
        new Color(1f, .30f, .015f),
        new Color(.98f, .02f, .025f)
    };
    private static readonly Color FrostWhite = new Color(.92f, .95f, 1f);
    private static readonly Color[] FrostTrimColors =
    {
        new Color(.42f, .62f, .80f), FrostWhite, FrostWhite, new Color(.49f, .72f, .86f), FrostWhite
    };
    private static readonly Color OceanTeal = new Color(.026f, .34f, .36f);
    private static readonly Color[] OceanPearlColors =
    {
        OceanTeal, OceanTeal, new Color(.87f, .84f, .67f), new Color(.015f, .22f, .24f), new Color(.95f, .90f, .76f)
    };
    private static readonly Color SailorNavy = new Color(.026f, .084f, .23f);
    private static readonly Color SailorIvory = new Color(.90f, .86f, .75f);
    private static readonly Color[] SailorColors =
    {
        SailorNavy, new Color(.65f, .006f, .012f), SailorIvory, SailorIvory, SailorNavy
    };
    private static readonly Color BakerIvory = new Color(.92f, .88f, .79f);
    private static readonly Color[] BakerColors =
    {
        BakerIvory, new Color(.86f, .27f, .25f), new Color(.88f, .64f, .32f), BakerIvory, new Color(.65f, .007f, .012f)
    };
    private static readonly Color WatermelonRind = new Color(.27f, .49f, .092f);
    private static readonly Color[] WatermelonColors =
    {
        new Color(.90f, .145f, .19f),
        new Color(.96f, .88f, .63f),
        WatermelonRind,
        WatermelonRind,
        new Color(.155f, .074f, .061f)
    };
    private static readonly Color[] UncommonColors =
    {
        new Color(.32f, .76f, .53f),
        new Color(.055f, .225f, .18f),
        new Color(.085f, .12f, .27f),
        new Color(.89f, .64f, .26f)
    };
    private static readonly Color Charcoal = new Color(.047f, .050f, .054f);
    private static readonly Color Steel = new Color(.65f, .69f, .73f);
    private static readonly Color ConstructionYellow = new Color(.95f, .63f, .003f);
    private static readonly Color[] ConstructionWorkerColors =
    {
        ConstructionYellow, Charcoal, ConstructionYellow, new Color(.95f, .30f, .025f), Charcoal, Steel
    };
    private static readonly Color GardenerGreen = new Color(.36f, .61f, .055f);
    private static readonly Color[] GardenerColors =
    {
        GardenerGreen, new Color(.11f, .25f, .025f), GardenerGreen,
        new Color(.75f, .62f, .38f), new Color(.16f, .12f, .074f), new Color(.27f, .129f, .056f)
    };
    private static readonly Color[] EmberStripeColors =
    {
        new Color(.34f, .026f, .056f), new Color(.96f, .25f, .018f),
        Charcoal, Charcoal, Charcoal, new Color(.50f, .046f, .074f)
    };
    private static readonly Color[] FirefighterColors =
    {
        new Color(.76f, .021f, .025f), new Color(.95f, .65f, .005f),
        Charcoal, new Color(.72f, .015f, .017f), Charcoal, Steel
    };
    private static readonly Color SakuraWhite = new Color(.88f, .77f, .73f);
    private static readonly Color SakuraPink = new Color(.90f, .35f, .43f);
    private static readonly Color[] SakuraBloomDogColors =
    {
        SakuraWhite, SakuraPink, SakuraPink, new Color(.55f, .25f, .17f),
        SakuraWhite, new Color(.98f, .57f, .60f), SakuraWhite
    };
    private static readonly Color MidnightNavy = new Color(.029f, .055f, .17f);
    private static readonly Color MidnightGold = new Color(.72f, .48f, .18f);
    private static readonly Color[] MidnightStarsColors =
    {
        MidnightNavy, MidnightGold, MidnightGold, MidnightNavy,
        new Color(.014f, .028f, .094f), MidnightGold, new Color(.043f, .079f, .22f)
    };
    private static readonly Color PostalBlue = new Color(.022f, .233f, .74f);
    private static readonly Color PostalIvory = new Color(.94f, .90f, .77f);
    private static readonly Color PostalLeather = new Color(.34f, .12f, .028f);
    private static readonly Color[] PostalCarrierColors =
    {
        PostalBlue, PostalIvory, PostalLeather, PostalLeather,
        new Color(.013f, .065f, .284f), PostalIvory, PostalBlue
    };
    private static readonly Color RainYellow = new Color(.95f, .63f, .002f);
    private static readonly Color[] RainyDayColors =
    {
        new Color(.023f, .40f, .79f), RainYellow, RainYellow, RainYellow,
        new Color(.019f, .116f, .35f), new Color(.26f, .66f, .94f), new Color(1f, .71f, .03f)
    };
    private static readonly Color[] RareColors =
    {
        new Color(.54f, .22f, .78f),
        new Color(.96f, .87f, .76f),
        new Color(.12f, .075f, .22f),
        new Color(.73f, .47f, .94f)
    };
    private static readonly Color CarnivalCyan = new Color(.015f, .55f, .73f);
    private static readonly Color CarnivalCream = new Color(.90f, .82f, .66f);
    private static readonly Color CarnivalRed = new Color(.88f, .025f, .03f);
    private static readonly Color CarnivalYellow = new Color(.96f, .66f, .018f);
    private static readonly Color[] ClownColors =
    {
        CarnivalCyan, CarnivalCream, CarnivalRed, CarnivalYellow,
        CarnivalRed, CarnivalCyan, CarnivalCream, CarnivalYellow
    };
    private static readonly Color DinoLime = new Color(.42f, .84f, .045f);
    private static readonly Color DinoForest = new Color(.055f, .21f, .015f);
    private static readonly Color[] DinoColors =
    {
        DinoLime, DinoForest, new Color(.95f, .36f, .05f), DinoLime,
        DinoForest, DinoForest, DinoForest, DinoLime
    };
    private static readonly Color HoneyYellow = new Color(.98f, .64f, .035f);
    private static readonly Color HoneyGold = new Color(.92f, .45f, .025f);
    private static readonly Color HoneyCharcoal = new Color(.028f, .031f, .036f);
    private static readonly Color[] HoneyColors =
    {
        HoneyYellow, HoneyCharcoal, HoneyGold, new Color(.97f, .85f, .58f),
        HoneyCharcoal, new Color(.64f, .35f, .092f), HoneyGold, HoneyYellow
    };
    private static readonly Color PirateNavy = new Color(.045f, .105f, .21f);
    private static readonly Color PirateLeather = new Color(.18f, .073f, .034f);
    private static readonly Color[] PirateColors =
    {
        PirateNavy, new Color(.58f, .081f, .074f), PirateNavy, new Color(.93f, .76f, .48f),
        PirateLeather, new Color(.88f, .58f, .18f), PirateLeather, PirateLeather
    };
    private static readonly Color SmallEmeraldGreen = new Color(.022f, .177f, .111f);
    private static readonly Color SmallEmeraldGold = new Color(.86f, .56f, .16f);
    private static readonly Color[] SmallEmeraldColors =
    {
        SmallEmeraldGreen, SmallEmeraldGold, new Color(.015f, .43f, .18f), new Color(.90f, .80f, .55f),
        SmallEmeraldGreen, SmallEmeraldGold, SmallEmeraldGreen, SmallEmeraldGreen
    };
    private static readonly Color SmallStormBlue = new Color(.023f, .095f, .65f);
    private static readonly Color SmallStormWhite = new Color(.85f, .91f, .98f);
    private static readonly Color[] SmallStormColors =
    {
        SmallStormBlue, SmallStormWhite, SmallStormWhite, SmallStormBlue,
        SmallStormBlue, new Color(.02f, .72f, .95f), SmallStormBlue, SmallStormBlue
    };
    private static readonly Color WorkerYellow = new Color(1f, .66f, .005f);
    private static readonly Color WorkerOrange = new Color(1f, .26f, .015f);
    private static readonly Color WorkerRubber = new Color(.055f, .057f, .065f);
    private static readonly Color[] WorkerColors =
    {
        WorkerYellow, new Color(.85f, .87f, .88f), WorkerRubber, WorkerYellow,
        WorkerOrange, new Color(1f, .40f, .04f), WorkerOrange, WorkerRubber
    };
    private static readonly Color PearlTeal = new Color(.014f, .19f, .25f);
    private static readonly Color[] PearlDogColors =
    {
        PearlTeal, new Color(.66f, .48f, .21f), new Color(.92f, .88f, .78f), PearlTeal,
        PearlTeal, new Color(.25f, .68f, .70f), PearlTeal, new Color(.012f, .124f, .170f)
    };
    private static readonly Color[] EpicColors =
    {
        new Color(.24f, .084f, .35f),
        new Color(.12f, .75f, .79f),
        new Color(.225f, .128f, .51f),
        new Color(.66f, .31f, .82f),
        new Color(.105f, .065f, .174f)
    };
    private static readonly Color CyberCyan = new Color(.012f, .76f, .88f);
    private static readonly Color[] CyberColors =
    {
        new Color(.072f, .078f, .111f), new Color(.31f, .10f, .65f), CyberCyan, new Color(.91f, .025f, .57f),
        new Color(.24f, .081f, .54f), CyberCyan, new Color(.040f, .041f, .059f)
    };
    private static readonly Color[] DevilColors =
    {
        new Color(.48f, .032f, .044f), new Color(.061f, .055f, .072f), new Color(.94f, .19f, .045f),
        new Color(.65f, .049f, .065f), new Color(.067f, .057f, .076f), new Color(.59f, .042f, .059f),
        new Color(.041f, .033f, .046f)
    };
    private static readonly Color[] TraxexColors =
    {
        new Color(.082f, .148f, .283f), new Color(.52f, .61f, .75f), new Color(.030f, .63f, .91f),
        new Color(.17f, .76f, .94f), new Color(.044f, .11f, .27f), new Color(.59f, .67f, .79f),
        new Color(.054f, .060f, .084f)
    };
    private static readonly Color EmeraldDogJade = new Color(.017f, .16f, .105f);
    private static readonly Color EmeraldDogIvory = new Color(.90f, .80f, .55f);
    private static readonly Color[] EmeraldDogColors =
    {
        EmeraldDogJade, new Color(.86f, .56f, .16f), EmeraldDogIvory, new Color(.015f, .37f, .145f),
        EmeraldDogJade, EmeraldDogIvory, new Color(.55f, .31f, .087f)
    };
    private static readonly Color StormDogCobalt = new Color(.023f, .095f, .66f);
    private static readonly Color StormDogSilver = new Color(.58f, .67f, .79f);
    private static readonly Color[] StormDogColors =
    {
        StormDogCobalt, StormDogSilver, new Color(.02f, .69f, .91f), new Color(.08f, .48f, .71f),
        StormDogCobalt, StormDogSilver, new Color(.26f, .33f, .41f)
    };
    private static readonly Color CelestialViolet = new Color(.27f, .09f, .39f);
    private static readonly Color CelestialGold = new Color(.86f, .56f, .16f);
    private static readonly Color[] CelestialDogColors =
    {
        CelestialViolet, CelestialGold, new Color(.96f, .70f, .27f), new Color(.47f, .19f, .62f),
        CelestialViolet, CelestialGold, new Color(.57f, .32f, .097f)
    };
    private static readonly Color CandyCream = new Color(.93f, .85f, .72f);
    private static readonly Color[] CandyColors =
    {
        new Color(.86f, .065f, .32f), new Color(.26f, .106f, .074f), CandyCream, new Color(.26f, .74f, .55f),
        new Color(.49f, .26f, .73f), CandyCream, new Color(.54f, .28f, .11f)
    };
    private static readonly Color[] AuroraColors =
    {
        new Color(.82f, .91f, 1f),
        new Color(.55f, .73f, .91f),
        new Color(.57f, .68f, .80f),
        new Color(.32f, .88f, .98f)
    };

    private sealed class Part
    {
        public Mesh Mesh;
        public Material[] Materials;
        public Material BaseMaterial;
        public Mesh ShadowMesh;
        public Material ShadowMaterial;
        public float Radius;
    }

    internal readonly struct MountGeometry
    {
        public readonly Material Material;
        public readonly float Bottom;
        public readonly float BladeBottom;
        public readonly float Radius;

        public MountGeometry(Material material, float bottom, float bladeBottom, float radius)
        {
            Material = material;
            Bottom = bottom;
            BladeBottom = bladeBottom;
            Radius = radius;
        }
    }

    private sealed class Model
    {
        public Part Rotor;
        public Part Mount;
        public Part CounterRotor;
        public Part Lantern;
        public Material MetallicMaterial;
    }

    private static Model common;
    private static Model classic;
    private static Model caramel;
    private static Model watermelon;
    private static Model rainbow;
    private static Model frostTrim;
    private static Model oceanPearl;
    private static Model sailor;
    private static Model baker;
    private static Model uncommon;
    private static Model constructionWorker;
    private static Model gardener;
    private static Model emberStripe;
    private static Model firefighter;
    private static Model sakuraBloomDog;
    private static Model midnightStars;
    private static Model postalCarrier;
    private static Model rainyDay;
    private static Model rare;
    private static Model clown;
    private static Model dino;
    private static Model honey;
    private static Model pirate;
    private static Model smallEmerald;
    private static Model smallStorm;
    private static Model worker;
    private static Model pearlDog;
    private static Model epic;
    private static Model cyber;
    private static Model devil;
    private static Model traxex;
    private static Model emeraldDog;
    private static Model stormDog;
    private static Model celestialDog;
    private static Model candy;
    private static Model aurora;
    private static Model iceCrystal;
    private static Model khora;
    private static Model ninetail;
    private static Model arlecchino;
    private static Mesh auroraHaloMesh;
    private static Mesh iceCrystalHaloMesh;
    private static Material auroraHaloMaterial;
    private static Mesh khoraHaloMesh;
    private static Material khoraHaloMaterial;

    public static Variant ResolveVariant(string skinId)
    {
        // Use the approved skin groups independently of the in-game economy catalog.
        return skinId switch
        {
            "classic" => Variant.Classic,
            "skin_caramel" => Variant.Caramel,
            "skin_watermelon" => Variant.Watermelon,
            "skin_rainbow" => Variant.Rainbow,
            "skin_Baker_Rigged" => Variant.Baker,
            "skin_FrostTrim_Rigged" => Variant.FrostTrim,
            "skin_OceanPearl_Rigged" => Variant.OceanPearl,
            "skin_Sailor_Rigged" => Variant.Sailor,
            "skin_ConstructionWorker_Rigged" => Variant.ConstructionWorker,
            "skin_Gardener_Rigged" => Variant.Gardener,
            "skin_EmberStripe_Rigged" => Variant.EmberStripe,
            "skin_Firefighter_Rigged" => Variant.Firefighter,
            "skin_SakuraBloomDog_Rigged" => Variant.SakuraBloomDog,
            "skin_MidnightStars_Rigged" => Variant.MidnightStars,
            "skin_PostalCarrier_Rigged" => Variant.PostalCarrier,
            "skin_RainyDay_Rigged" => Variant.RainyDay,
            "skin_clown" => Variant.Clown,
            "skin_dino" => Variant.Dino,
            "skin_honey" => Variant.Honey,
            "skin_pirate" => Variant.Pirate,
            "skin_emeraldsmall_Rigged" => Variant.SmallEmerald,
            "skin_smallstorm_Rigged" => Variant.SmallStorm,
            "skin_worker" => Variant.Worker,
            "skin_PearlDog_Rigged" => Variant.PearlDog,
            "skin_cyber" => Variant.Cyber,
            "skin_devil" => Variant.Devil,
            "skin_traxex" => Variant.Traxex,
            "skin_ObsidianPhoenix_Rigged" => Variant.Winged,
            "skin_EmeraldDog_Rigged" => Variant.EmeraldDog,
            "skin_StormDog_Rigged" => Variant.StormDog,
            "skin_CelestialDog_Rigged" => Variant.CelestialDog,
            "skin_candy" => Variant.Candy,
            "skin_aurora" => Variant.Aurora,
            "skin_archleenio" => Variant.Arlecchino,
            "skin_icecrystall" => Variant.IceCrystal,
            "skin_khora" => Variant.Khora,
            "skin_N\u0130NETA\u0130L" => Variant.Ninetail,
            _ => Variant.Legacy
        };
    }

    public static Transform Create(Transform parent, Variant variant, out Transform counterRotor, out MountGeometry mount)
    {
        counterRotor = null;
        mount = default;
        Model model = variant switch
        {
            Variant.Common => common ??= LoadParts("BalloonDogCommonRotor", "Common", CommonColors),
            Variant.Classic => classic ??= LoadParts("BalloonDogCommonPaddleRotor", "Classic", ClassicColors),
            Variant.Caramel => caramel ??= LoadParts("BalloonDogCommonPaddleRotor", "Caramel", CaramelColors),
            Variant.Watermelon => watermelon ??= LoadParts("BalloonDogWatermelonRotor", "Watermelon", WatermelonColors),
            Variant.Rainbow => rainbow ??= LoadParts("BalloonDogRainbowRotor", "Rainbow", RainbowColors),
            Variant.FrostTrim => frostTrim ??= LoadParts("BalloonDogFrostTrimRotor", "Frost Trim", FrostTrimColors, .51f),
            Variant.OceanPearl => oceanPearl ??= LoadParts("BalloonDogOceanPearlRotor", "Ocean Pearl", OceanPearlColors),
            Variant.Sailor => sailor ??= LoadParts("BalloonDogSailorRotor", "Sailor", SailorColors),
            Variant.Baker => baker ??= LoadParts("BalloonDogBakerRotor", "Baker", BakerColors, .53f),
            Variant.Uncommon => uncommon ??= LoadParts("BalloonDogUncommonRotor", "Uncommon", UncommonColors),
            Variant.ConstructionWorker => constructionWorker ??= LoadParts("BalloonDogConstructionWorkerRotor",
                "Construction Worker", ConstructionWorkerColors, .50f, metallicSlot: 5),
            Variant.Gardener => gardener ??= LoadParts("BalloonDogGardenerRotor", "Gardener", GardenerColors, .45f),
            Variant.EmberStripe => emberStripe ??= LoadParts("BalloonDogEmberStripeRotor", "Ember Stripe", EmberStripeColors, .51f),
            Variant.Firefighter => firefighter ??= LoadParts("BalloonDogFirefighterRotor",
                "Firefighter", FirefighterColors, .56f, metallicSlot: 5),
            Variant.SakuraBloomDog => sakuraBloomDog ??= LoadParts("BalloonDogSakuraBloomDogRotor",
                "Sakura Bloom Dog", SakuraBloomDogColors, .53f, metallicSlot: 3),
            Variant.MidnightStars => midnightStars ??= LoadParts("BalloonDogMidnightStarsRotor",
                "Midnight Stars", MidnightStarsColors, .57f, metallicSlot: 5),
            Variant.PostalCarrier => postalCarrier ??= LoadParts("BalloonDogPostalCarrierRotor",
                "Postal Carrier", PostalCarrierColors, .51f),
            Variant.RainyDay => rainyDay ??= LoadParts("BalloonDogRainyDayRotor", "Rainy Day", RainyDayColors, .61f),
            Variant.Rare => rare ??= LoadParts("BalloonDogRareRotor", "Rare", RareColors),
            Variant.Clown => clown ??= LoadParts("BalloonDogClownRotor", "Clown", ClownColors, .61f),
            Variant.Dino => dino ??= LoadParts("BalloonDogDinoRotor", "Dino", DinoColors, .48f),
            Variant.Honey => honey ??= LoadParts("BalloonDogHoneyRotor", "Honey", HoneyColors, .59f),
            Variant.Pirate => pirate ??= LoadParts("BalloonDogPirateRotor", "Pirate", PirateColors, .50f, metallicSlot: 5),
            Variant.SmallEmerald => smallEmerald ??= LoadParts("BalloonDogSmallEmeraldRotor",
                "Small Emerald", SmallEmeraldColors, .61f, metallicSlot: 1),
            Variant.SmallStorm => smallStorm ??= LoadParts("BalloonDogSmallStormRotor", "Small Storm", SmallStormColors, .56f),
            Variant.Worker => worker ??= LoadParts("BalloonDogWorkerRotor", "Worker", WorkerColors, .51f),
            Variant.PearlDog => pearlDog ??= LoadParts("BalloonDogPearlDogRotor", "Pearl Dog", PearlDogColors, .62f, metallicSlot: 1),
            Variant.Epic => epic ??= LoadParts("BalloonDogEpicRotor", "Epic", EpicColors, .32f),
            Variant.Cyber => cyber ??= LoadParts("BalloonDogCyberRotor", "Cyber", CyberColors, .40f),
            Variant.Devil => devil ??= LoadParts("BalloonDogDevilRotor", "Devil", DevilColors, .39f),
            Variant.Traxex => traxex ??= LoadParts("BalloonDogTraxexRotor", "Traxex", TraxexColors, .46f, metallicSlot: 1),
            Variant.EmeraldDog => emeraldDog ??= LoadParts("BalloonDogEmeraldDogRotor",
                "Emerald Dog", EmeraldDogColors, .53f, metallicSlot: 1),
            Variant.StormDog => stormDog ??= LoadParts("BalloonDogStormDogRotor", "Storm Dog", StormDogColors, .49f, metallicSlot: 1),
            Variant.CelestialDog => celestialDog ??= LoadParts("BalloonDogCelestialDogRotor",
                "Celestial Dog", CelestialDogColors, .57f, metallicSlot: 1),
            Variant.Candy => candy ??= LoadParts("BalloonDogCandyRotor", "Candy", CandyColors, .59f),
            Variant.Aurora => aurora ??= LoadParts("BalloonDogAuroraRotor", "Aurora", AuroraColors,
                .56f, shimmerSlot: 3),
            Variant.Arlecchino => arlecchino ??= LoadParts("BalloonDogArlecchinoRotor", "Arlecchino",
                ArlecchinoColors, .53f, shimmerSlot: 3, shimmerResource: "BalloonDogArlecchinoShimmer", metallicSlot: 0),
            Variant.IceCrystal => iceCrystal ??= LoadParts("BalloonDogIceCrystalRotor", "Ice Crystal",
                IceCrystalColors, .44f, shimmerSlot: 3, shimmerResource: "BalloonDogIceCrystalShimmer"),
            Variant.Khora => khora ??= LoadParts("BalloonDogKhoraRotor", "Khora",
                KhoraColors, .53f, shimmerSlot: 4, shimmerResource: "BalloonDogKhoraShimmer", metallicSlot: 0),
            Variant.Ninetail => ninetail ??= LoadParts("BalloonDogNinetailRotor", "Ninetail",
                NinetailColors, .61f, metallicSlot: 0, hasLantern: true,
                materialOverride: CreateNinetailMaterial),
            _ => null
        };
        if (model == null)
        {
            return null;
        }

        CreatePart(variant + " Rotor Mount", model.Mount, parent);
        float bladeBottom = model.Rotor.Mesh.bounds.min.y;
        float radius = model.Rotor.Radius;
        if (model.CounterRotor != null)
        {
            counterRotor = CreatePart(variant + " Counter Rotor", model.CounterRotor, parent);
            bladeBottom = Mathf.Min(bladeBottom, model.CounterRotor.Mesh.bounds.min.y);
            radius = Mathf.Max(radius, model.CounterRotor.Radius);
        }
        if (model.Lantern != null)
        {
            bladeBottom = Mathf.Min(bladeBottom, .602f + model.Lantern.Mesh.bounds.min.y);
        }
        mount = new MountGeometry(model.Mount.BaseMaterial, model.Mount.Mesh.bounds.min.y, bladeBottom, radius);
        Transform rotor = CreatePart(variant + " Spinning Rotor", model.Rotor, parent);
        if (variant == Variant.Aurora || variant == Variant.Khora || variant == Variant.IceCrystal)
        {
            CreateHalo(rotor, variant);
        }
        if (variant == Variant.Aurora || variant == Variant.Arlecchino)
        {
            BalloonDogLegendaryRotorRibbons.Attach(rotor, variant == Variant.Aurora);
        }
        if (variant == Variant.IceCrystal)
        {
            BalloonDogIceCrystalSnow.Create(parent);
        }
        if (variant == Variant.Khora)
        {
            BalloonDogKhoraChains.Attach(rotor, model.MetallicMaterial);
        }
        if (variant == Variant.Ninetail && model.Lantern != null)
        {
            Transform[] lanterns = new Transform[3];
            for (int index = 0; index < lanterns.Length; index++)
            {
                lanterns[index] = CreatePart("Ninetail Sakura Lantern", model.Lantern, rotor);
            }
            BalloonDogNinetailLanterns.Attach(rotor, lanterns);
        }
        return rotor;
    }

    private static Material CreateNinetailMaterial(int slot)
    {
        if (slot < 2 || slot > 5)
        {
            return null;
        }

        Shader shader = Resources.Load<Shader>("BalloonDogNinetailGlow");
        if (shader == null || !shader.isSupported)
        {
            return null;
        }

        Material material = new Material(shader) { name = "Ninetail Glow " + slot };
        material.SetColor("_Tint", NinetailColors[slot]);
        material.SetFloat("_Mode", slot - 2);
        return material;
    }

    private static void CreateHalo(Transform parent, Variant variant)
    {
        bool isKhora = variant == Variant.Khora;
        ref Material material = ref (isKhora ? ref khoraHaloMaterial : ref auroraHaloMaterial);
        if (material == null)
        {
            Shader shader = Resources.Load<Shader>(isKhora ? "BalloonDogKhoraHalo" : "BalloonDogAuroraHalo");
            if (shader == null || !shader.isSupported)
            {
                return;
            }

            material = new Material(shader) { name = isKhora ? "Khora Halo" : "Aurora Halo" };
        }

        Mesh mesh = variant switch
        {
            Variant.Khora => khoraHaloMesh ??= BuildHaloBillboards(true),
            Variant.IceCrystal => iceCrystalHaloMesh ??= BalloonDogIceCrystalSnow.BuildHaloMesh(),
            _ => auroraHaloMesh ??= BuildHaloBillboards(false)
        };

        GameObject halo = new GameObject("Crystal and Tip Halos", typeof(MeshFilter), typeof(MeshRenderer));
        halo.layer = parent.gameObject.layer;
        halo.transform.SetParent(parent, false);
        halo.GetComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = halo.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    private static Mesh BuildHaloBillboards(bool isKhora)
    {
        int count = isKhora ? 7 : 5;
        Vector3[] centers = new Vector3[count * 4];
        Vector2[] corners = new Vector2[centers.Length];
        Vector2[] settings = new Vector2[centers.Length];
        int[] indices = new int[count * 6];
        Vector2[] square = { new Vector2(-1f, -1f), new Vector2(1f, -1f),
            new Vector2(1f, 1f), new Vector2(-1f, 1f) };

        for (int mark = 0; mark < count; mark++)
        {
            Vector3 center = new Vector3(0f, .645f, 0f);
            float radius = .24f;
            if (isKhora && mark > 0)
            {
                bool tip = mark >= 4;
                int blade = (mark - 1) % 3;
                Quaternion angle = Quaternion.Euler(0f, 72f + 120f * blade, 0f);
                center = angle * (tip ? new Vector3(.457f, .574f, 1.758f) : new Vector3(-.005f, .595f, .478f));
                radius = tip ? .132f : .15f;
            }
            else if (isKhora)
            {
                center = new Vector3(0f, .849f, 0f);
                radius = .30f;
            }
            else if (mark > 0)
            {
                int blade = mark - 1;
                bool longBlade = blade % 2 == 0;
                Quaternion angle = Quaternion.Euler(0f, 45f + 90f * blade, 0f);
                center = angle * new Vector3(longBlade ? .30f : .25f, .575f, longBlade ? 1.40f : .966f);
                radius = .135f;
            }

            int first = mark * 4;
            for (int corner = 0; corner < 4; corner++)
            {
                centers[first + corner] = center;
                corners[first + corner] = square[corner];
                settings[first + corner] = new Vector2(radius, mark);
            }

            int face = mark * 6;
            indices[face] = first;
            indices[face + 1] = first + 1;
            indices[face + 2] = first + 2;
            indices[face + 3] = first;
            indices[face + 4] = first + 2;
            indices[face + 5] = first + 3;
        }

        Mesh mesh = new Mesh
        {
            name = isKhora ? "Khora Halo Billboards" : "Aurora Halo Billboards",
            vertices = centers,
            uv = corners,
            uv2 = settings,
            triangles = indices,
            bounds = new Bounds(new Vector3(0f, .65f, 0f),
                isKhora ? new Vector3(4.2f, 1.1f, 4.2f) : new Vector3(3.6f, .8f, 3.6f))
        };
        mesh.UploadMeshData(true);
        return mesh;
    }

    private static Model LoadParts(string resourceName, string label, Color[] colors,
        float smoothness = .68f, int shimmerSlot = -1, string shimmerResource = "BalloonDogAuroraShimmer",
        int metallicSlot = -1, bool hasLantern = false, System.Func<int, Material> materialOverride = null)
    {
        TextAsset model = Resources.Load<TextAsset>(resourceName);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (model == null || shader == null)
        {
            return null;
        }

        Shader shimmerShader = shimmerSlot >= 0 ? Resources.Load<Shader>(shimmerResource) : null;
        Material[] materials = new Material[colors.Length];
        for (int index = 0; index < materials.Length; index++)
        {
            Material custom = materialOverride?.Invoke(index);
            if (custom != null)
            {
                materials[index] = custom;
                continue;
            }

            if (index == shimmerSlot && shimmerShader != null && shimmerShader.isSupported)
            {
                materials[index] = new Material(shimmerShader) { name = label + " Rotor Shimmer" };
                continue;
            }

            Material material = new Material(shader)
            {
                name = label + " Rotor Material " + index,
                color = colors[index]
            };
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (index == metallicSlot && material.HasProperty("_Metallic")) material.SetFloat("_Metallic", .42f);
            materials[index] = material;
        }

        using (BinaryReader source = new BinaryReader(new MemoryStream(model.bytes)))
        {
            Model result = new Model
            {
                Rotor = ReadPart(source, label + " Rotor", materials, castShadow: true),
                Mount = ReadPart(source, label + " Mount", materials, castShadow: true),
                MetallicMaterial = metallicSlot >= 0 ? materials[metallicSlot] : null
            };
            if (source.BaseStream.Position < source.BaseStream.Length)
            {
                Part extra = ReadPart(source, label + (hasLantern ? " Lantern" : " Counter Rotor"),
                    materials, castShadow: !hasLantern);
                if (hasLantern)
                {
                    result.Lantern = extra;
                }
                else
                {
                    result.CounterRotor = extra;
                }
            }
            return result;
        }
    }

    private static Part ReadPart(BinaryReader source, string meshName, Material[] materials,
        bool castShadow = false)
    {
        int vertexCount = source.ReadUInt16();
        int subMeshCount = source.ReadUInt16();
        Vector3[] positions = new Vector3[vertexCount];
        Vector3[] normals = new Vector3[vertexCount];
        float radiusSquared = 0f;
        for (int index = 0; index < vertexCount; index++)
        {
            positions[index] = ReadVector(source);
            normals[index] = ReadVector(source);
            Vector3 vertex = positions[index];
            radiusSquared = Mathf.Max(radiusSquared, vertex.x * vertex.x + vertex.z * vertex.z);
        }
        Mesh mesh = new Mesh
        {
            name = meshName,
            vertices = positions,
            normals = normals,
            subMeshCount = subMeshCount
        };

        Material[] partMaterials = new Material[subMeshCount];
        Material baseMaterial = null;
        List<int> shadowTriangles = castShadow ? new List<int>() : null;
        float lowest = float.PositiveInfinity;
        for (int subMesh = 0; subMesh < subMeshCount; subMesh++)
        {
            partMaterials[subMesh] = materials[source.ReadUInt16()];
            int indexCount = source.ReadUInt16();
            int[] indices = new int[indexCount];
            for (int index = 0; index < indexCount; index++)
            {
                indices[index] = source.ReadUInt16();
                if (positions[indices[index]].y < lowest)
                {
                    lowest = positions[indices[index]].y;
                    baseMaterial = partMaterials[subMesh];
                }
            }
            mesh.SetTriangles(indices, subMesh, false);
            shadowTriangles?.AddRange(indices);
        }
        mesh.RecalculateBounds();
        mesh.UploadMeshData(true);

        Mesh shadowMesh = null;
        if (shadowTriangles != null)
        {
            // A single opaque shadow pass includes the geometry using glow materials.
            shadowMesh = new Mesh { name = meshName + " Shadow", vertices = positions, normals = normals, subMeshCount = 1 };
            shadowMesh.SetTriangles(shadowTriangles, 0);
            shadowMesh.UploadMeshData(true);
        }
        return new Part
        {
            Mesh = mesh,
            Materials = partMaterials,
            BaseMaterial = baseMaterial,
            ShadowMesh = shadowMesh,
            ShadowMaterial = castShadow ? materials[0] : null,
            Radius = Mathf.Sqrt(radiusSquared)
        };
    }

    private static Vector3 ReadVector(BinaryReader source)
    {
        return new Vector3(source.ReadSingle(), source.ReadSingle(), source.ReadSingle());
    }

    private static Transform CreatePart(string name, Part part, Transform parent)
    {
        GameObject instance = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        instance.layer = parent.gameObject.layer;
        instance.transform.SetParent(parent, false);
        instance.GetComponent<MeshFilter>().sharedMesh = part.Mesh;
        MeshRenderer renderer = instance.GetComponent<MeshRenderer>();
        renderer.sharedMaterials = part.Materials;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        if (part.ShadowMesh != null)
        {
            GameObject shadow = new GameObject("Rotor Shadow", typeof(MeshFilter), typeof(MeshRenderer));
            shadow.layer = instance.layer;
            shadow.transform.SetParent(instance.transform, false);
            shadow.GetComponent<MeshFilter>().sharedMesh = part.ShadowMesh;
            MeshRenderer shadowRenderer = shadow.GetComponent<MeshRenderer>();
            shadowRenderer.sharedMaterial = part.ShadowMaterial;
            shadowRenderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            shadowRenderer.receiveShadows = false;
        }
        return instance.transform;
    }
}
