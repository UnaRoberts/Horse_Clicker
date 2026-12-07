using Raylib_cs;
using System.Numerics;
using System.IO;

namespace HorseClicker
{
    internal class Hay : DrawableGameComponent
    {
        public Vector2 Position { get; set; }
        public bool Expired => lifetime <= 0;

        private const float Lifetime = 2f;
        private float lifetime = Lifetime;
        private readonly Texture2D texture;
        private readonly bool hasTexture;

        public Hay(Vector2 position, string texturePath)
        {
            Position = position;

            if (File.Exists(texturePath))
            {
                texture = Raylib.LoadTexture(texturePath);
                hasTexture = true;
            }
        }

        public override void Update(float deltaTime)
        {
            lifetime -= deltaTime;
        }

        public override void Draw()
        {
            if (Expired)
                return;

            if (hasTexture)
            {
                const int size = 128;
                Raylib.DrawTexturePro(
                    texture,
                    new Rectangle(0, 0, texture.Width, texture.Height),
                    new Rectangle(Position.X, Position.Y, size, size),
                    new Vector2(size / 2f, size / 2f),
                    0,
                    Color.White);
                return;
            }

            const int width = 92;
            const int height = 56;
            int x = (int)Position.X - width / 2;
            int y = (int)Position.Y - height / 2;

            Raylib.DrawRectangle(x, y, width, height, Color.Gold);
            Raylib.DrawRectangleLines(x, y, width, height, Color.Brown);
            Raylib.DrawLine(x + 24, y, x + 24, y + height, Color.Brown);
            Raylib.DrawLine(x + 46, y, x + 46, y + height, Color.Brown);
            Raylib.DrawLine(x + 68, y, x + 68, y + height, Color.Brown);
        }
    }
}
