using Raylib_cs;
using System.Numerics;

namespace HorseClicker
{
    /// <summary>
    /// The strip on the left: Home / Race / Battle buttons, a stats panel for this run, Save and Menu.
    /// </summary>
    internal class Sidebar : DrawableGameComponent
    {
        public const int Width = 100; // all scenes keep their content to the right of this width

        private readonly SceneManager scenes; // needs a reference to the scene manager so it can switch between them
        private readonly List<(SceneId Id, string Label, Rectangle Area)> buttons = new();
        public bool MenuRequested;       // the Game checks this and goes back to the title screen
        public bool GraveyardRequested;  // clicked the "Dead" row: the Game opens the graveyard

        /// <summary> Where the Home / Race / Battle button is (the tutorial points at them). </summary>
        public static Rectangle ButtonRect(SceneId id) => new(10, 10 + (int)id * (80 + 14), 80, 80);

        public Sidebar(SceneManager scenes)
        {
            this.scenes = scenes;
            AddButton(SceneId.Pen, "Home");
            AddButton(SceneId.Race, "Race");
            AddButton(SceneId.Battle, "Battle");
        }

        private void AddButton(SceneId id, string label)
        {
            int size = 80;
            int margin = 10;
            int gap = 14;

            float y = margin + buttons.Count * (size + gap);
            buttons.Add((id, label, new Rectangle(margin, y, size, size)));
        }

        public override void Update(float deltaTime) // changes the scene to whatever you've clicked on
        {
            foreach (var button in buttons)
            {
                if (Input.ClickedOn(button.Area))
                    scenes.ChangeScene(button.Id);
            }
        }

        public override void Draw()
        {
            int height = Game.ScreenHeight;
            Raylib.DrawRectangle(0, 0, Width, height, Color.White);
            Raylib.DrawLine(Width, 0, Width, height, Color.Black);

            foreach (var button in buttons)
            {
                bool active = button.Id == scenes.CurrentId;
                bool hover = Input.IsOver(button.Area);
                Rectangle a = button.Area;

                Raylib.DrawRectangleRec(a, active ? Color.LightGray : hover ? UI.Hover : Color.White);
                Raylib.DrawRectangleLinesEx(a, 2, Color.Black);
                if (hover) UI.ShowHandCursor();

                Rectangle iconBox = new(a.X + 12, a.Y + 6, a.Width - 24, a.Height - 32);
                DrawIcon(button.Id, iconBox);

                UI.TextCentered(button.Label, (int)(a.X + a.Width / 2), (int)(a.Y + a.Height - 22), 20, Color.Black);
            }

            DrawStats(GameState.Current, 292, out Rectangle deadRow, out Rectangle territoryRows);

            // Click "Dead" to see who died (the graveyard). Hovering explains the territory count.
            if (Input.IsOver(deadRow))
            {
                Raylib.DrawRectangleLinesEx(deadRow, 1, UI.Muted);
                UI.ShowHandCursor();
                UI.Tooltip(new[] { "Click to visit the graveyard", "(every horse that died on this ranch)" }, Input.MousePosition);
                if (Input.Clicked && !UI.Blocked) GraveyardRequested = true;
            }
            else if (Input.IsOver(territoryRows))
            {
                UI.Tooltip(new[]
                {
                    "Territories you've conquered in battle.",
                    $"Conquer all {Balance.Territories.Length} to win the game!",
                }, Input.MousePosition);
            }

            // Save / Menu at the bottom (New Game lives on the title screen now)
            if (UI.Button(new Rectangle(10, height - 84, 80, 34), "Save", fontSize: 20))
                SaveButton.Save(GameState.Current, announce: true);

            if (UI.Button(new Rectangle(10, height - 44, 80, 34), "Menu", fontSize: 20))
                MenuRequested = true; // saves and goes back to the title screen
        }

        /// <summary> Stats for this run (they start over with New Game). Money is always visible up top. </summary>
        private static void DrawStats(GameState s, int y, out Rectangle deadRow, out Rectangle territoryRows)
        {
            const int left = 10, right = Width - 10;
            Raylib.DrawText("STATS", left, y, UI.SmallText, Color.Black);
            y += 15;
            Raylib.DrawLine(left, y, right, y, Color.Black);
            y += 7;

            Raylib.DrawText(UI.Money(s.Money), left, y, 20, UI.MoneyGreen);
            y += 28;

            void Row(string label, string value, Color valueColor)
            {
                Raylib.DrawText(label, left, y, UI.SmallText, UI.Muted);
                Raylib.DrawText(value, right - Raylib.MeasureText(value, UI.SmallText), y, UI.SmallText, valueColor);
                y += 16;
            }
            void Heading(string text)
            {
                y += 4;
                Raylib.DrawText(text, left, y, UI.SmallText, Color.Black);
                y += 16;
            }

            Row("Hay", ((int)s.Hay).ToString(), Color.Black);
            Row("Time", UI.Time(s.RunSeconds), s.HasWon ? UI.MoneyGreen : Color.Black);

            // (short labels so the bigger text fits the 100px sidebar)
            // Playtest: "Land 4/5" confused people, so it's spelled out as territories conquered
            int territoryTop = y;
            Heading("TERRITORY");
            Row("Won", $"{s.TerritoriesConquered}/{Balance.Territories.Length}", s.HasWon ? UI.MoneyGreen : Color.Black);
            territoryRows = new Rectangle(left - 4, territoryTop, right - left + 8, y - territoryTop);

            Heading("HORSES");
            Row("Bought", s.HorsesBought.ToString(), Color.Black);
            deadRow = new Rectangle(left - 4, y - 2, right - left + 8, 16);
            Row("Dead", s.HorsesLost.ToString(), s.HorsesLost > 0 ? Toast.Bad : Color.Black);
            Row("Killed", s.EnemiesKilled.ToString(), Color.Black);
            Heading("WINS");
            Row("Races", s.RacesWon.ToString(), Color.Black);
            Row("Battles", s.BattlesWon.ToString(), Color.Black);
        }

        private static void DrawIcon(SceneId id, Rectangle box)
        {
            switch (id)
            {
                case SceneId.Pen:
                    UI.PictureFit(Art.Home, box, Color.Black);
                    break;
                case SceneId.Race:
                    UI.PictureFit(Art.FinishFlag, box, Color.Black);
                    break;
                case SceneId.Battle:
                    // crossed swords, like the sketch
                    Vector2 c = new(box.X + box.Width / 2, box.Y + box.Height / 2);
                    float r = MathF.Min(box.Width, box.Height) / 2 - 2;
                    Raylib.DrawLineEx(c + new Vector2(-r, -r), c + new Vector2(r, r), 4, Color.Black);
                    Raylib.DrawLineEx(c + new Vector2(r, -r), c + new Vector2(-r, r), 4, Color.Black);
                    Raylib.DrawLineEx(c + new Vector2(-r * 0.2f, r * 0.55f), c + new Vector2(-r * 0.75f, r * 0.0f), 3, Color.Black);
                    Raylib.DrawLineEx(c + new Vector2(r * 0.2f, r * 0.55f), c + new Vector2(r * 0.75f, r * 0.0f), 3, Color.Black);
                    break;
            }
        }
    }
}
