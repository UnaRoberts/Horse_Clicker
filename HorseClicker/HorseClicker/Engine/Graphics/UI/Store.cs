using System;
using Raylib_cs;

namespace HorseClicker
{
    public class Store : DrawableGameComponent
    {
        public const int Width = 220;
        private const int ItemXOffset = 15;
        private const int ItemWidth = Width - ItemXOffset * 2;

        public event Action? HayClicked;

        public override void Update(float deltaTime)
        {
            if (Input.ClickedOn(new Rectangle(
                Raylib.GetScreenWidth() - Width + ItemXOffset,
                65,
                ItemWidth,
                60)))
            {
                HayClicked?.Invoke();
            }
        }

        public override void Draw()
        {
            int screenWidth = Raylib.GetScreenWidth();
            int screenHeight = Raylib.GetScreenHeight();
            int x = screenWidth - Width;

            Raylib.DrawRectangle(x, 0, Width, screenHeight, Color.White);
            Raylib.DrawLine(x, 0, x, screenHeight, Color.Black);
            Raylib.DrawText("Store", x + 20, 20, 28, Color.Black);

            DrawItem(x, 65, "Hay", "Feed your horse");
            DrawItem(x, 145, "Saddle", "Improve your horse");
            DrawItem(x, 225, "Water", "Keep your horse happy");
        }

        private static void DrawItem(int panelX, int y, string name, string description)
        {
            Raylib.DrawRectangle(panelX + ItemXOffset, y, ItemWidth, 60, Color.LightGray);
            Raylib.DrawRectangleLines(panelX + ItemXOffset, y, ItemWidth, 60, Color.Black);
            Raylib.DrawText(name, panelX + 25, y + 8, 18, Color.Black);
            Raylib.DrawText(description, panelX + 25, y + 33, 12, Color.DarkGray);
        }
    }
}
