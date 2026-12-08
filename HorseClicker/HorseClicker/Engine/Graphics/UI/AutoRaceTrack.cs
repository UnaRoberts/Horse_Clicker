using Raylib_cs;

namespace HorseClicker;

/// <summary>
/// The little auto-race track along the bottom of the pen (it replaced the old Horses / Hay / $$$ bar).
/// Locked: says how to unlock it. Unlocked but empty: says how to enroll. Racing: five tiny lanes,
/// your horse highlighted, plus its stats and a "Pull out" button.
/// </summary>
public static class AutoRaceTrack
{
    private static readonly Color LaneLine = new(215, 215, 215, 255);
    private static readonly Color MyLane = new(238, 238, 238, 255);
    private static readonly Color TiredLane = new(255, 225, 225, 255);

    public static void Draw(GameState s, Rectangle bar)
    {
        AutoRace auto = s.AutoRace;
        Raylib.DrawRectangleRec(bar, Color.White);
        Raylib.DrawRectangleLinesEx(bar, 1, new Color(200, 200, 200, 255));
        int cx = (int)(bar.X + bar.Width / 2);
        int y = (int)bar.Y;

        if (!s.AutoRaceUnlocked)
        {
            UI.TextCentered("AUTO-RACE (locked)", cx, y + 10, UI.SmallText, Color.Black);
            string progress = string.Join("   ", Balance.Leagues.Select((l, i) => $"{l.Name}: {(s.LeaguesWon[i] ? "won!" : "not yet")}"));
            UI.TextCentered($"Win every league once to unlock.   {progress}", cx, y + 28, UI.SmallText, UI.Muted);
            return;
        }

        Horse? horse = auto.Horse;
        if (horse == null)
        {
            UI.TextCentered("AUTO-RACE", cx, y + 10, UI.SmallText, Color.Black);
            UI.TextCentered("Enroll a horse on the Race screen and it earns money here on its own.", cx, y + 28, UI.SmallText, UI.Muted);
            return;
        }

        // --- info column
        int left = (int)bar.X + 8;
        League league = Balance.Leagues[auto.League];
        Raylib.DrawText(horse.Name, left, y + 1, UI.SmallText, Color.Black);
        Raylib.DrawText(league.Name, left, y + 14, UI.SmallText, UI.Muted);
        Raylib.DrawText($"Races {auto.Races}  net ${auto.Earned}", left, y + 27, UI.SmallText, auto.Earned >= 0 ? UI.MoneyGreen : Toast.Bad);
        string status = auto.State switch
        {
            AutoRace.Phase.WaitingForDecision => "EXHAUSTED!",
            AutoRace.Phase.Racing => auto.Exhausted ? "Racing EXHAUSTED" : "Racing...",
            _ => $"Next race in {auto.BreakLeft:0}s",
        };
        Raylib.DrawText(status, left, y + 40, UI.SmallText, auto.Exhausted ? Toast.Bad : UI.Muted);

        // --- track
        Rectangle pullOut = new(bar.X + bar.Width - 72, bar.Y + 6, 66, bar.Height - 12);
        float x0 = bar.X + 158, x1 = pullOut.X - 8;
        float laneH = (bar.Height - 4) / AutoRace.Lanes;
        float top = bar.Y + 2;
        for (int lane = 0; lane < AutoRace.Lanes; lane++)
        {
            float ly = top + lane * laneH;
            if (lane == auto.PlayerLane)
                Raylib.DrawRectangle((int)x0, (int)ly, (int)(x1 - x0), (int)MathF.Ceiling(laneH), auto.Exhausted ? TiredLane : MyLane);
            Raylib.DrawLine((int)x0, (int)(ly + laneH), (int)x1, (int)(ly + laneH), LaneLine);
        }
        Raylib.DrawLine((int)x0, (int)top, (int)x0, (int)(top + laneH * AutoRace.Lanes), Color.LightGray); // start
        for (int row = 0; row * 4 < laneH * AutoRace.Lanes; row++)                                        // finish (checkered)
            for (int c = 0; c < 2; c++)
                if ((row + c) % 2 == 0)
                    Raylib.DrawRectangle((int)x1 - 8 + c * 4, (int)top + row * 4, 4, 4, Color.Black);

        // --- racers (during the break they wait at the finish)
        float runWidth = x1 - x0 - 30;
        for (int lane = 0; lane < AutoRace.Lanes; lane++)
        {
            bool mine = lane == auto.PlayerLane;
            float progress = auto.State == AutoRace.Phase.Racing ? MathF.Min(1f, auto.Timer / auto.FinishTimes[lane]) : 1f;
            float hx = x0 + 4 + progress * runWidth;
            float ly = top + lane * laneH;
            Color ink = mine ? (auto.Exhausted ? Toast.Bad : Art.HorseInk(auto.LaneTypes[lane])) : new Color(150, 150, 150, 255);
            UI.PictureFit(Art.HorseTexture(auto.LaneTypes[lane]), new Rectangle(hx, ly, 20, laneH), ink);
            if (mine && progress >= 1f && auto.Places[lane] > 0)
                Raylib.DrawText(AutoRace.Ordinal(auto.Places[lane]), (int)hx - 24, (int)ly, 10, Color.Black);
        }

        // --- what just happened (between races)
        if (auto.State != AutoRace.Phase.Racing && auto.News.Length > 0)
        {
            int tw = Raylib.MeasureText(auto.News, UI.SmallText) + 12;
            int tx = (int)((x0 + x1) / 2 - tw / 2), ty = (int)(bar.Y + bar.Height / 2 - 9);
            Raylib.DrawRectangle(tx, ty, tw, 18, new Color(255, 255, 255, 235));
            Raylib.DrawRectangleLines(tx, ty, tw, 18, Color.Black);
            Raylib.DrawText(auto.News, tx + 6, ty + 3, UI.SmallText, auto.Exhausted ? Toast.Bad : Color.Black);
        }

        if (UI.Button(pullOut, "Pull out", true, UI.SmallText))
            auto.PullOut();
    }
}
