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
        private float restartConfirmTimer; // > 0 while "Sure?" is showing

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
            restartConfirmTimer = MathF.Max(0, restartConfirmTimer - deltaTime);

            foreach (var button in buttons)
            {
                if (Input.ClickedOn(button.Area))
                    scenes.ChangeScene(button.Id);
            }
        }

        public override void Draw()
        {
            int height = Raylib.GetScreenHeight();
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

            // Save / Restart at the bottom
            if (UI.Button(new Rectangle(10, height - 84, 80, 34), "Save", fontSize: 20))
                SaveButton.Save(GameState.Current, announce: true);

            string restartLabel = restartConfirmTimer > 0 ? "Sure?" : "Restart";
            if (UI.Button(new Rectangle(10, height - 44, 80, 34), restartLabel, fontSize: 10))
            {
                if (restartConfirmTimer > 0)
                {
                    restartConfirmTimer = 0;
                    RestartGameButton.Restart();
                    scenes.ChangeScene(SceneId.Pen);
                }
                else
                {
                    restartConfirmTimer = 3f;
                    Toast.Show("Click Restart again to wipe your ranch!", Toast.Bad);
                }
            }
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
