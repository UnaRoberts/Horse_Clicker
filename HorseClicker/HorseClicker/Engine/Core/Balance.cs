namespace HorseClicker
{
    public enum HorseType { Earth, Unicorn, Pegasus } // different types of horses
    public enum HorseSize { Small, Medium, Large }    // different sizes of horses

    /// <summary>
    /// EVERY tuning number in the game lives here so the designers can balance
    /// the game without digging through code. Numbers marked (GDD) come straight
    /// from the Game Design Document.
    /// </summary>
    public static class Balance
    {
        // ---------------------------------------------------------------- start
        public const long StartingMoney = 60;   // enough to buy your first Earth horse (GDD: "you buy your first horse")
        public const double StartingHay = 10;

        // ---------------------------------------------------------------- horses
        public static int HorsePrice(HorseType t) => t switch
        {
            HorseType.Earth => 50,
            HorseType.Unicorn => 250,
            HorseType.Pegasus => 600,
            _ => 50,
        };

        // Selling a living horse back gives you this fraction of its price
        public const float SellBackFraction = 0.5f;

        // (GDD 3.1) Battle health per type & size
        public static int Health(HorseType t, HorseSize s) => (t, s) switch
        {
            (HorseType.Earth, HorseSize.Small) => 2,
            (HorseType.Earth, HorseSize.Medium) => 3,
            (HorseType.Earth, HorseSize.Large) => 5,
            (HorseType.Unicorn, HorseSize.Small) => 2,
            (HorseType.Unicorn, HorseSize.Medium) => 4,
            (HorseType.Unicorn, HorseSize.Large) => 5,
            (HorseType.Pegasus, HorseSize.Small) => 3,
            (HorseType.Pegasus, HorseSize.Medium) => 5,
            (HorseType.Pegasus, HorseSize.Large) => 6,
            _ => 1,
        };

        // (GDD 3.1) Battle power per type & size
        public static int Power(HorseType t, HorseSize s) => (t, s) switch
        {
            (HorseType.Earth, HorseSize.Small) => 1,
            (HorseType.Earth, HorseSize.Medium) => 2,
            (HorseType.Earth, HorseSize.Large) => 3,
            (HorseType.Unicorn, HorseSize.Small) => 2,
            (HorseType.Unicorn, HorseSize.Medium) => 3,
            (HorseType.Unicorn, HorseSize.Large) => 3,
            (HorseType.Pegasus, HorseSize.Small) => 1,
            (HorseType.Pegasus, HorseSize.Medium) => 2,
            (HorseType.Pegasus, HorseSize.Large) => 3,
            _ => 1,
        };

        // (GDD 2.2) Feeding cooldown in seconds per size
        public static float FeedCooldown(HorseSize s) => s switch
        {
            HorseSize.Small => 15f,
            HorseSize.Medium => 10f,
            HorseSize.Large => 5f,
            _ => 15f,
        };

        // Every hay a horse eats gives +1 Fitness. Fitness makes it grow and run faster.
        public const int FitnessForMedium = 5;
        public const int FitnessForLarge = 15;
        public const int MaxFitness = 40;

        // Race top speed in mph. Whiteboard: real gallop is 25 to 30 mph.
        public static float BaseSpeedMph(HorseSize s) => s switch
        {
            HorseSize.Small => 20f,
            HorseSize.Medium => 24f,
            HorseSize.Large => 28f,
            _ => 20f,
        };
        public static float TypeSpeedBonusMph(HorseType t) => t switch
        {
            HorseType.Earth => 0f,
            HorseType.Unicorn => 1f,
            HorseType.Pegasus => 2.5f, // wings help
            _ => 0f,
        };
        public const float MphPerFitness = 0.1f; // 40 fitness = +4 mph

        // Size on screen (width in pixels) in the pen and in battle
        public static float SpriteWidth(HorseSize s) => s switch
        {
            HorseSize.Small => 85f,
            HorseSize.Medium => 110f,
            HorseSize.Large => 140f,
            _ => 85f,
        };

        // ---------------------------------------------------------------- pen & hay
        // (GDD 5.1) Pen sizes and how many horses fit
        public static readonly int[] PenCapacity = { 3, 5, 8, 12, 16 };
        public static readonly long[] PenUpgradeCost = { 0, 150, 600, 2000, 6000 }; // cost to reach that level

        public static readonly int[] HayCapacity = { 25, 60, 150, 400, 1000 };
        public static readonly long[] HayCapUpgradeCost = { 0, 60, 250, 900, 3000 };

        // Pitchfork = how much hay one click on the bale gives you
        public static readonly int[] HayPerClick = { 1, 2, 3, 5, 8 };
        public static readonly long[] PitchforkCost = { 0, 40, 200, 800, 2500 };

        // (GDD 5.4) Buying / selling hay at the farmer's market
        public const int HayBundleSize = 10;
        public const long HayBundleCost = 12;
        public const long HaySellPrice = 1; // $ per hay

        // ---------------------------------------------------------------- stablehands (GDD 5.3)
        public const int MaxStablehands = 6;
        public static long StablehandHireCost(int alreadyOwned) => (long)(75 * Math.Pow(1.7, alreadyOwned));

        public static readonly string[] StablehandTierNames = { "Rookie", "Seasoned", "Expert", "Master" };
        public static readonly long[] StablehandTierCost = { 0, 300, 1200, 4000 };
        // Seconds a stablehand needs between feeding horses
        public static readonly float[] StablehandFeedDelay = { 3f, 1.5f, 0.75f, 0.3f };
        // Hay each stablehand gathers per second
        public static readonly float[] StablehandHayPerSecond = { 0.25f, 0.5f, 1f, 2f };

        // ---------------------------------------------------------------- races (GDD 4)
        public const float PixelsPerMph = 6f; // how fast 1 mph looks on screen

        // (GDD 4.1) rest time after a race, by finishing place (1st .. 5th)
        public static readonly float[] RaceRestSeconds = { 30f, 25f, 20f, 15f, 10f };

        public static readonly League[] Leagues =
        {
            new("Paddock Derby",   EntryFee: 0,   MinMph: 18f, MaxMph: 24f, Payouts: new long[] { 40, 25, 15, 10, 5 }),
            new("County Cup",      EntryFee: 40,  MinMph: 23f, MaxMph: 29f, Payouts: new long[] { 220, 130, 70, 30, 0 }),
            new("Grand Stakes",    EntryFee: 150, MinMph: 28f, MaxMph: 33.5f, Payouts: new long[] { 900, 500, 250, 100, 0 }),
        };

        // ---------------------------------------------------------------- battles (GDD 3)
        // Team sizes are per territory now (see MinTeam / MaxTeam in Territories below)
        public const int AllHorses = int.MaxValue;   // "no limit: send as many as you own"
        public const int AllInEnemyMax = 20;         // final battle, risking it all: the enemy brings up to 20
        public const float BattleMoveSpeed = 90f;      // pixels per second
        public const float AttackInterval = 1.0f;      // seconds between hits
        public const float PegasusMoveBonus = 1.35f;   // Pegasus fly in faster
        // NOT in the GDD: well-fed horses are tougher. +1 battle HP for every 15 Fitness (max +2).
        public static int FitnessBonusHp(int fitness) => fitness / 15;

        public const float SkirmishRewardFraction = 0.25f; // re-fighting a conquered territory

        // Money for clicking a corpse after the battle (GDD: "a tiny bit of money")
        public static long CorpseValue(HorseSize s) => s switch
        {
            HorseSize.Small => 3,
            HorseSize.Medium => 6,
            HorseSize.Large => 12,
            _ => 3,
        };

        // (GDD 3.3) Territory: conquer them all to win the game.
        // SizeWeights = chance of Small / Medium / Large enemies
        // MinTeam / MaxTeam = how many of your horses you must / may send
        // The LAST territory can only be conquered by risking it all (sending every horse you own),
        // and conquering it wins the game.
        public static readonly Territory[] Territories =
        {
            new("Mudflat Meadow",     Reward: 300,   SizeWeights: new[] { 8, 2, 0 }, MagicChance: 0.10f, MinTeam: 1,  MaxTeam: 5),
            new("Thistle Hollow",     Reward: 800,   SizeWeights: new[] { 4, 5, 1 }, MagicChance: 0.30f, MinTeam: 1,  MaxTeam: 5),
            new("Crooked Creek Ranch",Reward: 2000,  SizeWeights: new[] { 1, 5, 4 }, MagicChance: 0.50f, MinTeam: 5,  MaxTeam: 8),
            new("Ironhoof Hills",     Reward: 5000,  SizeWeights: new[] { 0, 3, 7 }, MagicChance: 0.70f, MinTeam: 10, MaxTeam: 12),
            new("The Glue Factory",   Reward: 15000, SizeWeights: new[] { 0, 1, 9 }, MagicChance: 0.95f, MinTeam: 15, MaxTeam: AllHorses),
        };
    }

    public record League(string Name, long EntryFee, float MinMph, float MaxMph, long[] Payouts);

    /// <param name="SizeWeights">chance of Small / Medium / Large enemies</param>
    /// <param name="MagicChance">chance an enemy is a Unicorn/Pegasus instead of an Earth horse</param>
    /// <param name="MinTeam">fewest of your horses you can send</param>
    /// <param name="MaxTeam">most of your horses you can send (Balance.AllHorses = no limit)</param>
    public record Territory(string Name, long Reward, int[] SizeWeights, float MagicChance, int MinTeam, int MaxTeam)
    {
        public string TeamSizeText => MaxTeam == Balance.AllHorses ? $"{MinTeam}+ horses" : MinTeam == MaxTeam ? $"{MinTeam} horses" : $"{MinTeam}-{MaxTeam} horses";
    }
}
