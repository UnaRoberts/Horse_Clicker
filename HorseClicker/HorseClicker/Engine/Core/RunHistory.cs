using System.Globalization;

namespace HorseClicker
{
    /// <summary> One horse that rode into the winning battle. </summary>
    public record RunHorse(string Name, HorseType Type, HorseSize Size, bool Survived);

    /// <summary> One finished game: which run it was, how long it took (play time) and who won it. </summary>
    public record Run(DateTime Date, double Seconds, List<RunHorse> Horses, int Number = 0, string RanchName = "");

    /// <summary>
    /// Your finished runs (New Game -> winning the final battle), fastest first.
    /// Saved in runs.txt next to the saves, so it's shared by every save slot and New Game keeps them.
    /// </summary>
    public static class RunHistory
    {
        public static readonly List<Run> Runs = new();

        /// <summary> How many New Games have ever been started (run #001, #002, ...). </summary>
        public static int RunsStarted;

        /// <summary> Call on New Game: returns this run's number. </summary>
        public static int StartNewRun()
        {
            RunsStarted++;
            Save();
            return RunsStarted;
        }

        /// <summary> Saves from before run numbers existed get the latest number (at least #1). </summary>
        public static int NumberForOldSave()
        {
            if (RunsStarted == 0)
            {
                RunsStarted = 1;
                Save();
            }
            return RunsStarted;
        }

        public static string Label(int number) => $"Run #{number:000}";

        public static string RunsPath => Path.Combine(SaveButton.SaveFolder, "runs.txt");

        /// <summary> Fastest runs first. </summary>
        public static IEnumerable<Run> Best(int count) => Runs.OrderBy(r => r.Seconds).Take(count);

        public static bool IsBest(Run run) => Runs.All(r => r == run || r.Seconds >= run.Seconds);

        public static Run Add(GameState state, IEnumerable<RunHorse> horses)
        {
            Run run = new(DateTime.Now, state.RunSeconds, horses.ToList(), state.RunNumber, state.RanchName);
            Runs.Add(run);
            Save();
            return run;
        }

        // File format:
        //   runsStarted: 3
        //   run: 2026-12-08 15:04|5234.2|2|Sparkle Ranch   (date | play-time seconds | run number | ranch name)
        //   runHorse: Buttercup|Earth|Large|survived
        public static void Load()
        {
            Runs.Clear();
            RunsStarted = 0;
            try
            {
                if (!File.Exists(RunsPath)) return;
                CultureInfo inv = CultureInfo.InvariantCulture;
                Run? current = null;
                foreach (string raw in File.ReadAllLines(RunsPath))
                {
                    int colon = raw.IndexOf(':');
                    if (colon < 0) continue;
                    string key = raw[..colon].Trim();
                    string[] p = raw[(colon + 1)..].Trim().Split('|');

                    if (key == "runsStarted" && int.TryParse(p[0], NumberStyles.Integer, inv, out int started))
                    {
                        RunsStarted = started;
                    }
                    else if (key == "run" && p.Length >= 2 &&
                        DateTime.TryParseExact(p[0], "yyyy-MM-dd HH:mm", inv, DateTimeStyles.None, out DateTime date) &&
                        double.TryParse(p[1], NumberStyles.Float, inv, out double seconds))
                    {
                        int number = p.Length >= 3 && int.TryParse(p[2], NumberStyles.Integer, inv, out int n) ? n : 0;
                        string ranch = p.Length >= 4 ? p[3] : "";
                        current = new Run(date, seconds, new List<RunHorse>(), number, ranch);
                        Runs.Add(current);
                    }
                    else if (key == "runHorse" && current != null && p.Length == 4 &&
                             Enum.TryParse(p[1], out HorseType type) && Enum.TryParse(p[2], out HorseSize size))
                    {
                        current.Horses.Add(new RunHorse(p[0], type, size, p[3] == "survived"));
                    }
                }
            }
            catch (Exception e)
            {
                Console.WriteLine($"Couldn't read runs: {e.Message}");
            }
        }

        public static void Save()
        {
            try
            {
                CultureInfo inv = CultureInfo.InvariantCulture;
                List<string> lines = new() { $"runsStarted: {RunsStarted}" };
                foreach (Run r in Runs)
                {
                    lines.Add($"run: {r.Date.ToString("yyyy-MM-dd HH:mm", inv)}|{r.Seconds.ToString("0.#", inv)}|{r.Number}|{r.RanchName.Replace("|", "")}");
                    foreach (RunHorse h in r.Horses)
                        lines.Add($"runHorse: {h.Name.Replace("|", "")}|{h.Type}|{h.Size}|{(h.Survived ? "survived" : "fell")}");
                }
                Directory.CreateDirectory(SaveButton.SaveFolder);
                File.WriteAllLines(RunsPath, lines);
            }
            catch (Exception e)
            {
                Console.WriteLine($"Couldn't save runs: {e.Message}");
            }
        }
    }
}
