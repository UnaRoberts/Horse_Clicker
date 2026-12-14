using Raylib_cs;

namespace HorseClicker
{
    /// <summary>
    /// Draws one fallen horse in the graveyard as ASCII art: a cracked stone cross with
    /// the horse's name typed across the arms, its stats down the post, and flowers at the base.
    /// Every character sits on a fixed grid so it looks like monospace text.
    /// </summary>
    public static class Gravestone
    {
        public const int Columns = 2;   // stones per row in the graveyard
        private const int CharW = 7;    // grid cell width in pixels
        private const int LineH = 12;   // grid row height in pixels
        private const int FontSize = 10;

        // The art. "NAME" row and the post's stat rows get overwritten per horse.
        private static readonly string[] Art =
        {
            @"                   _____  _____",
            @"                  <     `/     |",
            @"                   >          (",
            @"                  |   _     _  |",
            @"                  |  |_) | |_) |",
            @"                  |  | \ | |   |",
            @"                  |            |",
            @"   ______.______%_|            |__________  _____",
            @" _/                                       \|     |",
            @"|                                                <",
            @"|_____.-._________              ____/|___________|",
            @"                  |            |",
            @"                  |            |",
            @"                  |            |",
            @"                  |            |",
            @"                  |   _        <",
            @"                  |__/         |",
            @"                   / `--.      |",
            @"                 %|            |%",
            @"             |/.%%|          -< @%%%",
            @"             `\%`@|     v      |@@%@%%",
            @"           .%%%@@@|%    |    % @@@%%@%%%%",
            @"      _.%%%%%%@@@@@@%%_/%\_%@@%%@@@@@@@%%%%%%",
        };

        private const int NameRow = 9, NameFrom = 1, NameTo = 48;   // inside the arms
        private const int PostFrom = 19, PostWidth = 12;            // inside the post
        private const int FirstStatRow = 11;
        private const int CauseLines = 2;

        private static readonly int ArtWidth = Art.Max(l => l.Length);
        public static readonly int Width = ArtWidth * CharW;
        public const int Height = (23 + 1 + CauseLines) * LineH + 6; // 23 rows of art, a gap, the cause

        // Monochrome, like the rest of the game's ink
        private static readonly Color Ink = Color.Black;

        public static void Draw(FallenHorse g, int x, int y, int cellWidth)
        {
            int ox = x + (cellWidth - Width) / 2;

            // Copy the art, then type the horse into it
            char[][] grid = Art.Select(l => l.PadRight(ArtWidth).ToCharArray()).ToArray();
            Color[][] ink = grid.Select(row => row.Select(_ => Ink).ToArray()).ToArray();

            Center(grid, ink, NameRow, NameFrom, NameTo, Spaced(g.Name.ToLower(), NameTo - NameFrom), Ink);

            string[] stats =
            {
                $" * {g.Size.ToString().ToLower()}",
                $"   {g.Type.Label().ToLower()}",
                $" fit {g.Fitness}",
                $" + {UI.Time(g.RunSeconds)}",
            };
            for (int i = 0; i < stats.Length; i++)
                Put(grid, ink, FirstStatRow + i, PostFrom, Fit(stats[i], PostWidth), Ink);

            for (int r = 0; r < grid.Length; r++)
                for (int c = 0; c < grid[r].Length; c++)
                    if (grid[r][c] != ' ')
                        DrawChar(grid[r][c], ox + c * CharW, y + r * LineH, ink[r][c]);

            // How it died, typed under the stone
            string cause = $"{g.Cause} at {g.Place}".ToLower();
            List<string> lines = Wrap(cause, ArtWidth);
            for (int i = 0; i < Math.Min(CauseLines, lines.Count); i++)
            {
                string line = lines[i];
                int lx = ox + (ArtWidth - line.Length) / 2 * CharW;
                int ly = y + (Art.Length + 1 + i) * LineH;
                for (int c = 0; c < line.Length; c++)
                    if (line[c] != ' ') DrawChar(line[c], lx + c * CharW, ly, Ink);
            }
        }

        /// <summary> One character, centered in its grid cell so the default font lines up like monospace. </summary>
        private static void DrawChar(char ch, int cellX, int cellY, Color color)
        {
            string s = ch.ToString();
            int w = Raylib.MeasureText(s, FontSize);
            Raylib.DrawText(s, cellX + (CharW - w) / 2, cellY, FontSize, color);
        }

        /// <summary> "n a m e" if it fits (like the sketch), otherwise "name", cut short if still too long. </summary>
        private static string Spaced(string name, int room)
        {
            string spaced = string.Join(' ', name.ToCharArray());
            if (spaced.Length <= room - 2) return spaced;
            return Fit(name, room - 2);
        }

        private static string Fit(string s, int room) => s.Length <= room ? s : s[..(room - 1)] + ".";

        private static void Center(char[][] grid, Color[][] ink, int row, int from, int to, string text, Color color)
            => Put(grid, ink, row, from + (to - from - text.Length) / 2, text, color);

        private static void Put(char[][] grid, Color[][] ink, int row, int col, string text, Color color)
        {
            for (int i = 0; i < text.Length && col + i < grid[row].Length; i++)
            {
                grid[row][col + i] = text[i];
                ink[row][col + i] = color;
            }
        }

        private static List<string> Wrap(string text, int width)
        {
            List<string> lines = new();
            string line = "";
            foreach (string word in text.Split(' '))
            {
                string attempt = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && attempt.Length > width) { lines.Add(line); line = word; }
                else line = attempt;
            }
            if (line.Length > 0) lines.Add(line);
            return lines;
        }
    }
}
