using Raylib_cs;
using System.Numerics;

namespace HorseClicker
{
    /// <summary>
    /// Small drawing helpers shared by every screen.
    ///
    /// UI.Button() draws a button AND tells you if it was clicked this frame
    /// ("immediate mode" UI). That keeps menus short: one line per button.
    /// </summary>
    public static class UI
    {
        // Set by Program.cs every frame: how the 1100x660 game is zoomed to fit the window
        public static float CanvasScale = 1f;
        public static Vector2 CanvasOffset = Vector2.Zero;

        /// <summary>
        /// Only draw inside this rectangle (game coordinates) until EndClip().
        /// Use this instead of Raylib.BeginScissorMode, which works in real window pixels.
        /// </summary>
        public static void BeginClip(Rectangle r)
        {
            Raylib.BeginScissorMode(
                (int)(CanvasOffset.X + r.X * CanvasScale), (int)(CanvasOffset.Y + r.Y * CanvasScale),
                (int)MathF.Ceiling(r.Width * CanvasScale), (int)MathF.Ceiling(r.Height * CanvasScale));
        }

        public static void EndClip() => Raylib.EndScissorMode();

        /// <summary> Size of all the small print (labels, details, tooltips). Was 10; bump it here to change it everywhere. </summary>
        public const int SmallText = 12;
        private const int SmallLine = SmallText + 3; // line spacing for small print

        // Every colour comes from the current Theme (see Theme.cs), so these follow the player's pick.
        public static Color Background => Theme.Current.Background; // screen, buttons, sidebar
        public static Color Paper => Theme.Current.Paper;            // pop-ups, tooltips
        public static Color Ink => Theme.Current.Ink;                // text and outlines
        public static Color Hover => Shade(20 / 255f);
        public static Color Disabled => Shade(30 / 255f);
        public static Color Muted => Shade(145 / 255f);
        public static Color MoneyGreen => Theme.Current.Good;
        public static Color Selected => Shade(50 / 255f); // picked cards / ON toggles

        /// <summary> Between the background (0) and the ink (1): the theme's version of a grey. </summary>
        public static Color Shade(float t) => Theme.Current.Shade(t);

        /// <summary> The same colour, see-through (0 = invisible, 255 = solid). </summary>
        public static Color Fade(Color c, int alpha) => new(c.R, c.G, c.B, (byte)Math.Clamp(alpha, 0, 255));

        /// <summary> While true, UI.Button ignores clicks (used under pop-up windows). </summary>
        public static bool Blocked;

        public static bool Button(Rectangle r, string label, bool enabled = true, int fontSize = 20, string? subLabel = null, bool selected = false)
        {
            bool hover = Raylib.CheckCollisionPointRec(Input.MousePosition, r);
            Color fill = !enabled ? Disabled : selected ? Selected : hover ? Hover : Background;

            Raylib.DrawRectangleRec(r, fill);
            Raylib.DrawRectangleLinesEx(r, 2, enabled ? Ink : Muted);

            Color textColor = enabled ? Ink : Muted;
            if (subLabel == null)
            {
                TextCentered(label, (int)(r.X + r.Width / 2), (int)(r.Y + (r.Height - fontSize) / 2), fontSize, textColor);
            }
            else
            {
                int top = (int)(r.Y + (r.Height - fontSize - SmallText - 4) / 2);
                TextCentered(label, (int)(r.X + r.Width / 2), top, fontSize, textColor);
                TextCentered(subLabel, (int)(r.X + r.Width / 2), top + fontSize + 4, SmallText, enabled ? MoneyGreen : Muted);
            }

            if (hover && enabled && !Blocked) UI.ShowHandCursor();

            return enabled && !Blocked && Input.ClickedOn(r);
        }

        public static void TextCentered(string text, int centerX, int y, int fontSize, Color color)
        {
            int w = Raylib.MeasureText(text, fontSize);
            Raylib.DrawText(text, centerX - w / 2, y, fontSize, color);
        }

        public static void Bar(Rectangle r, float fraction, Color fill)
        {
            fraction = Math.Clamp(fraction, 0f, 1f);
            Raylib.DrawRectangleRec(r, Shade(25 / 255f));
            Raylib.DrawRectangleRec(new Rectangle(r.X, r.Y, r.Width * fraction, r.Height), fill);
            Raylib.DrawRectangleLinesEx(r, 1, Shade(195 / 255f));
        }

        public static void Tooltip(string[] lines, Vector2 at)
        {
            const int size = SmallText;
            int w = lines.Max(l => Raylib.MeasureText(l, size)) + 16;
            int h = lines.Length * SmallLine + 10;
            int x = (int)at.X + 16;
            int y = (int)at.Y + 16;
            if (x + w > Game.ScreenWidth) x = (int)at.X - w - 8;
            if (y + h > Game.ScreenHeight) y = (int)at.Y - h - 8;

            Raylib.DrawRectangle(x, y, w, h, Paper);
            Raylib.DrawRectangleLines(x, y, w, h, Ink);
            for (int i = 0; i < lines.Length; i++)
                Raylib.DrawText(lines[i], x + 8, y + 6 + i * SmallLine, size, i == 0 ? Ink : Shade(195 / 255f));
        }

        // The mouse cursor is decided each frame, then applied once at the end
        // (raylib makes a brand new cursor every time you set one, so don't spam it)
        private static MouseCursor wantedCursor = MouseCursor.Default;
        private static MouseCursor currentCursor = MouseCursor.Default;
        public static void ShowHandCursor() => wantedCursor = MouseCursor.PointingHand;
        public static void BeginFrameCursor() => wantedCursor = MouseCursor.Default;
        public static void ApplyCursor()
        {
            if (wantedCursor == currentCursor) return;
            currentCursor = wantedCursor;
            Raylib.SetMouseCursor(currentCursor);
        }

        /// <summary> 75.3 -> "1:15", 3725 -> "1:02:05" </summary>
        public static string Time(double seconds)
        {
            TimeSpan t = TimeSpan.FromSeconds(Math.Max(0, seconds));
            return t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes}:{t.Seconds:00}";
        }

        public static string Money(long amount) => amount >= 100_000 ? $"${amount / 1000}k" : $"${amount}";

        /// <summary> A stick-figure stablehand (like the o /|\ / \ in the mockup). </summary>
        public static void StickFigure(int x, int y, bool throwing, Color color)
        {
            Vector2 neck = new(x + 15, y + 14);
            Vector2 hip = new(x + 15, y + 30);
            Raylib.DrawCircleLines(x + 15, y + 7, 6, color);                               // head
            Raylib.DrawLineEx(neck, hip, 2, color);                                          // body
            Raylib.DrawLineEx(neck + new Vector2(0, 3), new Vector2(x + 3, y + (throwing ? 8 : 26)), 2, color);  // left arm
            Raylib.DrawLineEx(neck + new Vector2(0, 3), new Vector2(x + 27, y + (throwing ? 6 : 26)), 2, color); // right arm
            Raylib.DrawLineEx(hip, new Vector2(x + 6, y + 46), 2, color);                    // legs
            Raylib.DrawLineEx(hip, new Vector2(x + 24, y + 46), 2, color);
        }

        /// <summary> Draws an "ink" texture (see Art) stretched into a rectangle. </summary>
        public static void Picture(Texture2D tex, Rectangle dest, Color tint, bool flip = false)
        {
            Rectangle src = new(0, 0, flip ? -tex.Width : tex.Width, tex.Height);
            Raylib.DrawTexturePro(tex, src, dest, Vector2.Zero, 0, tint);
        }

        /// <summary> Draws a texture as big as possible inside a box, keeping its shape. </summary>
        public static void PictureFit(Texture2D tex, Rectangle box, Color tint, bool flip = false)
        {
            float s = MathF.Min(box.Width / tex.Width, box.Height / tex.Height);
            float w = tex.Width * s, h = tex.Height * s;
            Picture(tex, new Rectangle(box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h), tint, flip);
        }
    }

    /// <summary> Little messages that pop up at the top of the screen and fade away. </summary>
    public static class Toast
    {
        public static Color Good => Theme.Current.Good;
        public static Color Bad => Theme.Current.Bad;
        public static Color Info => UI.Shade(205 / 255f);

        private record Message(string Text, Color Color) { public float Life = 3f; }
        private static readonly List<Message> messages = new();

        public static void Show(string text, Color color)
        {
            // Don't stack the same message over and over
            messages.RemoveAll(m => m.Text == text);
            messages.Add(new Message(text, color));
            if (messages.Count > 4) messages.RemoveAt(0);
        }

        public static void Update(float deltaTime)
        {
            foreach (Message m in messages) m.Life -= deltaTime;
            messages.RemoveAll(m => m.Life <= 0);
        }

        public static void Draw(int centerX)
        {
            for (int i = 0; i < messages.Count; i++)
            {
                Message m = messages[i];
                byte alpha = (byte)(255 * Math.Clamp(m.Life / 0.5f, 0f, 1f));
                int w = Raylib.MeasureText(m.Text, 20) + 24;
                int y = 8 + i * 34;
                Raylib.DrawRectangle(centerX - w / 2, y, w, 30, UI.Fade(UI.Background, (int)(alpha * 0.95f)));
                Raylib.DrawRectangleLines(centerX - w / 2, y, w, 30, new Color(m.Color.R, m.Color.G, m.Color.B, alpha));
                UI.TextCentered(m.Text, centerX, y + 6, 20, new Color(m.Color.R, m.Color.G, m.Color.B, alpha));
            }
        }

        public static void Clear() => messages.Clear();
    }

    /// <summary> "+1", "-2", "&lt;3" numbers that float up and fade. </summary>
    public static class FloatingText
    {
        private class Item
        {
            public string Text = "";
            public Vector2 Position;
            public Color Color;
            public int Size;
            public float Life = 1f;
        }
        private static readonly List<Item> items = new();

        public static void Spawn(string text, Vector2 at, Color color, int size = 20)
        {
            at.X += Random.Shared.Next(-8, 9);
            items.Add(new Item { Text = text, Position = at, Color = color, Size = size });
        }

        public static void Update(float deltaTime)
        {
            foreach (Item i in items)
            {
                i.Life -= deltaTime;
                i.Position.Y -= 40 * deltaTime;
            }
            items.RemoveAll(i => i.Life <= 0);
        }

        public static void Draw()
        {
            foreach (Item i in items)
            {
                byte a = (byte)(255 * Math.Clamp(i.Life, 0f, 1f));
                UI.TextCentered(i.Text, (int)i.Position.X, (int)i.Position.Y, i.Size, new Color(i.Color.R, i.Color.G, i.Color.B, a));
            }
        }

        public static void Clear() => items.Clear();
    }
}
