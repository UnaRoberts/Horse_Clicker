using System.Globalization;
using System.Text;

namespace HorseClicker;

/// <summary>
/// Writes the game to a text file (same "key: value" style as UNLOCKED.txt).
/// The game also autosaves every 20 seconds and when you close the window.
///
/// There are 6 save slots (see SaveSlots); this always writes the current one.
/// The files live in your AppData folder:
///   Windows: C:\Users\YOU\AppData\Roaming\MyMultiplePonies\saves\slot1.txt ... slot6.txt
/// </summary>
public static class SaveButton
{
    public static string SaveFolder
    {
        get
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create);
            if (string.IsNullOrEmpty(appData)) appData = AppContext.BaseDirectory; // fallback
            return Path.Combine(appData, "MyMultiplePonies");
        }
    }

    /// <summary> The save file of the slot being played right now. </summary>
    public static string SavePath => SaveSlots.PathFor(SaveSlots.Current);

    public static void Save(GameState s, bool announce = false)
    {
        try
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            StringBuilder sb = new();
            sb.AppendLine($"playerName: {s.PlayerName}");
            sb.AppendLine($"ranchName: {s.RanchName}");
            sb.AppendLine($"money: {s.Money}");
            sb.AppendLine($"hayNumOwned: {s.Hay.ToString("0.###", inv)}");
            sb.AppendLine($"penLevel: {s.PenLevel}");
            sb.AppendLine($"pitchforkLevel: {s.PitchforkLevel}");
            sb.AppendLine($"stableHandNumOwned: {s.Stablehands.Count}");
            sb.AppendLine($"stableHandTier: {s.StablehandTier}");
            sb.AppendLine($"territoriesConquered: {s.TerritoriesConquered}");
            sb.AppendLine($"hasSeenVictory: {s.HasSeenVictory}");
            sb.AppendLine($"tutorialsOff: {s.TutorialsOff}");
            sb.AppendLine($"tutorials: {string.Join(",", s.TutorialFlags)}");
            sb.AppendLine($"racesRun: {s.RacesRun}");
            sb.AppendLine($"racesWon: {s.RacesWon}");
            sb.AppendLine($"battlesWon: {s.BattlesWon}");
            sb.AppendLine($"battlesLost: {s.BattlesLost}");
            sb.AppendLine($"horsesLost: {s.HorsesLost}");
            sb.AppendLine($"horsesBought: {s.HorsesBought}");
            sb.AppendLine($"enemiesKilled: {s.EnemiesKilled}");
            sb.AppendLine($"totalHayGathered: {s.TotalHayGathered.ToString("0.#", inv)}");
            sb.AppendLine($"raceEarnings: {s.RaceEarnings}");
            sb.AppendLine($"totalEarned: {s.TotalEarned}");
            sb.AppendLine($"runSeconds: {s.RunSeconds.ToString("0.#", inv)}");
            sb.AppendLine($"runNumber: {s.RunNumber}");
            sb.AppendLine($"leaguesWon: {string.Join(",", s.LeaguesWon.Select(w => w ? 1 : 0))}");
            // one line per busy auto-race slot: which horse (its line number among the horse: lines below),
            // league, its auto-race totals, and sprint mode + how many sprint races it has run
            foreach (AutoRace a in s.AutoRaces)
                if (a.Horse != null)
                    sb.AppendLine($"autoRace: {s.Horses.IndexOf(a.Horse)}|{a.League}|{a.Races}|{a.Earned}|{a.Exhausted}|{a.Sprint}|{a.SprintRaces}");
            sb.AppendLine($"lastSaved: {DateTimeOffset.UtcNow.ToUnixTimeSeconds()}");
            // one line per horse:  horse: Name|Type|Size|Fitness
            foreach (Horse h in s.Horses)
                sb.AppendLine($"horse: {h.Name.Replace("|", "")}|{h.Type}|{h.Size}|{h.Fitness}");
            // one line per dead horse:  grave: Name|Type|Size|Fitness|Place|Cause|RunSeconds
            foreach (FallenHorse g in s.Graveyard)
                sb.AppendLine($"grave: {g.Name.Replace("|", "")}|{g.Type}|{g.Size}|{g.Fitness}|{g.Place.Replace("|", "")}|{g.Cause.Replace("|", "")}|{g.RunSeconds.ToString("0.#", inv)}");

            Directory.CreateDirectory(SaveSlots.Folder);
            // Write to a temp file first so a crash mid-save can't wreck the old save
            string temp = SavePath + ".tmp";
            File.WriteAllText(temp, sb.ToString());
            File.Move(temp, SavePath, overwrite: true);

            if (announce) Toast.Show("Game saved!", Toast.Good);
        }
        catch (Exception e)
        {
            Console.WriteLine($"Save failed: {e.Message}");
            if (announce) Toast.Show("Couldn't save the game :(", Toast.Bad);
        }
    }
}
