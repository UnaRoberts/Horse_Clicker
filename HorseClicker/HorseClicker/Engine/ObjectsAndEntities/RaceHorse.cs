using Raylib_cs;

namespace HorseClicker;

/// <summary>
/// A horse running in a race. Your horse links to its Horse (Owner); rivals don't have one.
/// Each racer has a top speed in mph, and its actual speed wobbles a bit so races are exciting.
/// </summary>
internal class RaceHorse : Sprite
{
    public string Name;
    public float TopMph;
    public Horse? Owner;          // null for rivals
    public int Place;             // 0 = still running, 1 = first, ...
    public bool IsPlayer => Owner != null;

    private float wobble = 1f;        // current speed multiplier
    private float wobbleTarget = 1f;
    private float wobbleTimer;
    private float elapsed;
    private float gallop;             // for the bouncing animation

    public RaceHorse(Texture2D texture, string name, float topMph, Color ink) : base(texture)
    {
        Name = name;
        TopMph = topMph;
        Tint = ink;
    }

    public float CurrentPixelsPerSecond
    {
        get
        {
            float accel = MathF.Min(1f, 0.35f + elapsed / 1.5f); // takes ~1.5s to reach full gallop
            return TopMph * Balance.PixelsPerMph * wobble * accel;
        }
    }

    public override void Update(float deltaTime)
    {
        elapsed += deltaTime;

        wobbleTimer -= deltaTime;
        if (wobbleTimer <= 0)
        {
            wobbleTarget = 0.92f + Random.Shared.NextSingle() * 0.14f; // 92% .. 106% of top speed
            wobbleTimer = 0.4f + Random.Shared.NextSingle() * 0.4f;
        }
        wobble += (wobbleTarget - wobble) * MathF.Min(1f, deltaTime * 3f);

        if (Place == 0)
        {
            Position.X += CurrentPixelsPerSecond * deltaTime; // straight to the right
            gallop += deltaTime * (8f + TopMph * 0.25f);
        }
    }

    public override void Draw()
    {
        float y = Position.Y;
        float rot = Rotation;
        if (Place == 0)
        {
            Position.Y -= MathF.Abs(MathF.Sin(gallop)) * 5f;
            Rotation = MathF.Sin(gallop) * 3f;
        }
        base.Draw();
        Position.Y = y;
        Rotation = rot;
    }
}
