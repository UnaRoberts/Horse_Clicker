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
            string? autoRace = null;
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
                    case "racesRun": s.RacesRun = int.Parse(value, inv); break;
                    case "racesWon": s.RacesWon = int.Parse(value, inv); break;
                    case "battlesWon": s.BattlesWon = int.Parse(value, inv); break;
                    case "battlesLost": s.BattlesLost = int.Parse(value, inv); break;
                    case "horsesLost": s.HorsesLost = int.Parse(value, inv); break;
                    case "horsesBought": s.HorsesBought = int.Parse(value, inv); break;
                    case "totalEarned": s.TotalEarned = long.Parse(value, inv); break;
                    case "runSeconds": s.RunSeconds = double.Parse(value, inv); break;
                    case "runNumber": s.RunNumber = int.Parse(value, inv); break;
                    case "lastSaved": lastSaved = long.Parse(value, inv); break;
                    case "leaguesWon":
                        string[] won = value.Split(',');
                        for (int i = 0; i < won.Length && i < s.LeaguesWon.Length; i++) s.LeaguesWon[i] = won[i].Trim() == "1";
                        break;
                    case "autoRace": autoRace = value; break; // needs the horses, so it's applied after the loop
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

            // autoRace: horseIndex|league|races|earned|exhausted
            if (autoRace != null)
            {
                string[] a = autoRace.Split('|');
                if (a.Length >= 5 && int.TryParse(a[0], out int index) && index >= 0 && index < s.Horses.Count &&
                    int.TryParse(a[1], out int league) && int.TryParse(a[2], out int races) &&
                    long.TryParse(a[3], out long earned) && bool.TryParse(a[4], out bool exhausted))
                    s.AutoRace.Restore(s.Horses[index], league, races, earned, exhausted);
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
