using Raylib_cs;
using System.Numerics;

namespace HorseClicker
{
    /// <summary>
    /// A piece of hay you can see: either following your mouse while you drag it,
    /// or flying in an arc from a stablehand to a horse.
    /// </summary>
    internal class Hay : DrawableGameComponent
    {
        public const float DrawWidth = 56;
        public const float DrawHeight = 32;

        public Vector2 Position;
        public bool Arrived => t >= 1f;

        private readonly Vector2 from;
        private readonly Vector2 to;
        private float t;                 // 0 = at start, 1 = arrived
        private const float FlightTime = 0.6f;

        public Hay(Vector2 from, Vector2 to)
        {
            this.from = from;
            this.to = to;
            Position = from;
        }

        public override void Update(float deltaTime)
        {
            t = MathF.Min(1f, t + deltaTime / FlightTime);
            Position = Vector2.Lerp(from, to, t);
            Position.Y -= MathF.Sin(t * MathF.PI) * 60f; // nice arc
        }

        public override void Draw() => DrawAt(Position, 0.7f);

        public static void DrawAt(Vector2 center, float scale = 1f)
        {
            float w = DrawWidth * scale, h = DrawHeight * scale;
            UI.Picture(Art.Hay, new Rectangle(center.X - w / 2, center.Y - h / 2, w, h), Art.HayInk);
        }
    }
}
