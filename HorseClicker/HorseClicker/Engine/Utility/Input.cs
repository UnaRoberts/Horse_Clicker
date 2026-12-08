using Raylib_cs;
using System.Numerics;

namespace HorseClicker
{
    public static class Input
    {
        // True only on the frame the left mouse button goes down
        public static bool Clicked => Raylib.IsMouseButtonPressed(MouseButton.Left);

        // True while the left mouse button is held
        public static bool Held => Raylib.IsMouseButtonDown(MouseButton.Left);

        // True only on the frame the left mouse button is let go
        public static bool Released => Raylib.IsMouseButtonReleased(MouseButton.Left);

        // Mouse wheel movement this frame (positive = up)
        public static float Wheel => Raylib.GetMouseWheelMove();

        // Where the mouse is right now
        public static Vector2 MousePosition => Raylib.GetMousePosition();

        // True if the player clicked inside this rectangle this frame
        public static bool ClickedOn(Rectangle area) =>
            Clicked && Raylib.CheckCollisionPointRec(MousePosition, area);

        public static bool IsOver(Rectangle area) =>
            Raylib.CheckCollisionPointRec(MousePosition, area);
    }
}
