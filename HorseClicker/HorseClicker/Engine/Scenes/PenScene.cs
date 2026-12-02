using Raylib_cs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace HorseClicker
{
    /// <summary>
    /// Where the player's horses live. This is where the player will be able to see their horses and interact with them.
    /// </summary>

    public class PenScene : Scene
    {
        private readonly List<Horse> horses = new();
        private readonly List<Hay> haybales = new();

        private readonly List<StableHand> stablehands = new();

        private readonly Texture2D horseTexture;
        private readonly Texture2D hayTexture;
        private readonly Texture2D stablehandTexture;

        private readonly Store store;

        public int HorseCount => horses.Count;

        public PenScene()
        {
            horseTexture = Raylib.LoadTexture(Path.Combine(AppContext.BaseDirectory, "Assets", "Horses", "Horse.png"));
            hayTexture = Raylib.LoadTexture(Path.Combine(AppContext.BaseDirectory, "Assets", "Haybales", "Haybale.png"));
            stablehandTexture = Raylib.LoadTexture(Path.Combine(AppContext.BaseDirectory, "Assets", "Stablehands", "Stablehand.png")); //this does not have an image right now

            store = new Store();

            AddHorse(new Vector2(200, 200));
        }

        public void AddHorse(Vector2 position)
        {
            var horse = new Horse(horseTexture) { Position = position };
            horses.Add(horse);
            Add(horse);
        }

        public void AddHay(Vector2 position)
        {
            var hay = new Hay(hayTexture) { Position = position };
            haybales.Add(hay);
            Add(hay);
        }

        public void AddStablehand(Vector2 position)
        {
            var stablehand = new StableHand(stablehandTexture) { Position = position };
            stablehands.Add(stablehand);
            Add(stablehand);
        }

        //public void AddStableHand(Vector2 position)
        //{
        //    var horse = new Horse(horseTexture) { Position = position };
        //    horses.Add(horse);
        //    Add(horse);
        //}

        public override void Update(float deltaTime)
        {
            //if (Raylib.IsKeyPressed(KeyboardKey.H)) // testing shortcut: add a horse
            //    AddHorse(new Vector2(Random.Shared.Next(Sidebar.Width + 50, 700), Random.Shared.Next(50, 430)));
            store.Update(deltaTime);
            base.Update(deltaTime);
        }

        public override void Draw()
        {
            store.Draw();
            base.Draw();
        }

        //function heere to handle the store buttons 
    }
}
