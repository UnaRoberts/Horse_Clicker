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

        // Hay one feed costs (every feed is still +1 Fitness). Magic horses are hungrier,
        // so hay (and the pitchfork / stablehands that gather it) keeps mattering as your herd grows.
        // To max a horse (40 fitness): Earth 40 hay, Unicorn 80, Pegasus 120.
        public static int HayPerFeed(HorseType t) => t switch
        {
            HorseType.Earth => 1,
            HorseType.Unicorn => 2,
            HorseType.Pegasus => 3,
            _ => 1,
        };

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
        public static readonly int[] PenCapacity = { 3, 5, 8, 12, 16, 25 };
        public static readonly long[] PenUpgradeCost = { 0, 150, 600, 2000, 6000, 18000 }; // cost to reach that level

        // Hay storage has no limit (there used to be a barn that capped it)

        // Pitchfork = how much hay one click on the bale gives you
        public static readonly int[] HayPerClick = { 1, 2, 3, 5, 8 };
        public static readonly long[] PitchforkCost = { 0, 40, 200, 800, 2500 };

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

        // Hay snack: dropping hay on a horse that's resting after a race takes RestSnackSeconds off its rest.
        // It costs (seconds taken off) x HayPerFeed, so a full snack is 10 hay for Earth, 20 Unicorn, 30 Pegasus.
        // Skipping a whole 30s rest = 30 / 60 / 90 hay: real clicks early on, cheap-ish once stablehands are Masters.
        public const float RestSnackSeconds = 10f;

        // Auto-race (unlocks after WINNING every league once): one horse races its league on a loop.
        // After every race a stablehand must bring it a snack, or it gets exhausted.
        public const float AutoRaceBreakSeconds = 12f;   // cool-down lap + snack between auto-races
        public const float AutoRaceDeathChance = 0.5f;   // each race run while exhausted
        public static int AutoRaceSnackCost(HorseType t) => (int)(RestSnackSeconds * HayPerFeed(t)); // 10 / 20 / 30 hay
        public static int RestSnackCost(HorseType t, float restLeft) =>
            (int)MathF.Ceiling(MathF.Min(restLeft, RestSnackSeconds) * HayPerFeed(t));

        public static readonly League[] Leagues =
        {
            new("Paddock Derby",   EntryFee: 0,   MinMph: 18f, MaxMph: 24f, Payouts: new long[] { 40, 25, 15, 10, 5 }),
            new("County Cup",      EntryFee: 40,  MinMph: 23f, MaxMph: 29f, Payouts: new long[] { 220, 130, 70, 30, 0 }),
            new("Grand Stakes",    EntryFee: 150, MinMph: 28f, MaxMph: 33.5f, Payouts: new long[] { 900, 500, 250, 100, 0 }),
        };

        // ---------------------------------------------------------------- battles (GDD 3)
        // Team sizes are per territory now (see MinTeam / MaxTeam in Territories below)
        public const int AllHorses = int.MaxValue;   // "no limit: send as many as you own"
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
        // Conquering the LAST territory (The Glue Factory) wins the game.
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
