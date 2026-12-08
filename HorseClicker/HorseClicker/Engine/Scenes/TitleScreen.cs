using Raylib_cs;
using System.Numerics;

namespace HorseClicker
{
    /// <summary>
    /// The first thing you see: one of your horses (big), the title, and
    /// Load Game / New Game / Settings / Credits / Quit.
    /// The Game class shows this instead of the scenes until you pick Load or New.
    /// </summary>
    internal class TitleScreen
    {
        public const string Title = "My Multiple Horses";
        public const string Subtitle = "HorseClicker";

        public const string RepoUrl = "https://github.com/UnaRoberts/Horse_Clicker";
        public const string AsciiStudioUrl = "https://www.asciiart.eu/ascii-draw-studio"; // where we made our ASCII art

        public enum Choice { None, LoadGame, NewGame, Quit }

        private enum Panel { Main, Stats, Settings, Credits, ConfirmNew }
        private Panel panel = Panel.Main;

        private GameState? savePreview; // what's in the save file (to show on the Load button)
        private Horse? featured;        // the big horse on the right (null = default horse, no name)
        private float time;

        /// <summary> Call whenever the title screen is shown, so the Load button is up to date. </summary>
        public void Refresh()
        {
            panel = Panel.Main;
            savePreview = LoadGameFile.Load(SaveButton.SavePath, applyOfflineProgress: false);

            // Show off a random horse from your pen. No save (or no horses) = default Earth horse.
            featured = savePreview != null && savePreview.Horses.Count > 0
                ? savePreview.Horses[Random.Shared.Next(savePreview.Horses.Count)]
                : null;
        }

        public bool HasSave => savePreview != null;

        public void Update(float deltaTime)
        {
            time += deltaTime;
        }

        /// <summary> Draws the screen and returns what the player picked this frame. </summary>
        public Choice Draw()
        {
            Raylib.DrawRectangle(0, 0, Game.ScreenWidth, Game.ScreenHeight, Color.White);
            DrawFeaturedHorse();

            // Title on the left
            int left = 70;
            float wobble = MathF.Sin(time * 2f) * 3f;
            Raylib.DrawText(Title, left, (int)(70 + wobble), 60, Color.Black);
            Raylib.DrawText(Subtitle, left + 4, 142, 30, Art.UnicornInk);
            Raylib.DrawLine(left, 186, left + 470, 186, Color.Black);

            return panel switch
            {
                Panel.Stats => DrawStats(left),
                Panel.Settings => DrawSettings(left),
                Panel.Credits => DrawCredits(left),
                Panel.ConfirmNew => DrawConfirmNew(left),
                _ => DrawMainMenu(left),
            };
        }

        // ------------------------------------------------------------------ main menu
        private Choice DrawMainMenu(int left)
        {
            int w = 320, h = 50, gap = 10;
            int y = 210;

            string loadInfo = savePreview == null
                ? "no saved ranch yet"
                : $"${savePreview.Money}  -  {savePreview.Horses.Count} horses  -  land {savePreview.TerritoriesConquered}/{Balance.Territories.Length}  -  {UI.Time(savePreview.RunSeconds)}";
            if (UI.Button(new Rectangle(left, y, w, h), "Load Game", HasSave, 30, loadInfo))
                return Choice.LoadGame;
            y += h + gap;

            if (UI.Button(new Rectangle(left, y, w, h), "New Game", true, 30))
            {
                if (HasSave) panel = Panel.ConfirmNew; // don't wipe a save by accident
                else return Choice.NewGame;
            }
            y += h + gap;

            if (UI.Button(new Rectangle(left, y, w, h), "Stats", true, 30))
                panel = Panel.Stats;
            y += h + gap;

            if (UI.Button(new Rectangle(left, y, w, h), "Settings", true, 30))
                panel = Panel.Settings;
            y += h + gap;

            if (UI.Button(new Rectangle(left, y, w, h), "Credits", true, 30))
                panel = Panel.Credits;
            y += h + gap;

            if (UI.Button(new Rectangle(left, y, w, 40), "Quit", true, 20))
                return Choice.Quit;

            return Choice.None;
        }

        // ------------------------------------------------------------------ panels
        /// <summary> Your current ranch + your fastest wins (and which horses rode in them). </summary>
        private Choice DrawStats(int left)
        {
            int y = 206;
            Raylib.DrawText("Your Stats", left, y, 30, Color.Black);
            y += 42;

            if (savePreview != null)
            {
                GameState s = savePreview;
                int number = s.RunNumber > 0 ? s.RunNumber : Math.Max(1, RunHistory.RunsStarted);
                Raylib.DrawText(RunHistory.Label(number), left, y, 20, UI.Muted); y += 24;
                Raylib.DrawText($"Time {UI.Time(s.RunSeconds)}  -  Land {s.TerritoriesConquered}/{Balance.Territories.Length}", left + 16, y, 20, Color.Black); y += 24;
                Raylib.DrawText($"Earned ${s.TotalEarned}  -  Horses lost {s.HorsesLost}", left + 16, y, 20, Color.Black); y += 24;
                Raylib.DrawText($"Races won {s.RacesWon}/{s.RacesRun}  -  Battles won {s.BattlesWon}", left + 16, y, 20, Color.Black); y += 32;
            }

            Raylib.DrawText("Best runs (New Game to winning)", left, y, 20, UI.Muted); y += 28;

            string[]? tooltip = null;
            List<Run> best = RunHistory.Best(5).ToList();
            if (best.Count == 0)
            {
                Raylib.DrawText("No wins yet!", left + 16, y, 20, Color.Black); y += 24;
                Raylib.DrawText("Win at The Glue Factory to set a time.", left + 16, y, 20, UI.Muted); y += 30;
            }

            for (int i = 0; i < best.Count; i++)
            {
                Run run = best[i];
                Rectangle row = new(left, y - 2, 530, 46);
                bool hover = Input.IsOver(row);
                if (hover) Raylib.DrawRectangleRec(row, UI.Hover);

                Raylib.DrawText($"#{i + 1}", left + 6, y, 20, Color.Black);
                Raylib.DrawText(UI.Time(run.Seconds), left + 50, y, 20, i == 0 ? UI.MoneyGreen : Color.Black);
                int survivors = run.Horses.Count(h => h.Survived);
                string runName = run.Number > 0 ? RunHistory.Label(run.Number) + "   " : "";
                string info = $"{runName}{run.Date:MMM d, yyyy}   {run.Horses.Count} horses, {survivors} came home";
                Raylib.DrawText(info, left + 150, y + 4, UI.SmallText, UI.Muted);

                // Little horses for everyone who rode in (grey = fell)
                int ix = left + 150;
                foreach (RunHorse h in run.Horses.Take(18))
                {
                    Texture2D tex = Art.HorseTexture(h.Type);
                    UI.PictureFit(tex, new Rectangle(ix, y + 18, 20, 18), h.Survived ? Art.HorseInk(h.Type) : new Color(190, 190, 190, 255), flip: true);
                    ix += 21;
                }

                if (hover)
                    tooltip = run.Horses.Select(h => $"{h.Name} - {h.Size} {h.Type}{(h.Survived ? "" : " (fell)")}")
                                        .Prepend($"{(run.Number > 0 ? RunHistory.Label(run.Number) : $"#{i + 1}")}: {UI.Time(run.Seconds)}").ToArray();
                y += 48;
            }

            y += 6;
            if (UI.Button(new Rectangle(left, y, 160, 40), "Back", true, 20))
                panel = Panel.Main;

            if (tooltip != null) UI.Tooltip(tooltip, Input.MousePosition);
            return Choice.None;
        }

        private Choice DrawSettings(int left)
        {
            int w = 420;
            int y = 214;
            Raylib.DrawText("Settings", left, y, 30, Color.Black);
            y += 46;

            if (Toggle(left, ref y, w, "Fullscreen", Settings.Fullscreen, "fills your whole screen"))
            {
                Settings.Fullscreen = !Settings.Fullscreen;
                Settings.ApplyFullscreen();
                Settings.Save();
            }
            if (Toggle(left, ref y, w, "Autosave", Settings.Autosave, "saves every 20 seconds while you play"))
            {
                Settings.Autosave = !Settings.Autosave;
                Settings.Save();
            }
            if (Toggle(left, ref y, w, "Confirm before selling", Settings.ConfirmSell, "click Sell twice to sell a horse"))
            {
                Settings.ConfirmSell = !Settings.ConfirmSell;
                Settings.Save();
            }
            if (Toggle(left, ref y, w, "Show FPS", Settings.ShowFps, "frames per second, top right"))
            {
                Settings.ShowFps = !Settings.ShowFps;
                Settings.Save();
            }

            y += 10;
            if (UI.Button(new Rectangle(left, y, 160, 44), "Back", true, 20))
                panel = Panel.Main;
            return Choice.None;
        }

        private static bool Toggle(int x, ref int y, int w, string label, bool on, string hint)
        {
            Rectangle r = new(x, y, w, 50);
            bool clicked = UI.Button(r, "", true, selected: on);
            Raylib.DrawText(label, x + 14, y + 8, 20, Color.Black);
            Raylib.DrawText(hint, x + 14, y + 32, UI.SmallText, UI.Muted);
            string state = on ? "ON" : "OFF";
            Raylib.DrawText(state, x + w - Raylib.MeasureText(state, 20) - 14, y + 15, 20, on ? UI.MoneyGreen : UI.Muted);
            y += 58;
            return clicked;
        }

        private Choice DrawCredits(int left)
        {
            int y = 206;
            Raylib.DrawText("Credits", left, y, 30, Color.Black);
            y += 42;

            Raylib.DrawText("Made by", left, y, 20, UI.Muted); y += 26;
            foreach (string name in new[] { "Grace Siegwald", "Una Roberts", "Logan Silvers" })
            {
                Raylib.DrawText(name, left + 16, y, 30, Color.Black);
                y += 34;
            }

            y += 12;
            Raylib.DrawText("Built with raylib-cs (C# / .NET 10)", left, y, 20, UI.Muted); y += 24;
            Raylib.DrawText("Coded with help from Claude Code & GitHub Copilot", left, y, 20, UI.Muted); y += 34;

            // Link buttons (open in your browser)
            int bw = 250, bh = 50;
            if (UI.Button(new Rectangle(left, y, bw, bh), "GitHub Repo", true, 20, "our source code"))
                Raylib.OpenURL(RepoUrl);
            if (UI.Button(new Rectangle(left + bw + 14, y, bw, bh), "ASCII Draw Studio", true, 20, "where we drew our art"))
                Raylib.OpenURL(AsciiStudioUrl);
            y += bh + 14;

            if (UI.Button(new Rectangle(left, y, 160, 40), "Back", true, 20))
                panel = Panel.Main;
            return Choice.None;
        }

        private Choice DrawConfirmNew(int left)
        {
            int y = 214;
            Raylib.DrawText("Start a new ranch?", left, y, 30, Color.Black);
            y += 44;
            Raylib.DrawText("Your saved ranch will be erased:", left, y, 20, Toast.Bad);
            y += 28;
            if (savePreview != null)
            {
                Raylib.DrawText($"${savePreview.Money}, {savePreview.Horses.Count} horses, land {savePreview.TerritoriesConquered}/{Balance.Territories.Length}", left, y, 20, Color.Black);
                y += 40;
            }

            if (UI.Button(new Rectangle(left, y, 220, 50), "Yes, start over", true, 20))
                return Choice.NewGame;
            if (UI.Button(new Rectangle(left + 236, y, 160, 50), "Cancel", true, 20))
                panel = Panel.Main;
            return Choice.None;
        }

        // ------------------------------------------------------------------ decoration
        private void DrawFeaturedHorse()
        {
            // Our normal horse art, scaled up HUGE and flipped to face the menu.
            // The head pokes up from the bottom-right corner; the body runs off the screen.
            HorseType type = featured?.Type ?? HorseType.Earth;
            Texture2D tex = Art.HorseTextureBig(type);
            float w = 1500;
            float h = w * tex.Height / tex.Width;
            float bob = MathF.Sin(time * 1.6f) * 6f;            // slow breathing
            float x = 610;                                       // left edge of the picture = the nose
            float y = Game.ScreenHeight - h * 0.62f + bob;      // about the top 60% (head + neck) is visible
            Raylib.BeginShaderMode(Art.SharpInk); // keeps the stretched ASCII crisp instead of grainy
            UI.Picture(tex, new Rectangle(x, y, w, h), Art.HorseInk(type), flip: true);
            Raylib.EndShaderMode();

            // Name tag in the top-right corner
            if (featured != null)
            {
                int right = Game.ScreenWidth - 24;
                Raylib.DrawText(featured.Name, right - Raylib.MeasureText(featured.Name, 30), 24, 30, Color.Black);
                string info = $"{featured.Description} - fitness {featured.Fitness}";
                Raylib.DrawText(info, right - Raylib.MeasureText(info, 20), 60, 20, UI.Muted);
            }
        }
    }
}
