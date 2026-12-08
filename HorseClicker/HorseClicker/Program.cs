using HorseClicker;
using Raylib_cs;

namespace HelloWorld;

internal static class Program
{
    [System.STAThread]
    public static void Main()
    {
        Raylib.SetConfigFlags(ConfigFlags.Msaa4xHint | ConfigFlags.VSyncHint);
        Raylib.InitWindow(Game.ScreenWidth, Game.ScreenHeight, "My Multiple Ponies");
        Raylib.SetTargetFPS(60);
        Raylib.SetExitKey(KeyboardKey.Null); // don't quit when Escape is pressed

        Game game = new Game();

        while (!Raylib.WindowShouldClose())
        {
            game.Update();
            Raylib.BeginDrawing();
            Raylib.ClearBackground(Color.White);
            game.Draw();
            Raylib.EndDrawing();
        }

        game.Shutdown(); // save on the way out
        Raylib.CloseWindow();
    }
}
