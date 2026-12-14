using Raylib_cs;
using System.Numerics;

namespace HorseClicker
{
    /// <summary>
    /// The first thing you see: one of your horses (big), the title, and
    /// Load Game / New Game / Stats / Achievements / Settings / Credits / Quit.
    /// Load and New both open the 6 save slots (see SaveSlots). New Game asks for a ranch name.
    /// The Game class shows this instead of the scenes until you pick Load or New.
    /// </summary>
    internal class TitleScreen
    {
        public const string Title = "My Multiple Horses";
        public const string Subtitle = "HorseClicker";

        public const string RepoUrl = "https://github.com/UnaRoberts/Horse_Clicker";
        public const string AsciiStudioUrl = "https://www.asciiart.eu/ascii-draw-studio"; // where we made our ASCII art

        public enum Choice { None, LoadGame, NewGame, Quit }

        private enum Panel { Main, Stats, Achievements, Settings, Credits, LoadSlots, NewSlots, ConfirmOverwrite, ConfirmDelete, NameRanch }
        private Panel panel = Panel.Main;
        private Panel deleteReturnsTo = Panel.LoadSlots; // the slot list the "Delete?" panel goes back to

        private readonly GameState?[] slots = new GameState?[SaveSlots.Count]; // what's in each slot (index 0 = slot 1)
        private GameState? mostRecent;  // the ranch you played last (Load button + Stats)
        private int pendingSlot = 1;    // slot picked for a new game or for deleting
        private string nameInput = "";  // the ranch name being typed
        private Horse? featured;        // the big horse on the right (null = default horse, no name)
        private float time;

        /// <summary> After Choice.LoadGame or Choice.NewGame: which save slot (1-6). </summary>
        public int ChosenSlot { get; private set; } = 1;

        /// <summary> After Choice.NewGame: the name the player gave their new ranch. </summary>
        public string NewRanchName { get; private set; } = "";

        /// <summary> Call whenever the title screen is shown, so the save slots are up to date. </summary>
        public void Refresh()
        {
            panel = Panel.Main;
            ReadSlots();
        }

        private void ReadSlots()
        {
            for (int i = 0; i < SaveSlots.Count; i++)
                slots[i] = SaveSlots.Peek(i + 1);
            mostRecent = slots.Where(s => s != null).OrderByDescending(s => s!.LastSaved).FirstOrDefault();

            // Show off a random horse from the ranch you played last. No saves (or no horses) = default Earth horse.
            featured = mostRecent != null && mostRecent.Horses.Count > 0
                ? mostRecent.Horses[Random.Shared.Next(mostRecent.Horses.Count)]
                : null;
        }

        public bool HasSave => slots.Any(s => s != null);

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
            Raylib.DrawText(Subtitle, left + 4, 142, 30, Art.AccentInk);
            Raylib.DrawLine(left, 186, left + 470, 186, Color.Black);

            return panel switch
            {
                Panel.Stats => DrawStats(left),
                Panel.Achievements => DrawAchievements(left),
                Panel.Settings => DrawSettings(left),
                Panel.Credits => DrawCredits(left),
                Panel.LoadSlots => DrawSlotList(left, forNew: false),
                Panel.NewSlots => DrawSlotList(left, forNew: true),
                Panel.ConfirmOverwrite => DrawConfirmOverwrite(left),
                Panel.ConfirmDelete => DrawConfirmDelete(left),
                Panel.NameRanch => DrawNameRanch(left),
                _ => DrawMainMenu(left),
            };
        }

        // ------------------------------------------------------------------ main menu
        private Choice DrawMainMenu(int left)
        {
            int w = 320, h = 50, gap = 10;
            int y = 210;

            string loadInfo = mostRecent == null
                ? "no saved ranches yet"
                : $"{slots.Count(s => s != null)}/{SaveSlots.Count} slots  -  last played: {mostRecent.RanchName}";
            if (UI.Button(new Rectangle(left, y, w, h), "Load Game", HasSave, 30, loadInfo))
                panel = Panel.LoadSlots;
            y += h + gap;

            if (UI.Button(new Rectangle(left, y, w, h), "New Game", true, 30))
                panel = Panel.NewSlots;
            y += h + gap;

            if (UI.Button(new Rectangle(left, y, w, h), "Stats", true, 30))
                panel = Panel.Stats;
            y += h + gap;

            if (UI.Button(new Rectangle(left, y, w, h), "Achievements", true, 30, $"{Achievements.UnlockedCount}/{Achievements.All.Length} unlocked"))
                panel = Panel.Achievements;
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

            if (mostRecent != null)
            {
                GameState s = mostRecent;
                int number = s.RunNumber > 0 ? s.RunNumber : Math.Max(1, RunHistory.RunsStarted);
                Raylib.DrawText($"Last played: {s.RanchName}  ({RunHistory.Label(number)})", left, y, 20, UI.Muted); y += 24;
                Raylib.DrawText($"Time {UI.Time(s.RunSeconds)}  -  Territories {s.TerritoriesConquered}/{Balance.Territories.Length}", left + 16, y, 20, Color.Black); y += 24;
                Raylib.DrawText($"Earned ${s.TotalEarned}  -  Lost {s.HorsesLost}  -  Killed {s.EnemiesKilled}", left + 16, y, 20, Color.Black); y += 24;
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
                string runName = run.RanchName.Length > 0 ? run.RanchName + "   " : run.Number > 0 ? RunHistory.Label(run.Number) + "   " : "";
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
                    tooltip = run.Horses.Select(h => $"{h.Name} - {h.Size} {h.Type.Label()}{(h.Survived ? "" : " (fell)")}")
                                        .Prepend($"{(run.Number > 0 ? RunHistory.Label(run.Number) : $"#{i + 1}")}{(run.RanchName.Length > 0 ? $" - {run.RanchName}" : "")}: {UI.Time(run.Seconds)}").ToArray();
                y += 48;
            }

            y += 6;
            if (UI.Button(new Rectangle(left, y, 160, 40), "Back", true, 20))
                panel = Panel.Main;

            if (tooltip != null) UI.Tooltip(tooltip, Input.MousePosition);
            return Choice.None;
        }

        /// <summary>
        /// Every achievement: unlocked ones show the date, locked ones show how close
        /// your last-played ranch is (progress bar) when they have a number to reach.
        /// </summary>
        private Choice DrawAchievements(int left)
        {
            int y = 206;
            Raylib.DrawText("Achievements", left, y, 30, Color.Black);
            string count = $"{Achievements.UnlockedCount}/{Achievements.All.Length} unlocked";
            Raylib.DrawText(count, left + 470 - Raylib.MeasureText(count, 20), y + 8, 20, UI.MoneyGreen);
            y += 44;

            int w = 470, h = 74;
            foreach (Achievement a in Achievements.All)
            {
                bool done = Achievements.IsUnlocked(a);
                Rectangle card = new(left, y, w, h);
                Raylib.DrawRectangleRec(card, done ? Color.White : new Color(246, 246, 246, 255));
                Raylib.DrawRectangleLinesEx(card, 2, done ? Color.Black : new Color(190, 190, 190, 255));

                // a little trophy: filled when unlocked, outline when not
                int tx = left + 14, ty = y + 14;
                Color cup = done ? Art.HayInk : new Color(190, 190, 190, 255);
                if (done) Raylib.DrawRectangle(tx, ty, 28, 22, cup);
                else Raylib.DrawRectangleLines(tx, ty, 28, 22, cup);
                Raylib.DrawRectangle(tx + 11, ty + 22, 6, 8, cup);
                Raylib.DrawRectangle(tx + 4, ty + 30, 20, 5, cup);

                Raylib.DrawText(a.Name, left + 58, y + 8, 20, done ? Color.Black : UI.Muted);
                Raylib.DrawText(a.Description, left + 58, y + 32, UI.SmallText, UI.Muted);

                if (done)
                {
                    string when = $"Unlocked {Achievements.UnlockedOn(a):MMM d, yyyy}";
                    Raylib.DrawText(when, left + 58, y + 50, UI.SmallText, UI.MoneyGreen);
                }
                else if (a.Progress != null && mostRecent != null)
                {
                    (double now, double goal) = a.Progress(mostRecent);
                    UI.Bar(new Rectangle(left + 58, y + 52, 220, 8), (float)Math.Clamp(now / goal, 0, 1), Art.HayInk);
                    Raylib.DrawText($"{Math.Min(now, goal):#,0} / {goal:#,0}", left + 286, y + 50, UI.SmallText, UI.Muted);
                }
                else
                {
                    Raylib.DrawText("Locked", left + 58, y + 50, UI.SmallText, UI.Muted);
                }
                y += h + 8;
            }

            y += 4;
            if (UI.Button(new Rectangle(left, y, 160, 40), "Back", true, 20))
                panel = Panel.Main;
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
            if (Toggle(left, ref y, w, "Tutorials", Settings.Tutorials, "pop-ups that walk you through a new game"))
            {
                Settings.Tutorials = !Settings.Tutorials;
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

        // ------------------------------------------------------------------ save slots
        private static string SlotSummary(GameState s) =>
            $"${s.Money}  -  {s.Horses.Count} horses  -  territories {s.TerritoriesConquered}/{Balance.Territories.Length}  -  {UI.Time(s.RunSeconds)}{(s.HasWon ? "  -  WON!" : "")}";

        /// <summary>
        /// The 6 save slots. Load: click a saved ranch to play it.
        /// New: click an empty slot (or a full one to start over there). Every saved ranch has a Delete button.
        /// </summary>
        private Choice DrawSlotList(int left, bool forNew)
        {
            int y = 198;
            Raylib.DrawText(forNew ? "New Game: pick a slot" : "Load Game", left, y, 30, Color.Black);
            y += 40;

            int w = 470, h = 52, gap = 6;
            for (int i = 0; i < SaveSlots.Count; i++)
            {
                int slot = i + 1;
                GameState? s = slots[i];
                bool clicked = UI.Button(new Rectangle(left, y, w, h), "", forNew || s != null);

                if (s != null)
                {
                    Raylib.DrawText($"{slot}. {s.RanchName}", left + 12, y + 7, 20, Color.Black);
                    Raylib.DrawText(SlotSummary(s), left + 12, y + 32, UI.SmallText, s.HasWon ? UI.MoneyGreen : UI.Muted);

                    // Checked after the slot itself, so clicking Delete doesn't also load the ranch
                    if (UI.Button(new Rectangle(left + w - 82, y + 11, 72, 30), "Delete", true, UI.SmallText))
                    {
                        pendingSlot = slot;
                        deleteReturnsTo = panel;
                        panel = Panel.ConfirmDelete;
                        clicked = false;
                    }
                }
                else
                {
                    Raylib.DrawText($"{slot}. Empty slot", left + 12, y + 7, 20, UI.Muted);
                    if (forNew) Raylib.DrawText("start a new ranch here", left + 12, y + 32, UI.SmallText, UI.MoneyGreen);
                }

                if (clicked)
                {
                    pendingSlot = slot;
                    if (!forNew)
                    {
                        ChosenSlot = slot;
                        return Choice.LoadGame;
                    }
                    if (s != null) panel = Panel.ConfirmOverwrite; // don't wipe a ranch by accident
                    else StartNaming();
                }
                y += h + gap;
            }

            y += 4;
            if (UI.Button(new Rectangle(left, y, 160, 40), "Back", true, 20))
                panel = Panel.Main;
            return Choice.None;
        }

        private Choice DrawConfirmOverwrite(int left)
        {
            GameState? s = slots[pendingSlot - 1];
            int y = 214;
            Raylib.DrawText($"Start over in slot {pendingSlot}?", left, y, 30, Color.Black);
            y += 44;
            Raylib.DrawText("This ranch will be erased:", left, y, 20, Toast.Bad);
            y += 28;
            if (s != null)
            {
                Raylib.DrawText(s.RanchName, left, y, 20, Color.Black);
                y += 24;
                Raylib.DrawText(SlotSummary(s), left, y, UI.SmallText, UI.Muted);
                y += 34;
            }

            if (UI.Button(new Rectangle(left, y, 220, 50), "Yes, start over", true, 20))
                StartNaming();
            if (UI.Button(new Rectangle(left + 236, y, 160, 50), "Cancel", true, 20))
                panel = Panel.NewSlots;
            return Choice.None;
        }

        private Choice DrawConfirmDelete(int left)
        {
            GameState? s = slots[pendingSlot - 1];
            int y = 214;
            Raylib.DrawText("Delete this ranch?", left, y, 30, Color.Black);
            y += 44;
            if (s != null)
            {
                Raylib.DrawText($"{pendingSlot}. {s.RanchName}", left, y, 20, Color.Black);
                y += 24;
                Raylib.DrawText(SlotSummary(s), left, y, UI.SmallText, UI.Muted);
                y += 24;
            }
            Raylib.DrawText("It will be gone forever!", left, y, 20, Toast.Bad);
            y += 24;
            Raylib.DrawText("(Your best times in Stats stay.)", left, y, UI.SmallText, UI.Muted);
            y += 30;

            if (UI.Button(new Rectangle(left, y, 220, 50), "Yes, delete it", true, 20))
            {
                string name = s?.RanchName ?? $"Slot {pendingSlot}";
                SaveSlots.Delete(pendingSlot);
                ReadSlots();
                Toast.Show($"Deleted {name}.", Toast.Info);
                panel = deleteReturnsTo == Panel.LoadSlots && !HasSave ? Panel.Main : deleteReturnsTo;
            }
            if (UI.Button(new Rectangle(left + 236, y, 160, 50), "Cancel", true, 20))
                panel = deleteReturnsTo;
            return Choice.None;
        }

        private void StartNaming()
        {
            nameInput = "";
            while (Raylib.GetCharPressed() > 0) { } // forget anything typed before this screen
            panel = Panel.NameRanch;
        }

        /// <summary> Type a name for the new ranch, then Start! (Enter works too). </summary>
        private Choice DrawNameRanch(int left)
        {
            int y = 206;
            Raylib.DrawText("Name your ranch", left, y, 30, Color.Black);
            y += 40;
            Raylib.DrawText($"Save slot {pendingSlot}", left, y, 20, UI.Muted);
            y += 32;

            // Typing (letters, numbers, spaces and punctuation the font can draw)
            for (int c = Raylib.GetCharPressed(); c > 0; c = Raylib.GetCharPressed())
                if (c >= ' ' && c < 127 && c != '|' && nameInput.Length < SaveSlots.MaxNameLength)
                    nameInput += (char)c;
            if (nameInput.Length > 0 &&
                (Raylib.IsKeyPressed(KeyboardKey.Backspace) || Raylib.IsKeyPressedRepeat(KeyboardKey.Backspace)))
                nameInput = nameInput[..^1];

            Rectangle box = new(left, y, 470, 54);
            Raylib.DrawRectangleRec(box, Color.White);
            Raylib.DrawRectangleLinesEx(box, 2, Color.Black);
            string shown = nameInput.Length > 0 ? nameInput : SaveSlots.DefaultName(pendingSlot);
            int size = Raylib.MeasureText(shown, 30) > box.Width - 34 ? 20 : 30; // long names shrink to fit
            Raylib.DrawText(shown, left + 14, y + (54 - size) / 2, size, nameInput.Length > 0 ? Color.Black : new Color(190, 190, 190, 255));
            if (time % 1f < 0.5f) // blinking cursor
            {
                int cursorX = left + 14 + (nameInput.Length > 0 ? Raylib.MeasureText(nameInput, size) + 3 : 0);
                Raylib.DrawRectangle(cursorX, y + (54 - size) / 2 - 2, 2, size + 4, Color.Black);
            }
            y += 62;
            Raylib.DrawText($"Up to {SaveSlots.MaxNameLength} letters. Leave it blank for \"{SaveSlots.DefaultName(pendingSlot)}\".", left, y, UI.SmallText, UI.Muted);
            y += 30;

            if (UI.Button(new Rectangle(left, y, 220, 50), "Start!", true, 30) ||
                Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.KpEnter))
            {
                ChosenSlot = pendingSlot;
                NewRanchName = SaveSlots.CleanName(nameInput, pendingSlot);
                return Choice.NewGame;
            }
            if (UI.Button(new Rectangle(left + 236, y, 160, 50), "Back", true, 20) || Raylib.IsKeyPressed(KeyboardKey.Escape))
                panel = Panel.NewSlots;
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
