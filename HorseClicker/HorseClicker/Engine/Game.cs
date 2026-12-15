using Raylib_cs;

namespace HorseClicker
{
    /// <summary>
    /// Do not put one billion things in here,
    /// The game: starts on the title screen, then runs the current scene, sidebar and pop-ups.
    /// </summary>
    internal class Game
    {
        // The game is always drawn on a 1100 x 660 canvas. Program.cs stretches it to fit the window,
        // so ALWAYS use these instead of Raylib.GetScreenWidth()/GetScreenHeight() for layout.
        public const int ScreenWidth = 1100;
        public const int ScreenHeight = 660;

        public bool QuitRequested { get; private set; }

        private readonly TitleScreen title = new();
        private bool onTitle = true;       // title screen showing (no saving, no ticking)
        private SceneManager scenes;       // the scenes in the game
        private Sidebar sidebar;
        private float autosaveTimer = AutosaveSeconds;
        private const float AutosaveSeconds = 20f;
        private bool showVictory;
        private float victoryDelay;                 // counts up after the winning battle
        private const float VictoryDelaySeconds = 2f; // let the "conquered" banner show first
        private bool paused;               // Esc: pause menu (the game stops ticking)
        private bool showSettings;         // the Settings window, opened from the pause menu
        private bool showGraveyard;        // the graveyard window (from the pause menu or the sidebar's "Dead" row)
        private float graveScroll;

        public Game()
        {
            Console.Title = TitleScreen.Title;
            Art.LoadAll();
            Settings.Load();
            RunHistory.Load();
            Achievements.Load();
            Theme.ApplySaved(); // needs Settings + Achievements (a locked theme falls back to Default)
            SaveSlots.MigrateOldSave(); // an old single save.txt becomes slot 1
            Settings.ApplyFullscreen();

            scenes = new SceneManager();
            sidebar = new Sidebar(scenes);
            title.Refresh();
        }

        // ------------------------------------------------------------------ title <-> playing
        private void StartPlaying(GameState state)
        {
            GameState.Current = state;
            Toast.Clear();
            FloatingText.Clear();
            Tutorial.Reset();

            // Fresh scenes so nothing from an older game (picked horses, old races) hangs around
            scenes = new SceneManager();
            sidebar = new Sidebar(scenes);
            scenes.ChangeScene(SceneId.Pen);

            showVictory = false;
            victoryDelay = 0;
            paused = false;
            showSettings = false;
            showGraveyard = false;
            autosaveTimer = AutosaveSeconds;
            onTitle = false;
        }

        private void HandleTitleChoice(TitleScreen.Choice choice)
        {
            switch (choice)
            {
                case TitleScreen.Choice.LoadGame:
                    SaveSlots.Current = title.ChosenSlot;
                    GameState? saved = SaveSlots.Load(SaveSlots.Current);
                    if (saved == null)
                    {
                        Toast.Show("Couldn't load that save :(", Toast.Bad);
                        title.Refresh();
                        return;
                    }
                    if (saved.RunNumber == 0) saved.RunNumber = RunHistory.NumberForOldSave();
                    StartPlaying(saved);
                    // LoadGameFile may have queued an "offline hay" message; show it after Toast.Clear()
                    if (LoadGameFile.LastOfflineMessage != null) Toast.Show(LoadGameFile.LastOfflineMessage, Toast.Good);
                    Toast.Show($"Welcome back to {saved.RanchName}!", Toast.Good);
                    break;

                case TitleScreen.Choice.NewGame:
                    SaveSlots.Current = title.ChosenSlot;
                    StartNewGame(title.NewRanchName);
                    break;

                case TitleScreen.Choice.Quit:
                    QuitRequested = true;
                    break;
            }
        }

        /// <summary>
        /// Starts a brand-new ranch in the current save slot, wiping whatever was there
        /// (title screen "New Game", or "Play again" after winning).
        /// </summary>
        private void StartNewGame(string ranchName)
        {
            RestartGameButton.Restart(); // wipes the slot's old save, makes a new GameState
            GameState.Current.RanchName = ranchName;
            GameState.Current.RunNumber = RunHistory.StartNewRun();
            GameState.Current.TutorialsOff = !Settings.Tutorials; // Settings > Tutorials
            StartPlaying(GameState.Current);
            Toast.Show($"Welcome to {ranchName}! Buy your first horse ->", Toast.Good);
            SaveButton.Save(GameState.Current);
        }

        /// <summary> Sidebar "Menu" button: save and go back to the title screen. </summary>
        private void ReturnToTitle()
        {
            scenes.CurrentScene.OnExit(); // e.g. a battle in progress counts as a retreat
            paused = false;
            showSettings = false;
            showGraveyard = false;
            SaveButton.Save(GameState.Current);
            Toast.Clear();
            FloatingText.Clear();
            Tutorial.Reset(); // an unread tutorial pop-up shows again next time
            onTitle = true;
            title.Refresh();
        }

        // ------------------------------------------------------------------ loop
        public void Update()
        {
            float deltaTime = MathF.Min(Raylib.GetFrameTime(), 0.1f); // don't jump ahead after a lag spike

            Toast.Update(deltaTime);
            FloatingText.Update(deltaTime);

#if DEBUG
            // Testing (Debug builds only): F8 = unlock every achievement, so every theme can be tried
            if (Raylib.IsKeyPressed(KeyboardKey.F8))
            {
                Achievements.DebugUnlockAll();
                Toast.Show("DEBUG: every achievement unlocked", Toast.Info);
            }
#endif

            if (onTitle)
            {
                title.Update(deltaTime);
                return;
            }

            GameState state = GameState.Current;

            // Keyboard: Ctrl+S saves, Esc pauses (or closes the graveyard / pause menu)
            bool ctrl = Raylib.IsKeyDown(KeyboardKey.LeftControl) || Raylib.IsKeyDown(KeyboardKey.RightControl);
            if (ctrl && Raylib.IsKeyPressed(KeyboardKey.S))
                SaveButton.Save(state, announce: true);
            if (Raylib.IsKeyPressed(KeyboardKey.Escape) && !showVictory)
            {
                if (Tutorial.IsShowing && !paused && !showGraveyard) Tutorial.Dismiss(state); // Esc = "Got it!"
                else if (showGraveyard) showGraveyard = false;
                else if (showSettings) showSettings = false; // back to the pause menu
                else paused = !paused;
            }
            if (sidebar.GraveyardRequested)
            {
                sidebar.GraveyardRequested = false;
                OpenGraveyard();
            }
            if (paused || showGraveyard) return; // everything stands still (the run clock too)

            state.Tick(deltaTime);
            Achievements.Check(state);

            // You won! Show the big pop-up a moment after the winning battle ends
            if (state.HasWon && !state.HasSeenVictory && !showVictory)
            {
                victoryDelay += deltaTime;
                if (victoryDelay >= VictoryDelaySeconds) showVictory = true;
            }

            if (showVictory) return; // the pop-up blocks everything else
            if (state.AutoRaceNeedingDecision != null) return; // so does "your auto-racer is exhausted"

            // New-game tutorials: a pop-up the first time something comes up (it blocks the game until closed)
            Tutorial.Check(state, scenes.CurrentId);
            if (Tutorial.IsShowing) return;

            sidebar.Update(deltaTime);
            scenes.Update(deltaTime); // update the current scene

            autosaveTimer -= deltaTime;
            if (autosaveTimer <= 0)
            {
                autosaveTimer = AutosaveSeconds;
                if (Settings.Autosave) SaveButton.Save(state);
            }

#if DEBUG
            // Testing cheats (only in Debug builds): F9 = +$1000, F10 = +100 hay, F11 = conquer next territory, F12 = unlock auto-race
            if (Raylib.IsKeyPressed(KeyboardKey.F9)) state.Earn(1000);
            if (Raylib.IsKeyPressed(KeyboardKey.F10)) state.AddHay(100);
            if (Raylib.IsKeyPressed(KeyboardKey.F11) && !state.HasWon) state.TerritoriesConquered++;
            if (Raylib.IsKeyPressed(KeyboardKey.F12)) Array.Fill(state.LeaguesWon, true); // F12 = unlock auto-race
#endif
        }

        public void Draw()
        {
            UI.BeginFrameCursor();
            Tutorial.BeginFrame(); // scenes ask for this frame's "click here" pointers while they draw
            // Pop-ups switch this on for themselves each frame. The victory and "exhausted" pop-ups block the whole game.
            UI.Blocked = !onTitle && (showVictory || paused || showGraveyard || GameState.Current.AutoRaceNeedingDecision != null || Tutorial.IsShowing);

            if (onTitle)
            {
                TitleScreen.Choice choice = title.Draw();
                Toast.Draw(Game.ScreenWidth / 2);
                Tutorial.DrawPointers(); // first-achievement tour: Achievements -> pick a theme
                if (Settings.ShowFps) Raylib.DrawFPS(Game.ScreenWidth - 90, 8);
                UI.ApplyCursor();
                HandleTitleChoice(choice);
                return;
            }

            scenes.Draw(); // draw the current scene
            sidebar.Draw();
            Tutorial.PointToMenu(GameState.Current);
            FloatingText.Draw();
            Toast.Draw(scenes.CurrentScene.ToastCenterX);
            if (!UI.Blocked) Tutorial.DrawPointers(); // on top of the toasts so they're never hidden

            if (showVictory) DrawVictory();
            else if (GameState.Current.AutoRaceNeedingDecision is AutoRace tired && !paused && !showGraveyard) DrawExhausted(tired);
            else if (Tutorial.IsShowing && !paused && !showGraveyard) Tutorial.Draw(GameState.Current);
            if (showGraveyard) DrawGraveyard();
            else if (paused && showSettings) DrawSettingsWindow();
            else if (paused) DrawPause();
            if (Settings.ShowFps) Raylib.DrawFPS(Game.ScreenWidth - 90, Game.ScreenHeight - 24);
            UI.ApplyCursor();

            if (sidebar.MenuRequested)
            {
                sidebar.MenuRequested = false;
                ReturnToTitle();
            }
        }

        public void Shutdown()
        {
            // Only save if a game is actually running (the title screen must never overwrite your save)
            if (!onTitle) SaveButton.Save(GameState.Current);
        }

        /// <summary>
        /// The auto-racer finished a race but no stablehand could bring its snack (none hired, or not enough hay).
        /// Pull it out, or keep racing it exhausted: every exhausted race has a 50% chance it dies.
        /// </summary>
        private void DrawExhausted(AutoRace auto)
        {
            GameState s = GameState.Current;
            Horse? horse = auto.Horse;
            if (horse == null) return;
            UI.Blocked = false; // this pop-up's own buttons must work

            int w = Game.ScreenWidth, h = Game.ScreenHeight, cx = w / 2;
            Raylib.DrawRectangle(0, 0, w, h, new Color(0, 0, 0, 150));
            Rectangle box = new(cx - 300, h / 2 - 170, 600, 340);
            Raylib.DrawRectangleRec(box, UI.Paper);
            Raylib.DrawRectangleLinesEx(box, 3, UI.Ink);

            int y = (int)box.Y + 22;
            UI.TextCentered($"{horse.Name} is EXHAUSTED!", cx, y, 40, Toast.Bad); y += 54;
            UI.TextCentered($"It finished {AutoRace.Ordinal(auto.LastPlace)} in the {Balance.Leagues[auto.League].Name},", cx, y, 20, UI.Ink); y += 24;
            UI.TextCentered("but no stablehand could bring its snack.", cx, y, 20, UI.Ink); y += 30;
            string why = s.Stablehands.Count == 0
                ? "You don't have any stablehands. Hire one in the Hands tab."
                : $"It needs {auto.SnackCost} hay and you only have {(int)s.Hay}.";
            UI.TextCentered(why, cx, y, UI.SmallText, UI.Muted); y += 30;
            UI.TextCentered($"If it keeps racing exhausted, each race has a {Balance.AutoRaceDeathChance:0%} chance it DIES.", cx, y, 20, Toast.Bad); y += 26;
            UI.TextCentered("Pull it out and it rests safely in the pen.", cx, y, UI.SmallText, UI.Muted);

            float by = box.Y + box.Height - 66;
            if (UI.Button(new Rectangle(cx - 250, by, 240, 48), "Pull it out", true, 20, "safe: back to the pen"))
                auto.PullOut($"{horse.Name} came home to rest. Phew.");
            if (UI.Button(new Rectangle(cx + 10, by, 240, 48), "Keep racing", true, 20, $"{Balance.AutoRaceDeathChance:0%} death each race"))
                auto.KeepRacing();
        }

        // ------------------------------------------------------------------ pause menu (Esc)
        private void DrawPause()
        {
            UI.Blocked = false; // this pop-up's own buttons must work
            int w = Game.ScreenWidth, h = Game.ScreenHeight, cx = w / 2;
            Raylib.DrawRectangle(0, 0, w, h, new Color(0, 0, 0, 150));
            Rectangle box = new(cx - 170, h / 2 - 220, 340, 440);
            Raylib.DrawRectangleRec(box, UI.Paper);
            Raylib.DrawRectangleLinesEx(box, 3, UI.Ink);

            int y = (int)box.Y + 20;
            UI.TextCentered("Paused", cx, y, 40, UI.Ink); y += 48;
            UI.TextCentered("Esc: resume    Ctrl+S: save", cx, y, UI.SmallText, UI.Muted); y += 26;

            int bw = 260, bh = 50, bx = cx - bw / 2;
            if (UI.Button(new Rectangle(bx, y, bw, bh), "Resume", true, 30)) paused = false;
            y += bh + 10;
            if (UI.Button(new Rectangle(bx, y, bw, bh), "Save", true, 30)) SaveButton.Save(GameState.Current, announce: true);
            y += bh + 10;
            if (UI.Button(new Rectangle(bx, y, bw, bh), "Graveyard", true, 30, $"{GameState.Current.Graveyard.Count} fallen")) OpenGraveyard();
            y += bh + 10;
            if (UI.Button(new Rectangle(bx, y, bw, bh), "Settings", true, 30)) showSettings = true;
            y += bh + 10;
            if (UI.Button(new Rectangle(bx, y, bw, bh), "Main Menu", true, 30, "saves first")) ReturnToTitle();
        }

        /// <summary> Pause menu > Settings: the same settings as the title screen, without leaving your game. </summary>
        private void DrawSettingsWindow()
        {
            UI.Blocked = false; // this window's own buttons must work
            int w = Game.ScreenWidth, h = Game.ScreenHeight, cx = w / 2;
            Raylib.DrawRectangle(0, 0, w, h, new Color(0, 0, 0, 150));
            int rowsW = 440;
            Rectangle box = new(cx - rowsW / 2 - 24, h / 2 - 220, rowsW + 48, 440);
            Raylib.DrawRectangleRec(box, UI.Paper);
            Raylib.DrawRectangleLinesEx(box, 3, UI.Ink);

            int y = (int)box.Y + 16;
            UI.TextCentered("Settings", cx, y, 40, UI.Ink); y += 50;
            SettingsPanel.Draw(cx - rowsW / 2, y, rowsW);
            y += SettingsPanel.Height + 4;
            if (UI.Button(new Rectangle(cx - 80, y, 160, 40), "Back", true, 20)) showSettings = false;
        }

        // ------------------------------------------------------------------ graveyard
        private void OpenGraveyard()
        {
            showGraveyard = true;
            graveScroll = 0;
        }

        /// <summary> Every horse that died on this ranch: name, type, size, where and how. Newest first. </summary>
        private void DrawGraveyard()
        {
            UI.Blocked = false; // this window's own buttons must work
            GameState s = GameState.Current;
            int w = Game.ScreenWidth, h = Game.ScreenHeight, cx = w / 2;
            Raylib.DrawRectangle(0, 0, w, h, new Color(0, 0, 0, 150));
            Rectangle box = new(cx - 400, 40, 800, h - 80);
            Raylib.DrawRectangleRec(box, UI.Paper);
            Raylib.DrawRectangleLinesEx(box, 3, UI.Ink);

            int y = (int)box.Y + 16;
            UI.TextCentered("The Graveyard", cx, y, 40, UI.Ink); y += 46;
            string sub = s.Graveyard.Count == 0 ? "Nobody has died on this ranch. Yet."
                : $"{s.Graveyard.Count} horse{(s.Graveyard.Count == 1 ? "" : "s")} lost on {s.RanchName}. So sad.";
            UI.TextCentered(sub, cx, y, 20, UI.Muted); y += 34;

            // Tombstones (stone crosses), newest first
            const int cols = Gravestone.Columns, cardH = Gravestone.Height, gap = 14;
            int cardW = ((int)box.Width - 40 - gap * (cols - 1)) / cols;
            int listTop = y;
            Rectangle list = new(box.X + 20, listTop, box.Width - 40, box.Y + box.Height - 70 - listTop);
            List<FallenHorse> graves = Enumerable.Reverse(s.Graveyard).ToList();
            int rows = (graves.Count + cols - 1) / cols;
            if (Input.IsOver(list)) graveScroll -= Input.Wheel * 30;
            graveScroll = Math.Clamp(graveScroll, 0, MathF.Max(0, rows * (cardH + gap) - list.Height));

            UI.BeginClip(list);
            for (int i = 0; i < graves.Count; i++)
            {
                FallenHorse g = graves[i];
                int x = (int)list.X + (i % cols) * (cardW + gap);
                int cy = (int)(listTop + (i / cols) * (cardH + gap) - graveScroll);
                if (cy + cardH < list.Y || cy > list.Y + list.Height) continue;

                Gravestone.Draw(g, x, cy, cardW);
            }
            UI.EndClip();

            if (UI.Button(new Rectangle(cx - 90, box.Y + box.Height - 56, 180, 42), "Close", true, 20))
                showGraveyard = false;
        }

        // (GDD 1.2 step 5) "Repeat until you've won all battles"
        private void DrawVictory()
        {
            GameState s = GameState.Current;
            int w = Game.ScreenWidth, h = Game.ScreenHeight;
            Raylib.DrawRectangle(0, 0, w, h, new Color(0, 0, 0, 150));

            Rectangle box = new(w / 2 - 280, h / 2 - 240, 560, 480);
            Raylib.DrawRectangleRec(box, UI.Paper);
            Raylib.DrawRectangleLinesEx(box, 3, UI.Ink);

            int cx = w / 2;
            int y = (int)box.Y + 24;
            UI.TextCentered("YOU WON THE GAME!", cx, y, 40, UI.MoneyGreen); y += 50;
            UI.TextCentered($"You conquered {Balance.Territories[^1].Name}!", cx, y, 20, UI.Ink); y += 28;
            UI.TextCentered("Every ranch in the land bows to your ponies.", cx, y, 20, UI.Shade(175/255f)); y += 32;

            UI.PictureFit(Art.Unicorn, new Rectangle(cx - 60, y, 120, 80), Art.UnicornInk); y += 88;

            // The speedrun clock: play time from New Game until this win
            Run? best = RunHistory.Best(1).FirstOrDefault();
            bool newBest = best != null && Math.Abs(best.Seconds - s.RunSeconds) < 0.5;
            UI.TextCentered($"Your time: {UI.Time(s.RunSeconds)}", cx, y, 30, UI.MoneyGreen); y += 34;
            UI.TextCentered(newBest ? "NEW PERSONAL BEST!" : best != null ? $"Best: {UI.Time(best.Seconds)}" : "", cx, y, UI.SmallText, newBest ? Art.AccentInk : UI.Muted); y += 20;

            string[] stats =
            {
                $"Total money earned: ${s.TotalEarned}",
                $"Races won: {s.RacesWon} / {s.RacesRun}",
                $"Battles won: {s.BattlesWon}",
                $"Brave horses lost: {s.HorsesLost}",
                "See all your runs in Stats on the title screen.",
            };
            foreach (string line in stats)
            {
                UI.TextCentered(line, cx, y, 20, UI.Ink);
                y += 24;
            }

            UI.Blocked = false; // this pop-up's own buttons must work
            float by = box.Y + box.Height - 56;
            if (UI.Button(new Rectangle(cx - 230, by, 220, 40), "Play again", true, 20))
            {
                // Your winning run is already saved in Stats; start a fresh ranch in the same slot, same name
                StartNewGame(s.RanchName);
                return;
            }
            if (UI.Button(new Rectangle(cx + 10, by, 220, 40), "Keep playing", true, 20))
            {
                s.HasSeenVictory = true;
                showVictory = false;
                SaveButton.Save(s);
            }
        }
    }
}
