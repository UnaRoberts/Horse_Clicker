using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using Raylib_cs;

namespace HorseClicker
{
    internal class Hay : Sprite
    {
     


        public int Speed { get; private set; }

        public Hay(Texture2D texture) : base(texture)
        {
            this.Speed = 100;
            showBounds = true; // to see bounding box
        }

        public override void Update(float deltaTime)
        {

            UpdateMove(deltaTime);


            if (Input.ClickedOn(Bounds))
            {
                Console.WriteLine("Hay clicked!");
            }
        }

        public Vector2 Direction = new(1, 0);
        // A horse can move
        private void UpdateMove(float deltaTime)
        {
            Position += Direction * Speed * deltaTime;

            // Bounce off the edges of the pen (right of the sidebar, inside the window)
            Rectangle b = Bounds;
            if ((b.X < Sidebar.Width && Direction.X < 0) ||
                (b.X + b.Width > Raylib.GetScreenWidth() && Direction.X > 0))
                Direction.X = -Direction.X;

            if ((b.Y < 0 && Direction.Y < 0) ||
                (b.Y + b.Height > Raylib.GetScreenHeight() && Direction.Y > 0))
                Direction.Y = -Direction.Y;
        }



        // --- Behaviors ---
        //should be eaten almost right away but appear on screen for a moment 
        private float roamTimer;

        private void Roam(float deltaTime)
        {
            roamTimer -= deltaTime;
            if (roamTimer <= 0)
            {
                float angle = Random.Shared.NextSingle() * MathF.Tau; // 0–360°
                Direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                roamTimer = 2f + Random.Shared.NextSingle() * 3f;     // wait 2–5s
            }
        }

         private void getEaten(float deltaTime)
        {
            roamTimer -= deltaTime;
            if (roamTimer <= 0)
            {
                float angle = Random.Shared.NextSingle() * MathF.Tau; // 0–360°
                Direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                roamTimer = 2f + Random.Shared.NextSingle() * 3f;     // wait 2–5s
            }
        }
    }
}
