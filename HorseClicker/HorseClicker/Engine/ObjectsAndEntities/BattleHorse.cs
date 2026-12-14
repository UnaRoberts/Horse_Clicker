using Raylib_cs;
using System.Numerics;

namespace HorseClicker
{
    /// <summary>
    /// A horse on the battlefield. Player horses link to their Horse (Owner) so we know
    /// who to remove from the stable if they fall. Enemy horses are made up on the spot.
    /// </summary>
    internal class BattleHorse : Sprite
    {
        public bool IsPlayer;        // which side it's on
        public Horse? Owner;         // the player's horse (null for enemies)
        public string Name;
        public HorseType Type;
        public HorseSize Size;
        public int Hp;
        public int MaxHp;
        public int Power;
        public bool Dead => Hp <= 0;
        public bool Sold;            // corpse already clicked
        public float AttackTimer;
        public BattleHorse? Target; // who it's going after
        public float HitFlash;       // > 0 right after getting hit
        public float Speed => Balance.BattleMoveSpeed * (Balance.HasWings(Type) ? Balance.PegasusMoveBonus : 1f);

        private readonly Color ink;

        public BattleHorse(HorseType type, HorseSize size, string name, bool isPlayer, Horse? owner = null, int bonusHp = 0)
            : base(Art.HorseTexture(type))
        {
            IsPlayer = isPlayer;
            Owner = owner;
            Name = name;
            Type = type;
            Size = size;
            MaxHp = Hp = Balance.Health(type, size) + bonusHp;
            Power = Balance.Power(type, size);
            Scale = Balance.SpriteWidth(size) * 0.85f / Texture.Width;
            ink = isPlayer ? Art.HorseInk(type) : Art.EnemyInk;
            Tint = ink;
            FaceRight(isPlayer); // art faces right; enemies start facing left
        }

        public void FaceRight(bool right)
        {
            float w = MathF.Abs(Source.Width);
            Source.Width = right ? w : -w;
        }

        public void MoveToward(Vector2 target, float deltaTime)
        {
            Vector2 diff = target - Position;
            if (diff.LengthSquared() < 1) return;
            Vector2 dir = Vector2.Normalize(diff);
            dir.Y *= 0.5f; // charge forwards more than sideways, so fights happen in rows
            Position += dir * Speed * deltaTime;
            if (MathF.Abs(dir.X) > 0.1f) FaceRight(dir.X > 0);
        }

        /// <summary> Close enough to bite? (side by side, roughly the same height) </summary>
        /// <param name="boost">0 normally. Grows if nobody has landed a hit for a while (anti-stalemate).</param>
        public bool InReach(BattleHorse other, float boost = 0f)
        {
            float dx = MathF.Abs(other.Position.X - Position.X);
            float dy = MathF.Abs(other.Position.Y - Position.Y);
            return dx < (Width + other.Width) * 0.45f * (1f + boost)
                && dy < (Height + other.Height) * 0.5f * (1f + boost);
        }

        public void Die()
        {
            Rotation = 180; // legs in the air :(
            Tint = new Color(150, 150, 150, 255);
        }

        public override void Update(float deltaTime)
        {
            HitFlash = MathF.Max(0, HitFlash - deltaTime * 4f);
        }

        public override void Draw()
        {
            if (Sold) return;

            Vector2 basePos = Position;
            if (!Dead && HitFlash > 0)
            {
                Position.X += MathF.Sin(HitFlash * 40f) * 4f; // shake when hit
                Tint = new Color(255, 120, 0, 255);
            }
            else if (!Dead) Tint = ink;

            base.Draw();
            Position = basePos;

            if (!Dead) DrawHealth();
            else if (IsPlayer)
            {
                // Your fallen horses keep their name tag, so you can see who died
                Rectangle b = Bounds;
                UI.TextCentered(Name, (int)(b.X + b.Width / 2), (int)(b.Y + b.Height + 2), UI.SmallText, new Color(120, 120, 120, 255));
            }
        }

        private void DrawHealth()
        {
            Rectangle b = Bounds;
            int pip = 7, gap = 2;
            int total = MaxHp * (pip + gap) - gap;
            int x = (int)(b.X + (b.Width - total) / 2);
            int y = (int)b.Y - 12;
            for (int i = 0; i < MaxHp; i++)
            {
                Color c = i < Hp ? (IsPlayer ? new Color(40, 160, 60, 255) : new Color(200, 40, 40, 255)) : new Color(220, 220, 220, 255);
                Raylib.DrawRectangle(x + i * (pip + gap), y, pip, pip, c);
                Raylib.DrawRectangleLines(x + i * (pip + gap), y, pip, pip, new Color(60, 60, 60, 255));
            }
            UI.TextCentered(Name, (int)(b.X + b.Width / 2), y - 14, UI.SmallText, IsPlayer ? Color.Black : Art.EnemyInk);
        }
    }
}
