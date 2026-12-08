namespace HorseClicker;

/// <summary>
/// Up to 6 save slots: saves/slot1.txt ... saves/slot6.txt in the save folder.
/// SaveButton always writes the CURRENT slot, so the rest of the game never has to think about slots.
/// Settings and your best runs (runs.txt) are shared by every slot.
/// </summary>
public static class SaveSlots
{
    public const int Count = 6;
    public const int MaxNameLength = 20;

    /// <summary> Which slot (1-6) the game in progress saves to. </summary>
    public static int Current = 1;

    public static string Folder => Path.Combine(SaveButton.SaveFolder, "saves");
    public static string PathFor(int slot) => Path.Combine(Folder, $"slot{slot}.txt");
    public static bool Exists(int slot) => File.Exists(PathFor(slot));
    public static string DefaultName(int slot) => $"Ranch {slot}";

    /// <summary> Reads a slot just to show it on the title screen (no offline hay). null = empty slot. </summary>
    public static GameState? Peek(int slot) => Read(slot, applyOfflineProgress: false);

    /// <summary> Reads a slot to play it (stablehands' offline hay included). null = empty or broken. </summary>
    public static GameState? Load(int slot) => Read(slot, applyOfflineProgress: true);

    private static GameState? Read(int slot, bool applyOfflineProgress)
    {
        GameState? s = LoadGameFile.Load(PathFor(slot), applyOfflineProgress);
        if (s != null && string.IsNullOrWhiteSpace(s.RanchName)) s.RanchName = DefaultName(slot);
        return s;
    }

    /// <summary> Tidies up a typed ranch name: no weird characters, not too long, never blank. </summary>
    public static string CleanName(string name, int slot)
    {
        name = new string(name.Where(c => c >= ' ' && c < 127 && c != '|').ToArray()).Trim();
        if (name.Length > MaxNameLength) name = name[..MaxNameLength].Trim();
        return name.Length == 0 ? DefaultName(slot) : name;
    }

    public static void Delete(int slot)
    {
        try
        {
            if (Exists(slot)) File.Delete(PathFor(slot));
        }
        catch (Exception e)
        {
            Console.WriteLine($"Couldn't delete slot {slot}: {e.Message}");
        }
    }

    /// <summary> Older versions had a single save.txt: move it into the first empty slot. </summary>
    public static void MigrateOldSave()
    {
        try
        {
            string old = Path.Combine(SaveButton.SaveFolder, "save.txt");
            if (!File.Exists(old)) return;
            int slot = Enumerable.Range(1, Count).FirstOrDefault(i => !Exists(i));
            if (slot == 0) return; // every slot is full: leave the old file alone
            Directory.CreateDirectory(Folder);
            File.Move(old, PathFor(slot));
        }
        catch (Exception e)
        {
            Console.WriteLine($"Couldn't move the old save: {e.Message}");
        }
    }
}
