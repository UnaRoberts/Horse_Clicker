using Raylib_cs;

namespace HorseClicker
{
    /// <summary>
    /// The settings list (toggles + theme). Shared by the title screen's Settings
    /// and the in-game pause menu's Settings, so they can never disagree.
    /// </summary>
    public static class SettingsPanel
    {
        public const int RowHeight = 46, RowStep = 52;
        public const int Rows = 6;
        public static int Height => Rows * RowStep;

        /// <summary> Draws every setting from (x, y) down, w wide. Changes are saved straight away. </summary>
        public static void Draw(int x, int y, int w)
        {
            if (Toggle(x, ref y, w, "Fullscreen", Settings.Fullscreen, "fills your whole screen"))
            {
                Settings.Fullscreen = !Settings.Fullscreen;
                Settings.ApplyFullscreen();
                Settings.Save();
            }
            if (Toggle(x, ref y, w, "Autosave", Settings.Autosave, "saves every 20 seconds while you play"))
            {
                Settings.Autosave = !Settings.Autosave;
                Settings.Save();
            }
            if (Toggle(x, ref y, w, "Confirm before selling", Settings.ConfirmSell, "click Sell twice to sell a horse"))
            {
                Settings.ConfirmSell = !Settings.ConfirmSell;
                Settings.Save();
            }
            if (Toggle(x, ref y, w, "Show FPS", Settings.ShowFps, "frames per second, in the corner"))
            {
                Settings.ShowFps = !Settings.ShowFps;
                Settings.Save();
            }
            if (Toggle(x, ref y, w, "Tutorials", Settings.Tutorials, "pop-ups that walk you through a new game"))
            {
                Settings.Tutorials = !Settings.Tutorials;
                Settings.Save();
            }
            ThemeRow(x, ref y, w);
        }

        /// <summary> Click to step through the themes you've unlocked (Default is always one of them). </summary>
        private static void ThemeRow(int x, ref int y, int w)
        {
            List<Theme> mine = Theme.All.Where(Theme.IsUnlocked).ToList();
            Rectangle r = new(x, y, w, RowHeight);
            bool clicked = UI.Button(r, "", mine.Count > 1);
            Raylib.DrawText("Theme", x + 14, y + 6, 20, UI.Ink);
            string hint = mine.Count > 1 ? "click to switch, or pick one in Achievements" : "unlock achievements to earn more themes";
            Raylib.DrawText(hint, x + 14, y + 29, UI.SmallText, UI.Muted);
            string name = Theme.Current.Name;
            int nw = Raylib.MeasureText(name, 20);
            Raylib.DrawText(name, x + w - nw - 14, y + 13, 20, UI.Ink);
            Swatches(Theme.Current, x + w - nw - 14 - 5 * 12 - 10, y + 17, 10);
            if (clicked)
            {
                int i = mine.IndexOf(Theme.Current);
                Theme.Use(mine[(i + 1) % mine.Count]);
            }
            y += RowStep;
        }

        /// <summary> A theme's colours as a row of little squares (the default theme shows its paper, ink and accent). </summary>
        public static void Swatches(Theme t, int x, int y, int size)
        {
            Color[] colours = t.Swatch.Length > 0 ? t.Swatch : new[] { t.Background, t.Ink, t.Accent, t.Good, t.Bad };
            for (int i = 0; i < colours.Length; i++)
            {
                Raylib.DrawRectangle(x + i * (size + 2), y, size, size, colours[i]);
                Raylib.DrawRectangleLines(x + i * (size + 2), y, size, size, UI.Ink);
            }
        }

        private static bool Toggle(int x, ref int y, int w, string label, bool on, string hint)
        {
            Rectangle r = new(x, y, w, RowHeight);
            bool clicked = UI.Button(r, "", true, selected: on);
            Raylib.DrawText(label, x + 14, y + 6, 20, UI.Ink);
            Raylib.DrawText(hint, x + 14, y + 29, UI.SmallText, UI.Muted);
            string state = on ? "ON" : "OFF";
            Raylib.DrawText(state, x + w - Raylib.MeasureText(state, 20) - 14, y + 13, 20, on ? UI.MoneyGreen : UI.Muted);
            y += RowStep;
            return clicked;
        }
    }
}
