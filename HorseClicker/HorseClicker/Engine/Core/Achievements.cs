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
        };

        /// <summary> Id -> when it was unlocked. </summary>
        private static readonly Dictionary<string, DateTime> unlocked = new();

        public static bool IsUnlocked(Achievement a) => unlocked.ContainsKey(a.Id);
        public static DateTime? UnlockedOn(Achievement a) => unlocked.TryGetValue(a.Id, out DateTime d) ? d : null;
        public static int UnlockedCount => All.Count(IsUnlocked);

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
