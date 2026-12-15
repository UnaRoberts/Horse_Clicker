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
            Raylib.DrawRectangle(0, 0, Game.ScreenWidth, Game.ScreenHeight, UI.Background);
            DrawFeaturedHorse();

            // Title on the left
            int left = 70;
            float wobble = MathF.Sin(time * 2f) * 3f;
            Raylib.DrawText(Title, left, (int)(70 + wobble), 60, UI.Ink);
            Raylib.DrawText(Subtitle, left + 4, 142, 30, Art.AccentInk);
            Raylib.DrawLine(left, 186, left + 470, 186, UI.Ink);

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

            showDefaultHint = false;
            Rectangle achButton = new(left, y, w, h);
            if (Tutorial.AchievementTourActive) Tutorial.Point(achButton, "Check out your achievement!");
            if (UI.Button(achButton, "Achievements", true, 30, $"{Achievements.UnlockedCount}/{Achievements.All.Length} unlocked  -  themes"))
            {
                panel = Panel.Achievements;
                achScroll = 0;
            }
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
            Raylib.DrawText("Your Stats", left, y, 30, UI.Ink);
            y += 42;

            if (mostRecent != null)
            {
                GameState s = mostRecent;
                int number = s.RunNumber > 0 ? s.RunNumber : Math.Max(1, RunHistory.RunsStarted);
                Raylib.DrawText($"Last played: {s.RanchName}  ({RunHistory.Label(number)})", left, y, 20, UI.Muted); y += 24;
                Raylib.DrawText($"Time {UI.Time(s.RunSeconds)}  -  Territories {s.TerritoriesConquered}/{Balance.Territories.Length}", left + 16, y, 20, UI.Ink); y += 24;
                Raylib.DrawText($"Earned ${s.TotalEarned}  -  Lost {s.HorsesLost}  -  Killed {s.EnemiesKilled}", left + 16, y, 20, UI.Ink); y += 24;
                Raylib.DrawText($"Races won {s.RacesWon}/{s.RacesRun}  -  Battles won {s.BattlesWon}", left + 16, y, 20, UI.Ink); y += 32;
            }

            Raylib.DrawText("Best runs (New Game to winning)", left, y, 20, UI.Muted); y += 28;

            string[]? tooltip = null;
            List<Run> best = RunHistory.Best(5).ToList();
            if (best.Count == 0)
            {
                Raylib.DrawText("No wins yet!", left + 16, y, 20, UI.Ink); y += 24;
                Raylib.DrawText("Win at The Glue Factory to set a time.", left + 16, y, 20, UI.Muted); y += 30;
            }

            for (int i = 0; i < best.Count; i++)
            {
                Run run = best[i];
                Rectangle row = new(left, y - 2, 530, 46);
                bool hover = Input.IsOver(row);
                if (hover) Raylib.DrawRectangleRec(row, UI.Hover);

                Raylib.DrawText($"#{i + 1}", left + 6, y, 20, UI.Ink);
                Raylib.DrawText(UI.Time(run.Seconds), left + 50, y, 20, i == 0 ? UI.MoneyGreen : UI.Ink);
                int survivors = run.Horses.Count(h => h.Survived);
                string runName = run.RanchName.Length > 0 ? run.RanchName + "   " : run.Number > 0 ? RunHistory.Label(run.Number) + "   " : "";
                string info = $"{runName}{run.Date:MMM d, yyyy}   {run.Horses.Count} horses, {survivors} came home";
                Raylib.DrawText(info, left + 150, y + 4, UI.SmallText, UI.Muted);

                // Little horses for everyone who rode in (grey = fell)
                int ix = left + 150;
                foreach (RunHorse h in run.Horses.Take(18))
                {
                    Texture2D tex = Art.HorseTexture(h.Type);
                    UI.PictureFit(tex, new Rectangle(ix, y + 18, 20, 18), h.Survived ? Art.HorseInk(h.Type) : UI.Shade(65/255f), flip: true);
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
        /// Every achievement: unlocked ones show the date and the colour theme they earned (with a Use button),
        /// locked ones show how close your last-played ranch is. Their themes stay a secret until unlocked.
        /// The list scrolls with the mouse wheel.
        /// </summary>
        private Choice DrawAchievements(int left)
        {
            int y = 198;
            int w = 500;
            Raylib.DrawText("Achievements", left, y, 30, UI.Ink);
            string count = $"{Achievements.UnlockedCount}/{Achievements.All.Length} unlocked";
            Raylib.DrawText(count, left + w - Raylib.MeasureText(count, 20), y + 8, 20, UI.MoneyGreen);
            y += 38;

            // Current theme + a way back to Default
            Raylib.DrawText("Theme:", left, y + 9, 20, UI.Muted);
            int tx = left + Raylib.MeasureText("Theme:", 20) + 8;
            Raylib.DrawText(Theme.Current.Name, tx, y + 9, 20, UI.Ink);
            tx += Raylib.MeasureText(Theme.Current.Name, 20) + 10;
            SettingsPanel.Swatches(Theme.Current, tx, y + 12, 12);
            bool isDefault = Theme.Current == Theme.Default;
            Rectangle useDefault = new(left + w - 150, y, 150, 36);
            if (UI.Button(useDefault, isDefault ? "Using Default" : "Use Default", !isDefault, 20))
                Theme.Use(Theme.Default);
            // Tutorial: right after picking a theme, show that Default is always one click away
            if (showDefaultHint && !isDefault) Tutorial.Point(useDefault, "Change back to Default anytime");
            pointedAtTheme = false;
            y += 46;

            const int h = 74, gap = 8;
            Rectangle list = new(left, y, w + 4, Game.ScreenHeight - 60 - y);
            int contentH = Achievements.All.Length * (h + gap) - gap;
            if (Input.IsOver(list)) achScroll -= Input.Wheel * 40;
            achScroll = Math.Clamp(achScroll, 0, MathF.Max(0, contentH - list.Height));

            UI.BeginClip(list);
            int ry = (int)(y - achScroll);
            foreach (Achievement a in Achievements.All)
            {
                if (ry + h >= list.Y && ry <= list.Y + list.Height)
                    DrawAchievementRow(a, left, ry, w, h, list);
                ry += h + gap;
            }
            UI.EndClip();

            // a little scroll bar when the list doesn't fit
            if (contentH > list.Height)
            {
                float frac = list.Height / contentH;
                float barH = list.Height * frac;
                float barY = list.Y + (list.Height - barH) * (achScroll / (contentH - list.Height));
                Raylib.DrawRectangle((int)(list.X + list.Width + 4), (int)barY, 4, (int)barH, UI.Muted);
            }

            if (UI.Button(new Rectangle(left, Game.ScreenHeight - 52, 160, 40), "Back", true, 20))
                panel = Panel.Main;
            return Choice.None;
        }

        private float achScroll;
        private bool showDefaultHint;  // tutorial: just picked a theme, point at "Use Default"
        private bool pointedAtTheme;   // tutorial: only one "Pick a theme!" pointer per frame

        private void DrawAchievementRow(Achievement a, int left, int y, int w, int h, Rectangle list)
        {
            bool done = Achievements.IsUnlocked(a);
            Rectangle card = new(left, y, w, h);
            Raylib.DrawRectangleRec(card, done ? UI.Background : UI.Shade(9 / 255f));
            Raylib.DrawRectangleLinesEx(card, 2, done ? UI.Ink : UI.Shade(65 / 255f));

            // a little trophy: filled when unlocked, outline when not
            int tx = left + 14, ty = y + 14;
            Color cup = done ? Art.HayInk : UI.Shade(65 / 255f);
            if (done) Raylib.DrawRectangle(tx, ty, 28, 22, cup);
            else Raylib.DrawRectangleLines(tx, ty, 28, 22, cup);
            Raylib.DrawRectangle(tx + 11, ty + 22, 6, 8, cup);
            Raylib.DrawRectangle(tx + 4, ty + 30, 20, 5, cup);

            Raylib.DrawText(a.Name, left + 58, y + 8, 20, done ? UI.Ink : UI.Muted);
            Raylib.DrawText(a.Description, left + 58, y + 32, UI.SmallText, UI.Muted);

            Theme? theme = Theme.ForAchievement(a);
            if (done)
            {
                string when = $"Unlocked {Achievements.UnlockedOn(a):MMM d, yyyy}";
                Raylib.DrawText(when, left + 58, y + 52, UI.SmallText, UI.MoneyGreen);
                if (theme != null)
                {
                    // the theme it earned: name, colours and a Use button
                    int wx = left + 58 + Raylib.MeasureText(when, UI.SmallText) + 14;
                    Raylib.DrawText($"Theme: {theme.Name}", wx, y + 52, UI.SmallText, UI.Ink);
                    SettingsPanel.Swatches(theme, wx + Raylib.MeasureText($"Theme: {theme.Name}", UI.SmallText) + 8, y + 53, 9);

                    bool inUse = Theme.Current == theme;
                    Rectangle use = new(left + w - 104, y + 8, 94, 30);
                    bool visible = use.Y >= list.Y && use.Y + use.Height <= list.Y + list.Height; // no clicks on the cut-off part
                    if (Tutorial.AchievementTourActive && !inUse && visible && !pointedAtTheme)
                    {
                        Tutorial.Point(use, "Pick a theme!");
                        pointedAtTheme = true;
                    }
                    if (UI.Button(use, inUse ? "In use" : "Use theme", !inUse, UI.SmallText + 2, selected: inUse) && visible)
                    {
                        Theme.Use(theme);
                        if (Tutorial.AchievementTourActive) showDefaultHint = true;
                        Tutorial.AchievementThemePicked();
                    }
                }
            }
            else
            {
                if (a.Progress != null && mostRecent != null)
                {
                    (double now, double goal) = a.Progress(mostRecent);
                    UI.Bar(new Rectangle(left + 58, y + 54, 200, 8), (float)Math.Clamp(now / goal, 0, 1), Art.HayInk);
                    Raylib.DrawText($"{Math.Min(now, goal):#,0} / {goal:#,0}", left + 266, y + 52, UI.SmallText, UI.Muted);
                }
                else
                {
                    Raylib.DrawText("Locked", left + 58, y + 52, UI.SmallText, UI.Muted);
                }
                if (theme != null)
                {
                    const string secret = "Unlocks a secret theme";
                    Raylib.DrawText(secret, left + w - Raylib.MeasureText(secret, UI.SmallText) - 10, y + 10, UI.SmallText, UI.Muted);
                }
            }
        }

        private Choice DrawSettings(int left)
        {
            int w = 440;
            int y = 200;
            Raylib.DrawText("Settings", left, y, 30, UI.Ink);
            y += 40;
            SettingsPanel.Draw(left, y, w);
            y += SettingsPanel.Height + 2;
            if (UI.Button(new Rectangle(left, y, 160, 40), "Back", true, 20))
                panel = Panel.Main;
            return Choice.None;
        }

        private Choice DrawCredits(int left)
        {
            int y = 206;
            Raylib.DrawText("Credits", left, y, 30, UI.Ink);
            y += 42;

            Raylib.DrawText("Made by", left, y, 20, UI.Muted); y += 26;
            foreach (string name in new[] { "Grace Siegwald", "Una Roberts", "Logan Silvers" })
            {
                Raylib.DrawText(name, left + 16, y, 30, UI.Ink);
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
            Raylib.DrawText(forNew ? "New Game: pick a slot" : "Load Game", left, y, 30, UI.Ink);
            y += 40;

            int w = 470, h = 52, gap = 6;
            for (int i = 0; i < SaveSlots.Count; i++)
            {
                int slot = i + 1;
                GameState? s = slots[i];
                bool clicked = UI.Button(new Rectangle(left, y, w, h), "", forNew || s != null);

                if (s != null)
                {
                    Raylib.DrawText($"{slot}. {s.RanchName}", left + 12, y + 7, 20, UI.Ink);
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
            Raylib.DrawText($"Start over in slot {pendingSlot}?", left, y, 30, UI.Ink);
            y += 44;
            Raylib.DrawText("This ranch will be erased:", left, y, 20, Toast.Bad);
            y += 28;
            if (s != null)
            {
                Raylib.DrawText(s.RanchName, left, y, 20, UI.Ink);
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
            Raylib.DrawText("Delete this ranch?", left, y, 30, UI.Ink);
            y += 44;
            if (s != null)
            {
                Raylib.DrawText($"{pendingSlot}. {s.RanchName}", left, y, 20, UI.Ink);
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
            Raylib.DrawText("Name your ranch", left, y, 30, UI.Ink);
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
            Raylib.DrawRectangleRec(box, UI.Background);
            Raylib.DrawRectangleLinesEx(box, 2, UI.Ink);
            string shown = nameInput.Length > 0 ? nameInput : SaveSlots.DefaultName(pendingSlot);
            int size = Raylib.MeasureText(shown, 30) > box.Width - 34 ? 20 : 30; // long names shrink to fit
            Raylib.DrawText(shown, left + 14, y + (54 - size) / 2, size, nameInput.Length > 0 ? UI.Ink : UI.Shade(65/255f));
            if (time % 1f < 0.5f) // blinking cursor
            {
                int cursorX = left + 14 + (nameInput.Length > 0 ? Raylib.MeasureText(nameInput, size) + 3 : 0);
                Raylib.DrawRectangle(cursorX, y + (54 - size) / 2 - 2, 2, size + 4, UI.Ink);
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
                Raylib.DrawText(featured.Name, right - Raylib.MeasureText(featured.Name, 30), 24, 30, UI.Ink);
                string info = $"{featured.Description} - fitness {featured.Fitness}";
                Raylib.DrawText(info, right - Raylib.MeasureText(info, 20), 60, 20, UI.Muted);
            }
        }
    }
}
