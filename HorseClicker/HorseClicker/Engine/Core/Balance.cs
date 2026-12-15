namespace HorseClicker
{
    public enum HorseType { Earth, Unicorn, Pegasus, Alicorn } // different types of horses (Alicorn = winged unicorn)
    public enum HorseSize { Small, Medium, Large }    // different sizes of horses

    public static class HorseTypeText
    {
        /// <summary> The name players see. Earth horses are just plain "Horse" on screen (saves still say Earth). </summary>
        public static string Label(this HorseType t) => t == HorseType.Earth ? "Horse" : t.ToString();
    }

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
            HorseType.Alicorn => 2500, // very expensive: Unicorn damage + Pegasus speed
            _ => 50,
        };

        // Selling a living horse back gives you this fraction of its price
        public const float SellBackFraction = 0.5f;

        // Battle stats per type & size. Started from the GDD 3.1 table, then changed after playtesting
        // so every type has a job (testers found Unicorns = Earth horses and Pegasus best at everything):
        //   Earth   = most HEALTH  (cheap tank)
        //   Unicorn = most DAMAGE  (horn)
        //   Pegasus = FASTEST      (best racer, flies in fastest and bites fastest in battle)
        //   Alicorn = Unicorn damage + Pegasus speed, but the WEAKEST health (and very expensive)
        public static int Health(HorseType t, HorseSize s) => (t, s) switch
        {
            (HorseType.Earth, HorseSize.Small) => 3,
            (HorseType.Earth, HorseSize.Medium) => 5,
            (HorseType.Earth, HorseSize.Large) => 8,
            (HorseType.Unicorn, HorseSize.Small) => 2,
            (HorseType.Unicorn, HorseSize.Medium) => 3,
            (HorseType.Unicorn, HorseSize.Large) => 5,
            (HorseType.Pegasus, HorseSize.Small) => 2,
            (HorseType.Pegasus, HorseSize.Medium) => 4,
            (HorseType.Pegasus, HorseSize.Large) => 5,
            (HorseType.Alicorn, HorseSize.Small) => 1,
            (HorseType.Alicorn, HorseSize.Medium) => 2,
            (HorseType.Alicorn, HorseSize.Large) => 4,
            _ => 1,
        };

        // Damage per bite
        public static int Power(HorseType t, HorseSize s) => (t, s) switch
        {
            (HorseType.Earth, HorseSize.Small) => 1,
            (HorseType.Earth, HorseSize.Medium) => 2,
            (HorseType.Earth, HorseSize.Large) => 3,
            (HorseType.Unicorn, HorseSize.Small) => 2,
            (HorseType.Unicorn, HorseSize.Medium) => 3,
            (HorseType.Unicorn, HorseSize.Large) => 5,
            (HorseType.Pegasus, HorseSize.Small) => 1,
            (HorseType.Pegasus, HorseSize.Medium) => 2,
            (HorseType.Pegasus, HorseSize.Large) => 3,
            (HorseType.Alicorn, HorseSize.Small) => 2,  // same as Unicorn
            (HorseType.Alicorn, HorseSize.Medium) => 3,
            (HorseType.Alicorn, HorseSize.Large) => 5,
            _ => 1,
        };

        /// <summary> Pegasus and Alicorns have wings: faster bites and faster flying in battle. </summary>
        public static bool HasWings(HorseType t) => t is HorseType.Pegasus or HorseType.Alicorn;

        // Seconds between bites (winged horses are quick)
        public static float AttackInterval(HorseType t) => HasWings(t) ? 0.75f : 1.0f;

        // Feeding cooldown in seconds per size: little horses get hungry fastest
        // (was 15/10/5 in GDD 2.2, flipped so the hunger bar fills quickest for Small)
        public static float FeedCooldown(HorseSize s) => s switch
        {
            HorseSize.Small => 5f,
            HorseSize.Medium => 10f,
            HorseSize.Large => 15f,
            _ => 5f,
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
            HorseType.Pegasus => 3f,   // wings help: Pegasus are the fastest racers
            HorseType.Alicorn => 4f,   // Pegasus wings + Unicorn magic
            _ => 0f,
        };
        public const float MphPerFitness = 0.1f; // 40 fitness = +4 mph

        // Hay one feed costs (every feed is still +1 Fitness). Magic horses are hungrier,
        // so hay (and the pitchfork / stablehands that gather it) keeps mattering as your herd grows.
        // To max a horse (40 fitness): Earth 40 hay, Unicorn 80, Pegasus 120, Alicorn 160.
        public static int HayPerFeed(HorseType t) => t switch
        {
            HorseType.Earth => 1,
            HorseType.Unicorn => 2,
            HorseType.Pegasus => 3,
            HorseType.Alicorn => 4,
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

        // Auto-race (unlocks after WINNING every league once): one horse per league races on a loop
        // (so up to 3 auto-racers at once). After every race a stablehand must bring it a snack, or it gets exhausted.
        public const float AutoRaceBreakSeconds = 12f;   // cool-down lap + snack between auto-races
        public const float AutoRaceDeathChance = 0.5f;   // each race run while exhausted

        // Sprint mode: a much shorter break between auto-races, but every sprint race can kill the horse.
        // The risk starts at 33% and goes up 2% after every sprint race, until you pull the horse out
        // (it goes home to rest and eat, and its strain is forgotten).
        public const float AutoRaceSprintBreakSeconds = 4f;
        public const float SprintStartRisk = 0.33f;
        public const float SprintRiskPerRace = 0.02f;
        public static float SprintRisk(int sprintRaces) => MathF.Min(1f, SprintStartRisk + SprintRiskPerRace * sprintRaces);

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
        public const float PegasusMoveBonus = 1.5f;    // winged horses (Pegasus, Alicorn) fly in faster
        // NOT in the GDD: well-fed horses are tougher. +1 battle HP for every 15 Fitness (max +2).
        public static int FitnessBonusHp(int fitness) => fitness / 15;

        public const float SkirmishRewardFraction = 0.25f; // re-fighting a conquered territory

        // ---------------------------------------------------------------- petting (spontaneous combustion)
        // Every pet in the pen adds CombustChancePerPet to the horse's chance of exploding
        // (1st pet 1%, 2nd 2%, ... the 100th is certain). The horse "forgets" one pet every
        // PetCoolSeconds you leave it alone, so a gentle pet now and then is safe but spam-clicking is not.
        // It leaves a charred corpse you can click for CorpseValue, and a stone in the graveyard.
        public const float CombustChancePerPet = 0.01f;
        public const float PetCoolSeconds = 3f;           // set very high to make the heat never cool down
        public const float CombustWarnChance = 0.05f;     // show the red "x% hot" warning from this chance up
        public const int CombustParticles = 70;           // ASCII bits per explosion (scaled by horse size)
        public const float CombustParticleSeconds = 2.2f; // how long the bits fly/bounce before fading out
        public static float CombustChance(int pets) => MathF.Min(1f, pets * CombustChancePerPet);

        // ---------------------------------------------------------------- race clicking (boost, but risky)
        // Clicking your horse during a race gives it a burst of speed, but every click can kill it:
        // the 1st click has RaceClickStartRisk, and each click after adds RaceClickRiskPerClick.
        // The risk resets every race (each race starts with a fresh count).
        public const float RaceClickBoost = 0.2f;              // +20% speed per click...
        public const float RaceClickBoostMax = 0.6f;           // ...stacking up to +60%
        public const float RaceClickBoostFadePerSecond = 0.4f; // the boost wears off (0.2 lasts half a second)
        public const float RaceClickStartRisk = 0.05f;
        public const float RaceClickRiskPerClick = 0.01f;
        public static float RaceClickRisk(int clicksSoFar) => MathF.Min(1f, RaceClickStartRisk + RaceClickRiskPerClick * clicksSoFar);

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
        // MinEnemies / MaxEnemies = how big the rival army is. It does NOT depend on your team,
        //   so bringing more horses really helps (playtest: "the last fight is easier if you bring less horses").
        // EnemyBonusHp = rival horses are well fed too (like your Fitness bonus)
        // Conquering the LAST territory (The Glue Factory) wins the game.
        // Tuned with a quick simulation: at The Glue Factory 15 fully fed horses win about 1 in 7,
        // 20 win and lose about 5, 25 lose about 1.
        public static readonly Territory[] Territories =
        {
            new("Mudflat Meadow",     Reward: 300,   SizeWeights: new[] { 8, 2, 0 }, MagicChance: 0.10f, MinTeam: 1,  MaxTeam: 5,  MinEnemies: 1,  MaxEnemies: 2,  EnemyBonusHp: 0),
            new("Thistle Hollow",     Reward: 800,   SizeWeights: new[] { 4, 5, 1 }, MagicChance: 0.30f, MinTeam: 1,  MaxTeam: 5,  MinEnemies: 4,  MaxEnemies: 5,  EnemyBonusHp: 0),
            new("Crooked Creek Ranch",Reward: 2000,  SizeWeights: new[] { 1, 5, 4 }, MagicChance: 0.50f, MinTeam: 5,  MaxTeam: 8,  MinEnemies: 7,  MaxEnemies: 9,  EnemyBonusHp: 0),
            new("Ironhoof Hills",     Reward: 5000,  SizeWeights: new[] { 0, 3, 7 }, MagicChance: 0.70f, MinTeam: 10, MaxTeam: 12, MinEnemies: 12, MaxEnemies: 14, EnemyBonusHp: 1),
            new("The Glue Factory",   Reward: 15000, SizeWeights: new[] { 0, 1, 9 }, MagicChance: 0.95f, MinTeam: 15, MaxTeam: AllHorses, MinEnemies: 16, MaxEnemies: 20, EnemyBonusHp: 2),
        };

        // ---------------------------------------------------------------- achievements
        public const double AchievementHay = 10_000;        // "Hay Baron": gather this much hay on one ranch
        public const long AchievementRaceMoney = 10_000;    // "Track Tycoon": win this much prize money racing on one ranch
        public const int AchievementKills = 50;             // "Warhorse": rival horses your horses kill in battle on one ranch
        public const double AchievementSpeedrunMinutes = 60; // "Speed Demon": win the game in under this much play time
        public const int AchievementHorsesBought = 50;      // "Horse Trader": buy this many horses on one ranch
        public const int AchievementRacesWon = 50;          // "Photo Finish": win this many races on one ranch
        public const long AchievementTotalEarned = 100_000; // "Moneybags": earn this much money in total on one ranch
        public const int AchievementHorsesLost = 10;        // "Graveyard Shift": lose this many horses on one ranch
        public const double AchievementBigHay = 100_000;    // "Hay Mountain": gather this much hay on one ranch
        public const long AchievementSavings = 50_000;      // "Nest Egg": have this much money at once
        public const int AchievementRacesRun = 200;         // "Marathon": run this many races (manual + auto) on one ranch
        public const int AchievementBattlesWon = 25;        // "Battle Tested": win this many battles on one ranch
        public const int AchievementBattlesLost = 10;       // "Sore Loser": lose this many battles on one ranch
        public const int AchievementAlicorns = 5;           // "Alicorn Army": own this many Alicorns at once
        public const int AchievementLeanHorses = 15;        // "Lean Machine": win having bought no more than this many horses
    }

    public record League(string Name, long EntryFee, float MinMph, float MaxMph, long[] Payouts);

    /// <param name="SizeWeights">chance of Small / Medium / Large enemies</param>
    /// <param name="MagicChance">chance an enemy is a Unicorn/Pegasus instead of an Earth horse</param>
    /// <param name="MinTeam">fewest of your horses you can send</param>
    /// <param name="MaxTeam">most of your horses you can send (Balance.AllHorses = no limit)</param>
    /// <param name="MinEnemies">smallest rival army</param>
    /// <param name="MaxEnemies">biggest rival army</param>
    /// <param name="EnemyBonusHp">extra HP on every rival horse</param>
    public record Territory(string Name, long Reward, int[] SizeWeights, float MagicChance, int MinTeam, int MaxTeam,
                            int MinEnemies, int MaxEnemies, int EnemyBonusHp)
    {
        public string EnemyCountText => MinEnemies == MaxEnemies ? $"{MinEnemies}" : $"{MinEnemies}-{MaxEnemies}";
        public string TeamSizeText => MaxTeam == Balance.AllHorses ? $"{MinTeam}+ horses" : MinTeam == MaxTeam ? $"{MinTeam} horses" : $"{MinTeam}-{MaxTeam} horses";
    }
}
