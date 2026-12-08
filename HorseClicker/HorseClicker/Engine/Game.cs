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

        public Game()
        {
            Console.Title = TitleScreen.Title;
            Art.LoadAll();
            Settings.Load();
            RunHistory.Load();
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

            // Fresh scenes so nothing from an older game (picked horses, old races) hangs around
            scenes = new SceneManager();
            sidebar = new Sidebar(scenes);
            scenes.ChangeScene(SceneId.Pen);

            showVictory = false;
            victoryDelay = 0;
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
            StartPlaying(GameState.Current);
            Toast.Show($"Welcome to {ranchName}! Buy your first horse ->", Toast.Good);
            SaveButton.Save(GameState.Current);
        }

        /// <summary> Sidebar "Menu" button: save and go back to the title screen. </summary>
        private void ReturnToTitle()
        {
            scenes.CurrentScene.OnExit(); // e.g. a battle in progress counts as a retreat
            SaveButton.Save(GameState.Current);
            Toast.Clear();
            FloatingText.Clear();
            onTitle = true;
            title.Refresh();
        }

        // ------------------------------------------------------------------ loop
        public void Update()
        {
            float deltaTime = MathF.Min(Raylib.GetFrameTime(), 0.1f); // don't jump ahead after a lag spike

            Toast.Update(deltaTime);
            FloatingText.Update(deltaTime);

            if (onTitle)
            {
                title.Update(deltaTime);
                return;
            }

            GameState state = GameState.Current;
            state.Tick(deltaTime);

            // You won! Show the big pop-up a moment after the winning battle ends
            if (state.HasWon && !state.HasSeenVictory && !showVictory)
            {
                victoryDelay += deltaTime;
                if (victoryDelay >= VictoryDelaySeconds) showVictory = true;
            }

            if (showVictory) return; // the pop-up blocks everything else

            sidebar.Update(deltaTime);
            scenes.Update(deltaTime); // update the current scene

            autosaveTimer -= deltaTime;
            if (autosaveTimer <= 0)
            {
                autosaveTimer = AutosaveSeconds;
                if (Settings.Autosave) SaveButton.Save(state);
            }

#if DEBUG
            // Testing cheats (only in Debug builds): F9 = +$1000, F10 = +100 hay, F11 = conquer next territory
            if (Raylib.IsKeyPressed(KeyboardKey.F9)) state.Earn(1000);
            if (Raylib.IsKeyPressed(KeyboardKey.F10)) state.AddHay(100);
            if (Raylib.IsKeyPressed(KeyboardKey.F11) && !state.HasWon) state.TerritoriesConquered++;
#endif
        }

        public void Draw()
        {
            UI.BeginFrameCursor();
            UI.Blocked = showVictory; // pop-ups switch this on for themselves each frame (the victory pop-up blocks the whole game)

            if (onTitle)
            {
                TitleScreen.Choice choice = title.Draw();
                Toast.Draw(Game.ScreenWidth / 2);
                if (Settings.ShowFps) Raylib.DrawFPS(Game.ScreenWidth - 90, 8);
                UI.ApplyCursor();
                HandleTitleChoice(choice);
                return;
            }

            scenes.Draw(); // draw the current scene
            sidebar.Draw();
            FloatingText.Draw();
            Toast.Draw(scenes.CurrentScene.ToastCenterX);

            if (showVictory) DrawVictory();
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

        // (GDD 1.2 step 5) "Repeat until you've won all battles"
        private void DrawVictory()
        {
            GameState s = GameState.Current;
            int w = Game.ScreenWidth, h = Game.ScreenHeight;
            Raylib.DrawRectangle(0, 0, w, h, new Color(0, 0, 0, 150));

            Rectangle box = new(w / 2 - 280, h / 2 - 240, 560, 480);
            Raylib.DrawRectangleRec(box, UI.Paper);
            Raylib.DrawRectangleLinesEx(box, 3, Color.Black);

            int cx = w / 2;
            int y = (int)box.Y + 24;
            UI.TextCentered("YOU WON THE GAME!", cx, y, 40, UI.MoneyGreen); y += 50;
            UI.TextCentered($"You conquered {Balance.Territories[^1].Name}!", cx, y, 20, Color.Black); y += 28;
            UI.TextCentered("Every ranch in the land bows to your ponies.", cx, y, 20, Color.DarkGray); y += 32;

            UI.PictureFit(Art.Unicorn, new Rectangle(cx - 60, y, 120, 80), Art.UnicornInk); y += 88;

            // The speedrun clock: play time from New Game until this win
            Run? best = RunHistory.Best(1).FirstOrDefault();
            bool newBest = best != null && Math.Abs(best.Seconds - s.RunSeconds) < 0.5;
            UI.TextCentered($"Your time: {UI.Time(s.RunSeconds)}", cx, y, 30, UI.MoneyGreen); y += 34;
            UI.TextCentered(newBest ? "NEW PERSONAL BEST!" : best != null ? $"Best: {UI.Time(best.Seconds)}" : "", cx, y, UI.SmallText, newBest ? Art.UnicornInk : UI.Muted); y += 20;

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
                UI.TextCentered(line, cx, y, 20, Color.Black);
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
