using Raylib_cs;
using System.Numerics;

namespace HorseClicker
{
    internal class Hay : DrawableGameComponent
    {
        public Vector2 Position { get; set; }

        public Hay(Vector2 position)
        {
            Position = position;
        }

        public override void Draw()
        {
            const int width = 46;
            const int height = 28;
            int x = (int)Position.X - width / 2;
            int y = (int)Position.Y - height / 2;

            Raylib.DrawRectangle(x, y, width, height, Color.Gold);
            Raylib.DrawRectangleLines(x, y, width, height, Color.Brown);
            Raylib.DrawLine(x + 12, y, x + 12, y + height, Color.Brown);
            Raylib.DrawLine(x + 24, y, x + 24, y + height, Color.Brown);
            Raylib.DrawLine(x + 36, y, x + 36, y + height, Color.Brown);
        }
    }
}
