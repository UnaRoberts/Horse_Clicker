namespace HorseClicker
{
    /// <summary> Silly horse names. Add more! </summary>
    public static class HorseNames
    {
        private static readonly string[] Names =
        {
            "Buttercup", "Sir Neighsalot", "Clip Clop", "Hay Girl", "Oatmeal", "Biscuit",
            "Thunderhooves", "Pickles", "Mane Event", "Gallopagos", "Sprinkles", "Waffles",
            "Hoofhearted", "Night Mare", "Pony Soprano", "Stable Genius", "Neigh Sayer",
            "Seabiscuit Jr.", "Trotsky", "Mr. Ed Sheeran", "Bucky", "Daisy", "Pepper",
            "Comet", "Nugget", "Cinnamon", "Marshmallow", "Turbo", "Princess Pony",
            "Captain Carrot", "Muffin", "Dapple", "Bojangles", "Horsey McHorseface",
        };

        private static readonly string[] Enemy =
        {
            "Grudge", "Snarl", "Mudface", "Gnasher", "Brute", "Thorn", "Rot", "Spite",
            "Crag", "Scowl", "Bramble", "Rust",
        };

        public static string Random(IEnumerable<string> taken)
        {
            HashSet<string> used = new(taken);
            List<string> free = Names.Where(n => !used.Contains(n)).ToList();
            if (free.Count > 0)
                return free[System.Random.Shared.Next(free.Count)];

            // Ran out of names: add a number
            string baseName = Names[System.Random.Shared.Next(Names.Length)];
            int n = 2;
            while (used.Contains($"{baseName} {n}")) n++;
            return $"{baseName} {n}";
        }

        public static string RandomEnemy() => Enemy[System.Random.Shared.Next(Enemy.Length)];
    }
}
