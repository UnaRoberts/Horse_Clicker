using System.Globalization;
using System.Text;

namespace HorseClicker;

/// <summary>
/// Writes the game to a text file (same "key: value" style as UNLOCKED.txt).
/// The game also autosaves every 20 seconds and when you close the window.
///
/// The file lives in your AppData folder:
///   Windows: C:\Users\YOU\AppData\Roaming\MyMultiplePonies\save.txt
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

    public static string SavePath => Path.Combine(SaveFolder, "save.txt");

    public static void Save(GameState s, bool announce = false)
    {
        try
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            StringBuilder sb = new();
            sb.AppendLine($"playerName: {s.PlayerName}");
            sb.AppendLine($"money: {s.Money}");
            sb.AppendLine($"hayNumOwned: {s.Hay.ToString("0.###", inv)}");
            sb.AppendLine($"penLevel: {s.PenLevel}");
            sb.AppendLine($"hayCapLevel: {s.HayCapLevel}");
            sb.AppendLine($"pitchforkLevel: {s.PitchforkLevel}");
            sb.AppendLine($"stableHandNumOwned: {s.Stablehands.Count}");
            sb.AppendLine($"stableHandTier: {s.StablehandTier}");
            sb.AppendLine($"territoriesConquered: {s.TerritoriesConquered}");
            sb.AppendLine($"hasSeenVictory: {s.HasSeenVictory}");
            sb.AppendLine($"racesRun: {s.RacesRun}");
            sb.AppendLine($"racesWon: {s.RacesWon}");
            sb.AppendLine($"battlesWon: {s.BattlesWon}");
            sb.AppendLine($"battlesLost: {s.BattlesLost}");
            sb.AppendLine($"horsesLost: {s.HorsesLost}");
            sb.AppendLine($"horsesBought: {s.HorsesBought}");
            sb.AppendLine($"totalEarned: {s.TotalEarned}");
            sb.AppendLine($"runSeconds: {s.RunSeconds.ToString("0.#", inv)}");
            sb.AppendLine($"runNumber: {s.RunNumber}");
            sb.AppendLine($"lastSaved: {DateTimeOffset.UtcNow.ToUnixTimeSeconds()}");
            // one line per horse:  horse: Name|Type|Size|Fitness
            foreach (Horse h in s.Horses)
                sb.AppendLine($"horse: {h.Name.Replace("|", "")}|{h.Type}|{h.Size}|{h.Fitness}");

            Directory.CreateDirectory(SaveFolder);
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
