using HorseClicker;
using Raylib_cs;
using System.Numerics;

namespace HelloWorld;

internal static class Program
{
    [System.STAThread]
    public static void Main()
    {
        Raylib.SetConfigFlags(ConfigFlags.Msaa4xHint | ConfigFlags.VSyncHint | ConfigFlags.ResizableWindow);
        Raylib.InitWindow(Game.ScreenWidth, Game.ScreenHeight, TitleScreen.Title);
        Raylib.SetWindowMinSize(Game.ScreenWidth / 2, Game.ScreenHeight / 2);
        Raylib.SetTargetFPS(60);
        Raylib.SetExitKey(KeyboardKey.Null); // don't quit when Escape is pressed

        Game game = new Game();

        while (!Raylib.WindowShouldClose() && !game.QuitRequested)
        {
            // Where the canvas sits in the window (keeps its shape, black bars if needed)
            float scale = MathF.Min((float)Raylib.GetScreenWidth() / Game.ScreenWidth, (float)Raylib.GetScreenHeight() / Game.ScreenHeight);
            float offsetX = (Raylib.GetScreenWidth() - Game.ScreenWidth * scale) / 2f;
            float offsetY = (Raylib.GetScreenHeight() - Game.ScreenHeight * scale) / 2f;

            UI.CanvasScale = scale;
            UI.CanvasOffset = new Vector2(offsetX, offsetY);

            // Translate the real mouse into game coordinates so all our click checks still work
            Raylib.SetMouseOffset((int)-offsetX, (int)-offsetY);
            Raylib.SetMouseScale(1f / scale, 1f / scale);

            game.Update();

            Raylib.BeginDrawing();
            Raylib.ClearBackground(Color.Black);

            // A 2D camera zooms the whole 1100x660 game to fit the window
            Camera2D camera = new() { Offset = new Vector2(offsetX, offsetY), Zoom = scale };
            Raylib.BeginMode2D(camera);
            Raylib.DrawRectangle(0, 0, Game.ScreenWidth, Game.ScreenHeight, UI.Background);
            game.Draw();
            Raylib.EndMode2D();

            // Black bars outside the game area (covers anything that spilled over the edge)
            int sw = Raylib.GetScreenWidth(), sh = Raylib.GetScreenHeight();
            int gameRight = (int)(offsetX + Game.ScreenWidth * scale), gameBottom = (int)(offsetY + Game.ScreenHeight * scale);
            if (offsetX >= 1)
            {
                Raylib.DrawRectangle(0, 0, (int)MathF.Ceiling(offsetX), sh, Color.Black);
                Raylib.DrawRectangle(gameRight, 0, sw - gameRight, sh, Color.Black);
            }
            if (offsetY >= 1)
            {
                Raylib.DrawRectangle(0, 0, sw, (int)MathF.Ceiling(offsetY), Color.Black);
                Raylib.DrawRectangle(0, gameBottom, sw, sh - gameBottom, Color.Black);
            }
            Raylib.EndDrawing();
        }

        game.Shutdown(); // save on the way out (only if a game is running)
        Raylib.CloseWindow();
    }
}
