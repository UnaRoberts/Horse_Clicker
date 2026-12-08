using Raylib_cs;

namespace HorseClicker
{
    /// <summary>
    /// Do not put one billion things in here,
    /// The game: loads the save, runs the current scene, draws the sidebar and pop-ups.
    /// </summary>
    internal class Game
    {
        public const int ScreenWidth = 1100;
        public const int ScreenHeight = 660;

        private readonly SceneManager scenes; // the scenes in the game
        private readonly Sidebar sidebar;
        private float autosaveTimer = AutosaveSeconds;
        private const float AutosaveSeconds = 20f;
        private bool showVictory;

        public Game()
        {
            Console.Title = "My Multiple Ponies";
            Art.LoadAll();

            GameState? saved = LoadGameFile.Load(SaveButton.SavePath);
            if (saved != null)
                GameState.Current = saved;
            else
                Toast.Show("Welcome to your ranch! Buy your first horse ->", Toast.Good);

            // This is where we would add more scenes to the game
            scenes = new SceneManager();
            scenes.ChangeScene(SceneId.Pen);

            sidebar = new Sidebar(scenes);
        }

        public void Update()
        {
            float deltaTime = MathF.Min(Raylib.GetFrameTime(), 0.1f); // don't jump ahead after a lag spike
            GameState state = GameState.Current;

            Toast.Update(deltaTime);
            FloatingText.Update(deltaTime);
            state.Tick(deltaTime);

            if (state.HasWon && !state.HasSeenVictory)
                showVictory = true;

            if (showVictory) return; // the pop-up blocks everything else

            sidebar.Update(deltaTime);
            scenes.Update(deltaTime); // update the current scene

            autosaveTimer -= deltaTime;
            if (autosaveTimer <= 0)
            {
                autosaveTimer = AutosaveSeconds;
                SaveButton.Save(state);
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

            scenes.Draw(); // draw the current scene
            sidebar.Draw();
            FloatingText.Draw();
            Toast.Draw(scenes.CurrentScene.ToastCenterX);

            if (showVictory) DrawVictory();
            UI.ApplyCursor();
        }

        public void Shutdown()
        {
            SaveButton.Save(GameState.Current);
        }

        // (GDD 1.2 step 5) "Repeat until you've won all battles"
        private void DrawVictory()
        {
            GameState s = GameState.Current;
            int w = Raylib.GetScreenWidth(), h = Raylib.GetScreenHeight();
            Raylib.DrawRectangle(0, 0, w, h, new Color(0, 0, 0, 150));

            Rectangle box = new(w / 2 - 280, h / 2 - 200, 560, 400);
            Raylib.DrawRectangleRec(box, UI.Paper);
            Raylib.DrawRectangleLinesEx(box, 3, Color.Black);

            int cx = w / 2;
            int y = (int)box.Y + 24;
            UI.TextCentered("YOU WIN!", cx, y, 40, Color.Black); y += 50;
            UI.TextCentered("Every ranch in the land bows to your ponies.", cx, y, 20, Color.DarkGray); y += 36;

            UI.PictureFit(Art.Unicorn, new Rectangle(cx - 70, y, 140, 100), Art.UnicornInk); y += 112;

            string[] stats =
            {
                $"Total money earned: ${s.TotalEarned}",
                $"Races won: {s.RacesWon} / {s.RacesRun}",
                $"Battles won: {s.BattlesWon}",
                $"Brave horses lost: {s.HorsesLost}",
            };
            foreach (string line in stats)
            {
                UI.TextCentered(line, cx, y, 20, Color.Black);
                y += 24;
            }

            if (UI.Button(new Rectangle(cx - 110, box.Y + box.Height - 56, 220, 40), "Keep playing"))
            {
                s.HasSeenVictory = true;
                showVictory = false;
                SaveButton.Save(s);
            }
        }
    }
}
