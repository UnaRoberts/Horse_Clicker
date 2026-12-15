using System.Globalization;

namespace HorseClicker
{
    /// <summary> One achievement. Progress (optional) = how far the current ranch is (now, goal), for a progress bar. </summary>
    public record Achievement(string Id, string Name, string Description, Func<GameState, bool> Done,
                              Func<GameState, (double Now, double Goal)>? Progress = null);

    /// <summary>
    /// Achievements (from playtesting). Once unlocked they stay unlocked for good, for every save slot,
    /// so they live in their own achievements.txt next to the saves (New Game and Delete don't touch it).
    /// See them on the title screen: Achievements.
    ///
    /// To add one: add a line to All. Id must never change (it's what the file remembers).
    /// </summary>
    public static class Achievements
    {
        public static readonly Achievement[] All =
        {
            new("hay10k", "Hay Baron",
                $"Gather {Balance.AchievementHay:#,0} hay on one ranch.",
                s => s.TotalHayGathered >= Balance.AchievementHay,
                s => (s.TotalHayGathered, Balance.AchievementHay)),

            new("flawless", "Not a Scratch",
                "Win the game without a single horse dying.",
                s => s.HasWon && s.HorsesLost == 0),

            new("race10k", "Track Tycoon",
                $"Win ${Balance.AchievementRaceMoney:#,0} in race prizes on one ranch.",
                s => s.RaceEarnings >= Balance.AchievementRaceMoney,
                s => (s.RaceEarnings, Balance.AchievementRaceMoney)),

            new("conquer", "Conqueror",
                "Win the game.",
                s => s.HasWon,
                s => (s.TerritoriesConquered, Balance.Territories.Length)),

            new("mythic", "Mythic Herd",
                "Own an Earth horse, a Unicorn, a Pegasus and an Alicorn at the same time.",
                s => s.Horses.Select(h => h.Type).Distinct().Count() >= 4,
                s => (s.Horses.Select(h => h.Type).Distinct().Count(), 4)),

            new("fullpen", "Full House",
                $"Fill the biggest pen: {Balance.PenCapacity[^1]} horses at once.",
                s => s.PenLevel == Balance.PenCapacity.Length - 1 && s.Horses.Count >= Balance.PenCapacity[^1],
                s => (s.Horses.Count, Balance.PenCapacity[^1])),

            new("leagues", "Blue Ribbon",
                "Win every racing league.",
                s => s.AutoRaceUnlocked,
                s => (s.LeaguesWonCount, Balance.Leagues.Length)),

            new("wrangler", "Head Wrangler",
                $"Hire {Balance.MaxStablehands} stablehands and train them to {Balance.StablehandTierNames[^1]}.",
                s => s.Stablehands.Count >= Balance.MaxStablehands && s.StablehandTier == Balance.StablehandTierNames.Length - 1,
                s => (Math.Min(s.Stablehands.Count, Balance.MaxStablehands) + s.StablehandTier,
                      Balance.MaxStablehands + Balance.StablehandTierNames.Length - 1)),

            new("warhorse", "Warhorse",
                $"Your horses take down {Balance.AchievementKills} rival horses on one ranch.",
                s => s.EnemiesKilled >= Balance.AchievementKills,
                s => (s.EnemiesKilled, Balance.AchievementKills)),

            new("speedrun", "Speed Demon",
                $"Win the game in under {Balance.AchievementSpeedrunMinutes:0} minutes of play time.",
                s => s.HasWon && s.RunSeconds < Balance.AchievementSpeedrunMinutes * 60),

            new("trader", "Horse Trader",
                $"Buy {Balance.AchievementHorsesBought} horses on one ranch.",
                s => s.HorsesBought >= Balance.AchievementHorsesBought,
                s => (s.HorsesBought, Balance.AchievementHorsesBought)),

            new("photo", "Photo Finish",
                $"Win {Balance.AchievementRacesWon} races on one ranch.",
                s => s.RacesWon >= Balance.AchievementRacesWon,
                s => (s.RacesWon, Balance.AchievementRacesWon)),

            new("money100k", "Moneybags",
                $"Earn ${Balance.AchievementTotalEarned:#,0} in total on one ranch.",
                s => s.TotalEarned >= Balance.AchievementTotalEarned,
                s => (s.TotalEarned, Balance.AchievementTotalEarned)),

            new("graveyard", "Graveyard Shift",
                $"Lose {Balance.AchievementHorsesLost} horses on one ranch. Rest easy, friends.",
                s => s.HorsesLost >= Balance.AchievementHorsesLost,
                s => (s.HorsesLost, Balance.AchievementHorsesLost)),

            new("pitchfork", "Golden Pitchfork",
                "Upgrade your pitchfork all the way.",
                s => s.PitchforkLevel >= Balance.HayPerClick.Length - 1,
                s => (s.PitchforkLevel, Balance.HayPerClick.Length - 1)),

            new("hay100k", "Hay Mountain",
                $"Gather {Balance.AchievementBigHay:#,0} hay on one ranch.",
                s => s.TotalHayGathered >= Balance.AchievementBigHay,
                s => (s.TotalHayGathered, Balance.AchievementBigHay)),

            new("savings", "Nest Egg",
                $"Have ${Balance.AchievementSavings:#,0} in the bank at once.",
                s => s.Money >= Balance.AchievementSavings,
                s => (s.Money, Balance.AchievementSavings)),

            new("marathon", "Marathon",
                $"Run {Balance.AchievementRacesRun} races on one ranch (auto-races count).",
                s => s.RacesRun >= Balance.AchievementRacesRun,
                s => (s.RacesRun, Balance.AchievementRacesRun)),

            new("battles", "Battle Tested",
                $"Win {Balance.AchievementBattlesWon} battles on one ranch.",
                s => s.BattlesWon >= Balance.AchievementBattlesWon,
                s => (s.BattlesWon, Balance.AchievementBattlesWon)),

            new("sore", "Sore Loser",
                $"Lose {Balance.AchievementBattlesLost} battles on one ranch. Get back up!",
                s => s.BattlesLost >= Balance.AchievementBattlesLost,
                s => (s.BattlesLost, Balance.AchievementBattlesLost)),

            new("combust", "Too Much Love",
                "Pet a horse until it spontaneously combusts.",
                s => s.Graveyard.Any(g => g.Cause.Contains("combusted"))),

            new("pushed", "Whip Cracker",
                "Push a horse so hard in a race that it collapses.",
                s => s.Graveyard.Any(g => g.Cause.Contains("pushed too hard"))),

            new("alicorns", "Alicorn Army",
                $"Own {Balance.AchievementAlicorns} Alicorns at the same time.",
                s => s.Horses.Count(h => h.Type == HorseType.Alicorn) >= Balance.AchievementAlicorns,
                s => (s.Horses.Count(h => h.Type == HorseType.Alicorn), Balance.AchievementAlicorns)),

            new("maxfit", "Peak Condition",
                $"Feed a horse all the way to {Balance.MaxFitness} fitness.",
                s => s.Horses.Any(h => h.Fitness >= Balance.MaxFitness),
                s => (s.Horses.Count == 0 ? 0 : s.Horses.Max(h => h.Fitness), Balance.MaxFitness)),

            new("lean", "Lean Machine",
                $"Win the game having bought no more than {Balance.AchievementLeanHorses} horses.",
                s => s.HasWon && s.HorsesBought <= Balance.AchievementLeanHorses),
        };

        /// <summary> Lets the Achievements screen test a theme without earning it (Debug builds only, F8). </summary>
        public static void DebugUnlockAll()
        {
            foreach (Achievement a in All) unlocked.TryAdd(a.Id, DateTime.Now);
            Save();
        }

        /// <summary> Id -> when it was unlocked. </summary>
        private static readonly Dictionary<string, DateTime> unlocked = new();

        public static bool IsUnlocked(Achievement a) => unlocked.ContainsKey(a.Id);
        public static DateTime? UnlockedOn(Achievement a) => unlocked.TryGetValue(a.Id, out DateTime d) ? d : null;
        public static int UnlockedCount => All.Count(IsUnlocked);

        /// <summary> The achievement unlocked most recently while playing (the tutorial reads and clears it). </summary>
        public static Achievement? JustUnlocked;

        public static string FilePath => Path.Combine(SaveButton.SaveFolder, "achievements.txt");

        /// <summary> Called every frame while playing: unlocks anything the ranch has just earned. </summary>
        public static void Check(GameState s)
        {
            foreach (Achievement a in All)
            {
                if (IsUnlocked(a) || !a.Done(s)) continue;
                unlocked[a.Id] = DateTime.Now;
                Save();
                Toast.Show($"ACHIEVEMENT UNLOCKED: {a.Name}!", Toast.Good);
                JustUnlocked = a;
            }
        }

        // File format, one line per unlocked achievement:
        //   achievement: hay10k|2026-12-10 14:32
        public static void Load()
        {
            unlocked.Clear();
            try
            {
                if (!File.Exists(FilePath)) return;
                CultureInfo inv = CultureInfo.InvariantCulture;
                foreach (string raw in File.ReadAllLines(FilePath))
                {
                    int colon = raw.IndexOf(':');
                    if (colon < 0 || raw[..colon].Trim() != "achievement") continue;
                    string[] p = raw[(colon + 1)..].Trim().Split('|');
                    if (p.Length < 1 || p[0].Length == 0) continue;
                    DateTime when = p.Length >= 2 && DateTime.TryParseExact(p[1], "yyyy-MM-dd HH:mm", inv, DateTimeStyles.None, out DateTime d) ? d : DateTime.Now;
                    unlocked[p[0]] = when;
                }
            }
            catch (Exception e)
            {
                Console.WriteLine($"Couldn't read achievements: {e.Message}");
            }
        }

        public static void Save()
        {
            try
            {
                CultureInfo inv = CultureInfo.InvariantCulture;
                Directory.CreateDirectory(SaveButton.SaveFolder);
                File.WriteAllLines(FilePath, unlocked.Select(kv => $"achievement: {kv.Key}|{kv.Value.ToString("yyyy-MM-dd HH:mm", inv)}"));
            }
            catch (Exception e)
            {
                Console.WriteLine($"Couldn't save achievements: {e.Message}");
            }
        }
    }
}
