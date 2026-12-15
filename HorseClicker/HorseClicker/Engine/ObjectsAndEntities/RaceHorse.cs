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

    // Click boost (player only): every click is a burst of speed and a roll of the dice
    public int Clicks;            // clicks this race (risk grows with each one)
    public float Boost;           // extra speed, 0.2 = +20%
    public bool Dead;             // pushed too hard: lies on the track, legs up
    public bool Sold;             // corpse clicked for money
    public float NextClickRisk => Balance.RaceClickRisk(Clicks);

    private float wobble = 1f;        // current speed multiplier
    private float wobbleTarget = 1f;
    private float wobbleTimer;
    private float elapsed;
    private float gallop;             // for the bouncing animation
    private readonly Func<Color> ink; // asked every frame, so it follows the theme

    public RaceHorse(Texture2D texture, string name, float topMph, Func<Color> ink) : base(texture)
    {
        Name = name;
        TopMph = topMph;
        this.ink = ink;
        Tint = ink();
    }

    public float CurrentPixelsPerSecond
    {
        get
        {
            float accel = MathF.Min(1f, 0.35f + elapsed / 1.5f); // takes ~1.5s to reach full gallop
            return TopMph * Balance.PixelsPerMph * wobble * accel * (1f + Boost);
        }
    }

    /// <summary> One click: rolls for death first, then (if it lived) a burst of speed. Returns true if it died. </summary>
    public bool Push()
    {
        bool dies = Random.Shared.NextSingle() < NextClickRisk;
        Clicks++;
        if (dies)
        {
            Die();
            return true;
        }
        Boost = MathF.Min(Balance.RaceClickBoostMax, Boost + Balance.RaceClickBoost);
        return false;
    }

    private void Die()
    {
        Dead = true;
        Boost = 0;
        // Flip around its middle (Position is its nose), legs in the air like the battle corpses
        Position.X -= Width * (Pivot.X - 0.5f);
        Pivot = new System.Numerics.Vector2(0.5f, 0.5f);
        Rotation = 180;
        Tint = UI.Shade(105 / 255f);
    }

    public override void Update(float deltaTime)
    {
        if (Dead) return;
        elapsed += deltaTime;
        Boost = MathF.Max(0, Boost - Balance.RaceClickBoostFadePerSecond * deltaTime);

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
        if (Sold) return;
        if (Place == 0 && !Dead)
        {
            Position.Y -= MathF.Abs(MathF.Sin(gallop)) * 5f;
            Rotation = MathF.Sin(gallop) * 3f;
        }
        Tint = Dead ? UI.Shade(105 / 255f) : ink();
        base.Draw();
        Position.Y = y;
        Rotation = rot;
    }
}
