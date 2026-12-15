using Raylib_cs;
using System.Numerics;

namespace HorseClicker
{
    /// <summary>
    /// What's left of a horse that was petted too much: a charred body lying legs-up in the pen,
    /// still smoking. Click it to sell it for a little money, like the corpses after a battle.
    /// </summary>
    public class PenCorpse : Sprite
    {
        public readonly HorseSize Size;
        public bool Sold;
        private float smokeTimer;

        // Charred: dark grey ink instead of the horse's colour (the game stays monochrome)
        private static Color Charred => UI.Shade(200 / 255f); // follows the theme

        public PenCorpse(Horse horse) : base(Art.HorseTexture(horse.Type))
        {
            Size = horse.Size;
            Scale = horse.Scale;
            Position = horse.Position;
            Source = horse.Source;   // keep the way it was facing
            Rotation = 180;          // legs in the air :(
            Tint = Charred;
        }

        public long Value => Balance.CorpseValue(Size);

        public override void Update(float deltaTime)
        {
            // A wisp of ASCII smoke now and then
            smokeTimer -= deltaTime;
            if (smokeTimer <= 0)
            {
                smokeTimer = 0.35f + Random.Shared.NextSingle() * 0.5f;
                Rectangle b = Bounds;
                AsciiBurst.Smoke(new Vector2(b.X + b.Width * (0.25f + Random.Shared.NextSingle() * 0.5f), b.Y + b.Height * 0.3f));
            }
        }
    }

    /// <summary>
    /// Monochrome ASCII particle explosion. Characters fly out, fall with gravity,
    /// bounce off the pen fence, then fade to grey and disappear.
    /// One shared list, like FloatingText, so the pen just calls Update / Draw.
    /// </summary>
    public static class AsciiBurst
    {
        private class Bit
        {
            public char Ch;
            public Vector2 Pos, Vel;
            public float Life, MaxLife;
            public int Size;
            public bool Bounces;   // debris bounces off the fence; smoke just drifts up
        }

        private static readonly List<Bit> bits = new();
        private static Rectangle walls = new(0, 0, 2000, 2000);

        // Big chunky bits for the "limbs" and smaller sparks/ash
        private const string Chunks = "#@%&$=/\\|";
        private const string Sparks = "*+x'.,`:;~^";

        /// <summary> The fence the debris bounces off (the pen sets this). </summary>
        public static void SetWalls(Rectangle r) => walls = r;

        /// <summary> KABOOM. Throws a ring of characters out from the horse. </summary>
        public static void Explode(Vector2 at, float horseWidth)
        {
            float power = 0.8f + horseWidth / 160f; // bigger horses, bigger boom
            int count = (int)(Balance.CombustParticles * power);
            for (int i = 0; i < count; i++)
            {
                bool chunk = i % 4 == 0;
                float angle = Random.Shared.NextSingle() * MathF.Tau;
                float speed = (chunk ? 160f : 220f) * power * (0.35f + Random.Shared.NextSingle());
                Vector2 dir = new(MathF.Cos(angle), MathF.Sin(angle));
                float life = Balance.CombustParticleSeconds * (0.6f + Random.Shared.NextSingle() * 0.6f);
                bits.Add(new Bit
                {
                    Ch = chunk ? Chunks[Random.Shared.Next(Chunks.Length)] : Sparks[Random.Shared.Next(Sparks.Length)],
                    Pos = at + dir * Random.Shared.NextSingle() * horseWidth * 0.25f,
                    Vel = dir * speed + new Vector2(0, -120f * power), // kick everything upwards a bit
                    Life = life,
                    MaxLife = life,
                    Size = chunk ? 26 : 14 + Random.Shared.Next(8),
                    Bounces = true,
                });
            }
            // A puff of smoke where it stood
            for (int i = 0; i < 10; i++)
                Smoke(at + new Vector2(Random.Shared.Next(-25, 26), Random.Shared.Next(-15, 16)));
        }

        public static void Smoke(Vector2 at)
        {
            float life = 1.2f + Random.Shared.NextSingle() * 0.8f;
            bits.Add(new Bit
            {
                Ch = Random.Shared.Next(3) == 0 ? 'o' : '~',
                Pos = at,
                Vel = new Vector2(Random.Shared.Next(-12, 13), -35f - Random.Shared.Next(25)),
                Life = life,
                MaxLife = life,
                Size = 14,
                Bounces = false,
            });
        }

        public static void Update(float deltaTime)
        {
            foreach (Bit b in bits)
            {
                b.Life -= deltaTime;
                if (b.Bounces)
                {
                    b.Vel.Y += 520f * deltaTime;           // gravity
                    b.Vel *= MathF.Pow(0.55f, deltaTime);   // air drag
                }
                b.Pos += b.Vel * deltaTime;
                if (!b.Bounces) continue;

                // Bounce off the fence, losing some speed each time
                const float bounce = 0.6f;
                if (b.Pos.X < walls.X) { b.Pos.X = walls.X; b.Vel.X = MathF.Abs(b.Vel.X) * bounce; }
                if (b.Pos.X > walls.X + walls.Width) { b.Pos.X = walls.X + walls.Width; b.Vel.X = -MathF.Abs(b.Vel.X) * bounce; }
                if (b.Pos.Y < walls.Y) { b.Pos.Y = walls.Y; b.Vel.Y = MathF.Abs(b.Vel.Y) * bounce; }
                if (b.Pos.Y > walls.Y + walls.Height)
                {
                    b.Pos.Y = walls.Y + walls.Height;
                    b.Vel.Y = -MathF.Abs(b.Vel.Y) * bounce;
                    b.Vel.X *= 0.8f; // ground friction
                }
            }
            bits.RemoveAll(b => b.Life <= 0);
        }

        public static void Draw()
        {
            foreach (Bit b in bits)
            {
                float t = Math.Clamp(b.Life / b.MaxLife, 0f, 1f);
                // Black while hot, fading through grey to nothing
                byte grey = (byte)(b.Bounces ? 170 * (1 - t) : 150);
                byte alpha = (byte)(255 * MathF.Min(1f, t * 2.5f));
                UI.TextCentered(b.Ch.ToString(), (int)b.Pos.X, (int)b.Pos.Y - b.Size / 2, b.Size, UI.Fade(UI.Shade((255 - grey) / 255f), alpha));
            }
        }

        public static void Clear() => bits.Clear();
    }
}
