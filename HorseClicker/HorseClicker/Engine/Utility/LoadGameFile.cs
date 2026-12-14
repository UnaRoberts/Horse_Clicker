using System.Globalization;

namespace HorseClicker;

/// <summary>
/// Reads the save file written by SaveButton and rebuilds the GameState.
/// Also hands out "offline progress": hay your stablehands gathered while the game was closed.
/// </summary>
public static class LoadGameFile
{
    /// <summary> "While you were away..." text from the last load (null if nothing happened). </summary>
    public static string? LastOfflineMessage { get; private set; }

    /// <param name="applyOfflineProgress">false = just peek at the save (the title screen does this)</param>
    public static GameState? Load(string path, bool applyOfflineProgress = true)
    {
        LastOfflineMessage = null;
        if (!File.Exists(path)) return null;

        try
        {
            GameState s = new();
            long lastSaved = 0;
            int handCount = 0;
            List<string> autoRaces = new();
            bool hasTutorialInfo = false; // saves from before tutorials existed have none
            CultureInfo inv = CultureInfo.InvariantCulture;

            foreach (string raw in File.ReadAllLines(path))
            {
                int colon = raw.IndexOf(':');
                if (colon < 0) continue;
                string key = raw[..colon].Trim();
                string value = raw[(colon + 1)..].Trim();

                switch (key)
                {
                    case "playerName": s.PlayerName = value; break;
                    case "ranchName": s.RanchName = value; break;
                    case "money": s.Money = long.Parse(value, inv); break;
                    case "hayNumOwned": s.Hay = double.Parse(value, inv); break;
                    case "penLevel": s.PenLevel = ClampLevel(value, Balance.PenCapacity.Length); break;
                    // "hayCapLevel" from older saves is ignored: the barn limit is gone
                    case "pitchforkLevel": s.PitchforkLevel = ClampLevel(value, Balance.HayPerClick.Length); break;
                    case "stableHandNumOwned": handCount = Math.Clamp(int.Parse(value, inv), 0, Balance.MaxStablehands); break;
                    case "stableHandTier": s.StablehandTier = ClampLevel(value, Balance.StablehandTierNames.Length); break;
                    case "territoriesConquered": s.TerritoriesConquered = Math.Clamp(int.Parse(value, inv), 0, Balance.Territories.Length); break;
                    case "hasSeenVictory": s.HasSeenVictory = bool.Parse(value); break;
                    case "tutorialsOff": s.TutorialsOff = bool.Parse(value); hasTutorialInfo = true; break;
                    case "tutorials":
                        foreach (string flag in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                            s.TutorialFlags.Add(flag);
                        hasTutorialInfo = true;
                        break;
                    case "racesRun": s.RacesRun = int.Parse(value, inv); break;
                    case "racesWon": s.RacesWon = int.Parse(value, inv); break;
                    case "battlesWon": s.BattlesWon = int.Parse(value, inv); break;
                    case "battlesLost": s.BattlesLost = int.Parse(value, inv); break;
                    case "horsesLost": s.HorsesLost = int.Parse(value, inv); break;
                    case "horsesBought": s.HorsesBought = int.Parse(value, inv); break;
                    case "enemiesKilled": s.EnemiesKilled = int.Parse(value, inv); break;
                    case "totalHayGathered": s.TotalHayGathered = double.Parse(value, inv); break;
                    case "raceEarnings": s.RaceEarnings = long.Parse(value, inv); break;
                    case "totalEarned": s.TotalEarned = long.Parse(value, inv); break;
                    case "runSeconds": s.RunSeconds = double.Parse(value, inv); break;
                    case "runNumber": s.RunNumber = int.Parse(value, inv); break;
                    case "lastSaved": lastSaved = long.Parse(value, inv); break;
                    case "leaguesWon":
                        string[] won = value.Split(',');
                        for (int i = 0; i < won.Length && i < s.LeaguesWon.Length; i++) s.LeaguesWon[i] = won[i].Trim() == "1";
                        break;
                    case "autoRace": autoRaces.Add(value); break; // needs the horses, so it's applied after the loop
                    case "grave":
                        string[] g = value.Split('|');
                        if (g.Length == 7 &&
                            Enum.TryParse(g[1], out HorseType gType) && Enum.TryParse(g[2], out HorseSize gSize) &&
                            int.TryParse(g[3], NumberStyles.Integer, inv, out int gFit) &&
                            double.TryParse(g[6], NumberStyles.Float, inv, out double gTime))
                            s.Graveyard.Add(new FallenHorse(g[0], gType, gSize, gFit, g[4], g[5], gTime));
                        break;
                    case "horse":
                        string[] p = value.Split('|');
                        if (p.Length == 4 &&
                            Enum.TryParse(p[1], out HorseType type) &&
                            Enum.TryParse(p[2], out HorseSize size))
                        {
                            Horse h = new(p[0], type, size, Math.Clamp(int.Parse(p[3], inv), 0, Balance.MaxFitness));
                            h.PlaceRandomlyInPen();
                            s.Horses.Add(h);
                        }
                        break;
                }
            }

            for (int i = 0; i < handCount; i++) s.Stablehands.Add(new StableHand());

            // A ranch saved before tutorials existed is already under way: don't start teaching it the basics
            if (!hasTutorialInfo) s.TutorialsOff = true;

            // autoRace: horseIndex|league|races|earned|exhausted|sprint|sprintRaces  (one line per league; older saves have no sprint fields)
            foreach (string line in autoRaces)
            {
                string[] a = line.Split('|');
                if (a.Length >= 5 && int.TryParse(a[0], out int index) && index >= 0 && index < s.Horses.Count &&
                    int.TryParse(a[1], out int league) && league >= 0 && league < s.AutoRaces.Length &&
                    int.TryParse(a[2], out int races) &&
                    long.TryParse(a[3], out long earned) && bool.TryParse(a[4], out bool exhausted) &&
                    s.AutoRaces[league].Horse == null && !s.IsAway(s.Horses[index]))
                {
                    bool sprint = a.Length >= 7 && bool.TryParse(a[5], out bool sp) && sp;
                    int sprintRaces = a.Length >= 7 && int.TryParse(a[6], out int sr) ? sr : 0;
                    s.AutoRaces[league].Restore(s.Horses[index], races, earned, exhausted, sprint, sprintRaces);
                }
            }

            // Idle progress while the game was closed (counts at most 24 hours away)
            if (applyOfflineProgress && lastSaved > 0 && s.Stablehands.Count > 0)
            {
                double secondsAway = Math.Clamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - lastSaved, 0, 60 * 60 * 24);
                double gathered = s.AddHay(s.HayPerSecond * secondsAway);
                if (gathered >= 1)
                    LastOfflineMessage = $"While you were away, your stablehands gathered {(int)gathered} hay.";
            }

            s.LastSaved = lastSaved;
            return s;
        }
        catch (Exception e)
        {
            Console.WriteLine($"Couldn't load save ({e.Message}). Starting fresh.");
            return null;
        }
    }

    private static int ClampLevel(string value, int count) =>
        Math.Clamp(int.Parse(value, CultureInfo.InvariantCulture), 0, count - 1);
}
