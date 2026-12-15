using Raylib_cs;
using System.Numerics;

namespace HorseClicker
{
    /// <summary>
    /// New-game tutorials (playtesters hesitated early on, so these tell you exactly what to click).
    ///
    /// Two parts:
    ///  1. A pop-up the first time something comes up (start of a new game, pen full, first Race tab, first Battle tab).
    ///     "Got it!" closes it, "Skip tutorials" turns every tutorial off for this ranch.
    ///  2. After the pop-up, a pulsing "click here" pointer on the next thing to do, until you've done it.
    ///     Scenes ask for pointers with Tutorial.Point(...); the Game draws them on top of everything.
    ///
    /// Progress is saved per save slot (GameState.TutorialFlags / TutorialsOff), so a new game starts fresh.
    /// Settings > "Tutorials" decides whether new games get them at all.
    /// </summary>
    public static class Tutorial
    {
        // Flags saved in GameState.TutorialFlags. "Seen" = the pop-up was closed; "done" = the player did the thing.
        public const string Welcome = "welcome";       // pop-up: how to feed your horse (start of a new game)
        public const string FedHorse = "fedHorse";     // done: fed a horse by hand
        public const string FedThree = "fed3";         // done: 3 hand feeds -> point at the Race button until you open it
        private const int FeedsBeforeRacing = 3;
        public const string PenFull = "penFull";       // pop-up: the pen is full, upgrade it (or go race for money)
        public const string PenUpgraded = "penUpgraded"; // done: bought a bigger pen
        public const string Race = "race";             // pop-up: first time on the Race tab
        public const string Raced = "raced";           // done: started a race
        public const string Battle = "battle";         // pop-up: first time on the Battle tab
        public const string Fought = "fought";         // done: started a battle
        public const string AchievementPopup = "achievement"; // pop-up: your first achievement -> Menu -> Achievements -> pick a theme
                                                         // (this one is once per player, not per ranch: Settings.AchievementTour)
        private static string earnedName = "";

        /// <summary> The pop-up showing right now (null = none). It blocks the game like the other pop-ups. </summary>
        public static string? Showing { get; private set; }
        public static bool IsShowing => Showing != null;

        public static bool Has(GameState s, string flag) => s.TutorialFlags.Contains(flag);

        /// <summary> Marks something as done (e.g. the first feed). Safe to call every time. </summary>
        public static void Done(GameState s, string flag) => s.TutorialFlags.Add(flag);

        /// <summary> The player fed a horse by hand: counts up to FeedsBeforeRacing (saved as fed1, fed2, fed3). </summary>
        public static void CountFeed(GameState s)
        {
            Done(s, FedHorse);
            for (int i = 1; i <= FeedsBeforeRacing; i++)
                if (s.TutorialFlags.Add($"fed{i}")) return;
        }

        /// <summary> True while the pointer for a step should show: its pop-up was seen but the player hasn't done it yet. </summary>
        public static bool Guiding(GameState s, string seen, string done) =>
            !s.TutorialsOff && !IsShowing && Has(s, seen) && !Has(s, done);

        public static void Reset()
        {
            Showing = null;
            pointers.Clear();
        }

        // ------------------------------------------------------------------ when pop-ups appear
        /// <summary> Called by the Game every frame (while nothing else is blocking) to open the next pop-up that's due. </summary>
        public static void Check(GameState s, SceneId scene)
        {
            if (IsShowing) return;
            Achievement? just = Achievements.JustUnlocked;
            Achievements.JustUnlocked = null;
            if (s.TutorialsOff) return;

            if (just != null && Settings.AchievementTour == 0)
            {
                earnedName = just.Name;
                Open(AchievementPopup);
                return;
            }

            switch (scene)
            {
                case SceneId.Pen:
                    if (!Has(s, Welcome)) Open(Welcome);
                    // Only once the feeding lesson is over, so two lessons don't pile up
                    else if (s.PenFull && s.NextPenCost >= 0 && !Has(s, PenFull) && (Has(s, FedHorse) || s.Horses.Count > 1)) Open(PenFull);
                    break;
                case SceneId.Race:
                    if (!Has(s, Race)) Open(Race);
                    break;
                case SceneId.Battle:
                    if (!Has(s, Battle)) Open(Battle);
                    break;
            }
        }

        private static void Open(string step) => Showing = step;

        private static void Close(GameState s, bool skipAll)
        {
            if (Showing == AchievementPopup)
            {
                Settings.AchievementTour = skipAll ? 2 : 1;
                Settings.Save();
            }
            else if (Showing != null) s.TutorialFlags.Add(Showing);
            if (skipAll)
            {
                s.TutorialsOff = true;
                Toast.Show("Tutorials skipped. Turn them back on for new games in Settings.", Toast.Info);
            }
            Showing = null;
        }

        /// <summary> Esc closes the pop-up like "Got it!". </summary>
        public static void Dismiss(GameState s) => Close(s, skipAll: false);

        // ------------------------------------------------------------------ the pop-up
        private record Line(string Text, int Size, Color Color);

        private static Line Big(string t) => new(t, 20, UI.Ink);
        private static Line Small(string t) => new(t, UI.SmallText, UI.Muted);
        private static Line Warn(string t) => new(t, 20, Toast.Bad);
        private static Line Goal(string t) => new(t, 30, UI.Ink);
        private static Line Gap => new("", 8, UI.Ink);

        // Kept SHORT on purpose (playtest: long pop-ups don't get read). The arrows after the pop-up do the teaching.
        private static (string Title, Line[] Lines) Content(GameState s, string step)
        {
            switch (step)
            {
                case Welcome:
                    return ("Welcome to your ranch!", new[]
                    {
                        Big("Buy a horse, then feed it hay to make it grow."),
                        Small("Follow the arrows!"),
                    });

                case PenFull:
                {
                    long cost = s.NextPenCost;
                    return ("Your pen is full!", s.Money < cost
                        ? new[]
                        {
                            Big($"A bigger pen costs ${cost} (Farm upgrades)."),
                            Warn("Not enough money? Go race to win some!"),
                        }
                        : new[]
                        {
                            Big($"Buy a bigger pen under Farm upgrades (${cost})."),
                            Small("Follow the arrows!"),
                        });
                }

                case Race:
                    return ("Racing = money", new[]
                    {
                        Big("Race your horses to win money."),
                        Big("Spend it on more horses!"),
                        Small("Follow the arrows!"),
                    });

                case AchievementPopup:
                    return ("You earned an achievement!", new[]
                    {
                        Goal(earnedName),
                        Gap,
                        Big("Achievements unlock new color themes."),
                        Big("Click Menu, then Achievements, to pick one!"),
                    });

                case Battle:
                {
                    int count = Balance.Territories.Length;
                    return ("Battle rival ranches", new[]
                    {
                        Goal($"WIN ALL {count} BATTLES = YOU WIN THE GAME!"),
                        Gap,
                        Big($"The last one is {Balance.Territories[^1].Name}."),
                        Warn("Horses that fall in battle are gone forever."),
                    });
                }
            }
            return ("", Array.Empty<Line>());
        }

        /// <summary> Draws the pop-up (call after the scene and sidebar). Handles its buttons. </summary>
        public static void Draw(GameState s)
        {
            if (Showing == null) return;
            UI.Blocked = false; // this pop-up's own buttons must work

            var (title, lines) = Content(s, Showing);
            int w = Game.ScreenWidth, h = Game.ScreenHeight;
            int cx = Sidebar.Width + (w - Sidebar.Width) / 2;

            int boxW = Math.Max(520, lines.Max(l => Raylib.MeasureText(l.Text, l.Size)) + 60);
            int boxH = 20 + 46 + lines.Sum(l => l.Size + 6) + 20 + 56;
            Rectangle box = new(cx - boxW / 2, (h - boxH) / 2, boxW, boxH);

            Raylib.DrawRectangle(0, 0, w, h, new Color(0, 0, 0, 140));
            Raylib.DrawRectangleRec(box, UI.Paper);
            Raylib.DrawRectangleLinesEx(box, 3, UI.Ink);
            Raylib.DrawText("TUTORIAL", (int)box.X + 12, (int)box.Y + 8, UI.SmallText, UI.Ink);

            int y = (int)box.Y + 20;
            UI.TextCentered(title, cx, y, 30, UI.Ink);
            y += 46;
            int left = (int)box.X + 30;
            foreach (Line l in lines)
            {
                // Steps line up on the left; everything else is centred
                if (l.Text.Length > 2 && char.IsDigit(l.Text[0]) && l.Text[1] == '.')
                    Raylib.DrawText(l.Text, left, y, l.Size, l.Color);
                else
                    UI.TextCentered(l.Text, cx, y, l.Size, l.Color);
                y += l.Size + 6;
            }

            float by = box.Y + box.Height - 62;
            if (UI.Button(new Rectangle(cx - 220, by, 240, 46), "Got it!", true, 30))
                Close(s, skipAll: false);
            if (UI.Button(new Rectangle(cx + 40, by, 180, 46), "Skip tutorials", true, 20, "for this ranch"))
                Close(s, skipAll: true);
        }

        // ------------------------------------------------------------------ "click here" pointers
        private record Pointer(Rectangle Target, string Label, Vector2? DragFrom);
        private static readonly List<Pointer> pointers = new();

        /// <summary> Asks for a pulsing outline + label on a thing to click. Shown this frame only. </summary>
        public static void Point(Rectangle target, string label) => pointers.Add(new Pointer(target, label, null));

        /// <summary> Like Point, plus a dotted line from where to drag from (the hay bale) to the target. </summary>
        public static void PointDrag(Vector2 from, Rectangle target, string label) => pointers.Add(new Pointer(target, label, from));

        public static void BeginFrame() => pointers.Clear();

        // ------------------------------------------------------------------ first achievement: Menu -> Achievements -> theme
        /// <summary> True while the player should be shown the way to the theme picker. </summary>
        public static bool AchievementTourActive => Settings.AchievementTour == 1;

        /// <summary> In game: point at the Menu button (the Achievements screen is on the title screen). </summary>
        public static void PointToMenu(GameState s)
        {
            if (AchievementTourActive && !s.TutorialsOff && !IsShowing)
                Point(Sidebar.MenuRect, "Menu -> Achievements to pick your theme");
        }

        /// <summary> The player picked an achievement's theme: the tour is done. </summary>
        public static void AchievementThemePicked()
        {
            if (!AchievementTourActive) return;
            Settings.AchievementTour = 2;
            Settings.Save();
        }

        /// <summary> Draws this frame's pointers on top of the game (under any pop-up). </summary>
        public static void DrawPointers()
        {
            if (IsShowing) return;
            float t = (float)Raylib.GetTime();
            float pulse = (MathF.Sin(t * 6f) + 1f) / 2f; // 0..1
            Color ink = UI.Ink;

            foreach (Pointer p in pointers)
            {
                Rectangle r = p.Target;
                float grow = 3 + pulse * 4;
                float ox = MathF.Max(1, r.X - grow), oy = MathF.Max(1, r.Y - grow); // stay on screen (shop tabs touch the edges)
                float ox2 = MathF.Min(Game.ScreenWidth - 1, r.X + r.Width + grow), oy2 = MathF.Min(Game.ScreenHeight - 1, r.Y + r.Height + grow);
                Raylib.DrawRectangleLinesEx(new Rectangle(ox, oy, ox2 - ox, oy2 - oy), 3, ink);

                Vector2 centre = new(r.X + r.Width / 2, r.Y + r.Height / 2);
                if (p.DragFrom is Vector2 from)
                {
                    // dotted line with a dot moving along it, bale -> horse
                    Vector2 d = centre - from;
                    float len = d.Length();
                    for (float k = 0; k < len; k += 14)
                        Raylib.DrawCircleV(from + d * (k / len), 2.5f, ink);
                    Raylib.DrawCircleV(from + d * (t * 0.8f % 1f), 6, UI.Ink);
                }

                // Label beside the target with a bouncing arrow: away from the bale for drags, else toward the middle,
                // unless that side has no room
                const int size = 20, reach = 40;
                int tw = Raylib.MeasureText(p.Label, size) + 20, th = 32;
                bool labelLeft = p.DragFrom is Vector2 bale ? bale.X > centre.X : centre.X > Game.ScreenWidth / 2;
                bool fitsLeft = r.X - reach - tw >= Sidebar.Width;
                bool fitsRight = r.X + r.Width + reach + tw <= Game.ScreenWidth - 4;
                if (labelLeft && !fitsLeft && fitsRight) labelLeft = false;
                else if (!labelLeft && !fitsRight && fitsLeft) labelLeft = true;
                float bounce = pulse * 6;
                float lx, ly;
                Vector2 tail, tip;
                if (r.Y + r.Height < 60)
                {
                    // Along the top edge (the shop tabs): label underneath, arrow pointing up
                    lx = Math.Clamp(centre.X - tw / 2f, 4, Game.ScreenWidth - tw - 4);
                    ly = r.Y + r.Height + reach + bounce;
                    tail = new Vector2(Math.Clamp(centre.X, lx + 12, lx + tw - 12), ly);
                    tip = new Vector2(tail.X, r.Y + r.Height + 8 + bounce);
                }
                else
                {
                    lx = labelLeft ? r.X - reach - tw - bounce : r.X + r.Width + reach + bounce;
                    lx = Math.Clamp(lx, 4, Game.ScreenWidth - tw - 4);
                    ly = Math.Clamp(centre.Y - th / 2f, 4, Game.ScreenHeight - th - 4);
                    float ay = ly + th / 2f;
                    tail = new Vector2(labelLeft ? lx + tw : lx, ay);
                    tip = new Vector2(labelLeft ? r.X - 8 - bounce : r.X + r.Width + 8 + bounce, ay);
                }

                Raylib.DrawRectangle((int)lx, (int)ly, tw, th, ink);
                Raylib.DrawText(p.Label, (int)lx + 10, (int)ly + 6, size, UI.Background);

                Raylib.DrawLineEx(tail, tip, 4, ink);
                Vector2 dir = Vector2.Normalize(tip - tail), side = new(-dir.Y, dir.X);
                Vector2 b = tip - dir * 12 + side * 8, c = tip - dir * 12 - side * 8;
                Raylib.DrawTriangle(tip, b, c, ink); // raylib only draws counter-clockwise triangles,
                Raylib.DrawTriangle(tip, c, b, ink); // so draw both orders (one of them is skipped)
            }
        }
    }
}
