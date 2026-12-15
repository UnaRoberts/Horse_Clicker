using Raylib_cs;
using System.Numerics;

namespace HorseClicker
{
    public enum HorseStates { Standing, Roaming } // different "states" of the horse in the pen

    /// <summary>
    /// One of the player's horses. It is both the saved data (name, type, size, fitness)
    /// and the sprite you see wandering around the pen.
    ///
    /// A horse has:
    ///     Type    Earth / Unicorn / Pegasus
    ///     Size    Small / Medium / Large   (grows as Fitness goes up)
    ///     Fitness +1 for every hay eaten. Makes it grow and run faster.
    ///     Health / Power for battles (from the table in Balance)
    ///     Speed for races
    /// </summary>
    public class Horse : Sprite
    {
        public string Name { get; set; }
        public HorseType Type { get; private set; }
        public HorseSize Size { get; private set; }
        public int Fitness { get; private set; }
        public HorseStates State { get; private set; } = HorseStates.Standing;

        public float FeedCooldown; // seconds until it can eat again
        public float RestCooldown; // seconds until it can race again

        // Petting heat: each pet raises the chance it spontaneously combusts (see Balance.CombustChance)
        public int Pets { get; private set; }
        private float petCoolTimer;
        public float CombustChance => Balance.CombustChance(Pets);

        // Battle + race stats come from the Balance table
        public int MaxHealth => Balance.Health(Type, Size) + Balance.FitnessBonusHp(Fitness);
        public int Power => Balance.Power(Type, Size);
        public float SpeedMph => Balance.BaseSpeedMph(Size) + Balance.TypeSpeedBonusMph(Type) + Fitness * Balance.MphPerFitness;

        public bool IsHungry => FeedCooldown <= 0 && Fitness < Balance.MaxFitness;
        public int HayPerFeed => Balance.HayPerFeed(Type);
        public bool IsRested => RestCooldown <= 0;
        public long SellPrice => (long)(Balance.HorsePrice(Type) * Balance.SellBackFraction) + Fitness * 2;
        public string Description => $"{Size} {Type.Label()}";

        // The area horses are allowed to walk in. The PenScene sets this.
        public static Rectangle PenArea = new(120, 20, 600, 540);

        public Vector2 Direction = new(1, 0);
        private float stateTimer;
        private float growPop; // little "boing" when it grows
        private float bob;     // walking bounce

        public Horse(string name, HorseType type, HorseSize size = HorseSize.Small, int fitness = 0)
            : base(Art.HorseTexture(type))
        {
            Name = name;
            Type = type;
            Size = size;
            Fitness = fitness;
            base.Tint = Art.HorseInk(type);
            ApplySize();
            stateTimer = Random.Shared.NextSingle() * 2f;
        }

        private void ApplySize()
        {
            Scale = Balance.SpriteWidth(Size) / Texture.Width;
        }

        /// <summary> One feed: +1 Fitness (the hay it costs is paid by GameState). Returns true if it grew a size. </summary>
        public bool Feed()
        {
            Fitness = Math.Min(Balance.MaxFitness, Fitness + 1);
            FeedCooldown = Balance.FeedCooldown(Size);

            HorseSize newSize = Fitness >= Balance.FitnessForLarge ? HorseSize.Large
                              : Fitness >= Balance.FitnessForMedium ? HorseSize.Medium
                              : HorseSize.Small;

            if (newSize != Size)
            {
                Size = newSize;
                ApplySize();
                growPop = 1f;
                return true;
            }
            return false;
        }

        /// <summary> Cooldowns tick everywhere (even when you're looking at another scene). </summary>
        public void TickTimers(float deltaTime)
        {
            if (FeedCooldown > 0) FeedCooldown -= deltaTime;
            if (RestCooldown > 0) RestCooldown -= deltaTime;

            // Left alone, it slowly calms down: forget one pet every PetCoolSeconds
            if (Pets > 0)
            {
                petCoolTimer -= deltaTime;
                if (petCoolTimer <= 0)
                {
                    Pets--;
                    petCoolTimer = Balance.PetCoolSeconds;
                }
            }
        }

        /// <summary>
        /// One pet: adds to the heat, then rolls (1% on the first pet, 2% on the second...).
        /// Returns true if the horse spontaneously combusts. The pen handles the boom.
        /// </summary>
        public bool Pet()
        {
            Pets++;
            petCoolTimer = Balance.PetCoolSeconds;
            return Random.Shared.NextSingle() < CombustChance;
        }

        // --- Pen behaviour: wander around, stop, wander again ---
        public override void Update(float deltaTime)
        {
            growPop = MathF.Max(0, growPop - deltaTime * 2f);

            stateTimer -= deltaTime;
            if (stateTimer <= 0)
                PickNewState();

            if (State == HorseStates.Roaming)
            {
                float walkSpeed = 25f + Balance.SpriteWidth(Size) * 0.15f;
                Position += Direction * walkSpeed * deltaTime;
                bob += deltaTime * 10f;
            }
            else
            {
                bob = 0;
            }

            KeepInsidePen();

            // Art faces right. Flip the picture when walking left.
            float w = MathF.Abs(Source.Width);
            Source.Width = Direction.X < 0 ? -w : w;
        }

        private void PickNewState()
        {
            if (State == HorseStates.Standing)
            {
                State = HorseStates.Roaming;
                float angle = Random.Shared.NextSingle() * MathF.Tau; // 0–360°
                Direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle) * 0.6f);
                Direction = Vector2.Normalize(Direction);
                stateTimer = 2f + Random.Shared.NextSingle() * 3f; // walk 2–5s
            }
            else
            {
                State = HorseStates.Standing;
                stateTimer = 1f + Random.Shared.NextSingle() * 3f; // stand 1–4s
            }
        }

        private void KeepInsidePen()
        {
            Rectangle b = Bounds;
            if (b.X < PenArea.X) { Position.X += PenArea.X - b.X; Direction.X = MathF.Abs(Direction.X); }
            if (b.X + b.Width > PenArea.X + PenArea.Width) { Position.X -= b.X + b.Width - (PenArea.X + PenArea.Width); Direction.X = -MathF.Abs(Direction.X); }
            if (b.Y < PenArea.Y) { Position.Y += PenArea.Y - b.Y; Direction.Y = MathF.Abs(Direction.Y); }
            if (b.Y + b.Height > PenArea.Y + PenArea.Height) { Position.Y -= b.Y + b.Height - (PenArea.Y + PenArea.Height); Direction.Y = -MathF.Abs(Direction.Y); }
        }

        public void PlaceRandomlyInPen()
        {
            Position = new Vector2(
                PenArea.X + 60 + Random.Shared.NextSingle() * MathF.Max(1, PenArea.Width - 120),
                PenArea.Y + 50 + Random.Shared.NextSingle() * MathF.Max(1, PenArea.Height - 100));
        }

        /// <summary> Its ink colour in the current theme (so switching themes recolours horses straight away). </summary>
        public new Color Tint => Art.HorseInk(Type);

        public override void Draw()
        {
            base.Tint = Tint;
            float baseScale = Scale;
            Vector2 basePos = Position;
            Scale *= 1f + growPop * 0.35f * MathF.Sin(growPop * MathF.PI);
            Position.Y -= MathF.Abs(MathF.Sin(bob)) * 3f;

            base.Draw();

            Scale = baseScale;
            Position = basePos;
        }

        /// <summary> Name + hunger bar above the horse (only in the pen). </summary>
        public void DrawStatus(bool hovered)
        {
            Rectangle b = Bounds;
            int barW = (int)MathF.Min(60, b.Width * 0.7f);
            int x = (int)(b.X + (b.Width - barW) / 2);
            int y = (int)b.Y - 8;

            if (Fitness >= Balance.MaxFitness)
            {
                UI.TextCentered("MAX", (int)(b.X + b.Width / 2), y - 6, UI.SmallText, Color.DarkGreen);
            }
            else if (FeedCooldown > 0)
            {
                float full = Balance.FeedCooldown(Size);
                float t = 1f - FeedCooldown / full;
                UI.Bar(new Rectangle(x, y, barW, 5), t, Art.HayInk);
            }
            else
            {
                UI.TextCentered("hungry!", (int)(b.X + b.Width / 2), y - 6, UI.SmallText, Toast.Bad);
            }

            if (hovered)
            {
                string[] lines =
                {
                    Name,
                    Description,
                    $"Fitness {Fitness}/{Balance.MaxFitness}",
                    $"Speed {SpeedMph:0.0} mph",
                    $"HP {MaxHealth}  Power {Power}",
                    $"Eats {HayPerFeed} hay per feed",
                    RestCooldown > 0
                        ? $"Resting {RestCooldown:0}s: drop hay for -{Balance.RestSnackSeconds:0}s ({Balance.RestSnackCost(Type, RestCooldown)} hay)"
                        : "Ready to race",
                };
                if (Pets > 0)
                    lines = lines.Append($"Combustion risk {CombustChance * 100:0}% (stop petting!)").ToArray();
                UI.Tooltip(lines, Input.MousePosition);
            }
        }
    }
}
