namespace HorseClicker
{
    /// <summary>
    /// Horse names are read from text files, one name per line:
    ///   Assets/Names/HorseNames.txt  - your horses (and race rivals)
    ///   Assets/Names/EnemyNames.txt  - enemy horses in battles
    /// Add, remove or change names there - no code changes needed.
    /// Blank lines are skipped. Don't use the | character (the save file uses it).
    /// </summary>
    public static class HorseNames
    {
        private static List<string>? names;
        private static List<string>? enemyNames;

        private static List<string> Names => names ??= ReadNames("HorseNames.txt", "Horse");
        private static List<string> EnemyNames => enemyNames ??= ReadNames("EnemyNames.txt", "Rival");

        /// <summary> Reads one name per line. If the file is missing or empty, falls back to one name so the game still works. </summary>
        private static List<string> ReadNames(string fileName, string fallback)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Assets", "Names", fileName);
            List<string> list = new();
            try
            {
                if (File.Exists(path))
                {
                    foreach (string line in File.ReadAllLines(path))
                    {
                        string name = line.Replace("|", "").Trim();
                        if (name.Length > 0 && !list.Contains(name))
                            list.Add(name);
                    }
                }
                else Console.WriteLine($"Missing names file: {path}");
            }
            catch (Exception e)
            {
                Console.WriteLine($"Couldn't read {fileName}: {e.Message}");
            }

            if (list.Count == 0) list.Add(fallback); // numbers get added below, e.g. "Horse 2"
            return list;
        }

        /// <summary> A name none of your horses has yet. If every name is used, adds a number ("Biscuit 2"). </summary>
        public static string Random(IEnumerable<string> taken) => PickUnused(Names, taken);

        /// <summary> An enemy name not already used in this battle. </summary>
        public static string RandomEnemy(IEnumerable<string> taken) => PickUnused(EnemyNames, taken);

        private static string PickUnused(List<string> list, IEnumerable<string> taken)
        {
            HashSet<string> used = new(taken);
            List<string> free = list.Where(n => !used.Contains(n)).ToList();
            if (free.Count > 0)
                return free[System.Random.Shared.Next(free.Count)];

            // Ran out of names: add a number
            string baseName = list[System.Random.Shared.Next(list.Count)];
            int n = 2;
            while (used.Contains($"{baseName} {n}")) n++;
            return $"{baseName} {n}";
        }
    }
}
