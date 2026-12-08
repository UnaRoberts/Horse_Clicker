using Raylib_cs;
using System.Numerics;

namespace HorseClicker
{
    /// <summary>
    /// The strip on the left: Home / Race / Battle buttons, your money, Save and Restart.
    /// </summary>
    internal class Sidebar : DrawableGameComponent
    {
        public const int Width = 100; // all scenes keep their content to the right of this width

        private readonly SceneManager scenes; // needs a reference to the scene manager so it can switch between them
        private readonly List<(SceneId Id, string Label, Rectangle Area)> buttons = new();
        public bool MenuRequested; // the Game checks this and goes back to the title screen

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

            // Money is always visible
            GameState s = GameState.Current;
            int y = 300;
            Raylib.DrawText("$$$", 12, y, 20, UI.MoneyGreen);
            Raylib.DrawText(UI.Money(s.Money), 12, y + 24, 20, UI.MoneyGreen);
            Raylib.DrawText($"Hay {(int)s.Hay}", 12, y + 52, 10, UI.Muted);
            Raylib.DrawText($"Land {s.TerritoriesConquered}/{Balance.Territories.Length}", 12, y + 66, 10, UI.Muted);
            Raylib.DrawText($"Time {UI.Time(s.RunSeconds)}", 12, y + 80, 10, s.HasWon ? UI.MoneyGreen : UI.Muted);

            // Save / Menu at the bottom (New Game lives on the title screen now)
            if (UI.Button(new Rectangle(10, height - 84, 80, 34), "Save", fontSize: 20))
                SaveButton.Save(GameState.Current, announce: true);

            if (UI.Button(new Rectangle(10, height - 44, 80, 34), "Menu", fontSize: 20))
                MenuRequested = true; // saves and goes back to the title screen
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
