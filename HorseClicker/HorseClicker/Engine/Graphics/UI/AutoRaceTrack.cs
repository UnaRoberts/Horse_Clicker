using Raylib_cs;

namespace HorseClicker;

/// <summary>
/// The little auto-race tracks along the bottom of the pen: one per league, side by side.
/// Locked: says how to unlock auto-race. Empty slot: says how to enroll. Racing: five tiny lanes,
/// your horse highlighted, plus a Sprint toggle and a "Pull out" button.
/// </summary>
public static class AutoRaceTrack
{
    private static readonly Color LaneLine = new(215, 215, 215, 255);
    private static readonly Color MyLane = new(238, 238, 238, 255);
    private static readonly Color TiredLane = new(255, 225, 225, 255);
    private static readonly Color SprintLane = new(255, 238, 215, 255);

    /// <summary> Set while hovering a Sprint button. The pen draws it last so it sits on top of the shop. </summary>
    public static string[]? PendingTooltip;

    public static void Draw(GameState s, Rectangle bar)
    {
        PendingTooltip = null;
        Raylib.DrawRectangleRec(bar, Color.White);
        Raylib.DrawRectangleLinesEx(bar, 1, new Color(200, 200, 200, 255));
        int cx = (int)(bar.X + bar.Width / 2);
        int y = (int)bar.Y;

        if (!s.AutoRaceUnlocked)
        {
            UI.TextCentered("AUTO-RACE (locked)", cx, y + 22, UI.SmallText, Color.Black);
            string progress = string.Join("   ", Balance.Leagues.Select((l, i) => $"{l.Name}: {(s.LeaguesWon[i] ? "won!" : "not yet")}"));
            UI.TextCentered("Win every league once to unlock.", cx, y + 42, UI.SmallText, UI.Muted);
            UI.TextCentered(progress, cx, y + 58, UI.SmallText, UI.Muted);
            return;
        }

        // One column per league
        const int gap = 6;
        int count = s.AutoRaces.Length;
        float colW = (bar.Width - 8 - gap * (count - 1)) / count;
        for (int i = 0; i < count; i++)
        {
            Rectangle col = new(bar.X + 4 + i * (colW + gap), bar.Y + 4, colW, bar.Height - 8);
            if (i > 0) Raylib.DrawLine((int)col.X - gap / 2, (int)col.Y, (int)col.X - gap / 2, (int)(col.Y + col.Height), new Color(220, 220, 220, 255));
            DrawSlot(s.AutoRaces[i], col);
        }
    }

    private static void DrawSlot(AutoRace auto, Rectangle col)
    {
        League league = Balance.Leagues[auto.League];
        int x = (int)col.X, y = (int)col.Y;
        Horse? horse = auto.Horse;

        if (horse == null)
        {
            Raylib.DrawText(league.Name, x + 2, y + 2, UI.SmallText, Color.Black);
            Raylib.DrawText("empty slot", x + 2, y + 22, UI.SmallText, UI.Muted);
            Raylib.DrawText("Enroll a horse in this", x + 2, y + 40, UI.SmallText, UI.Muted);
            Raylib.DrawText("league on the Race screen.", x + 2, y + 55, UI.SmallText, UI.Muted);
            return;
        }

        // --- header: horse name, league, net money
        string net = $"${auto.Earned}";
        Raylib.DrawText(Fit(horse.Name, (int)col.Width - Raylib.MeasureText(net, UI.SmallText) - 8), x + 2, y + 1, UI.SmallText, Color.Black);
        Raylib.DrawText(net, (int)(col.X + col.Width) - Raylib.MeasureText(net, UI.SmallText) - 2, y + 1, UI.SmallText, auto.Earned >= 0 ? UI.MoneyGreen : Toast.Bad);

        // --- track
        float x0 = col.X + 2, x1 = col.X + col.Width - 2;
        float top = col.Y + 16, trackH = col.Height - 16 - 24;
        float laneH = trackH / AutoRace.Lanes;
        for (int lane = 0; lane < AutoRace.Lanes; lane++)
        {
            float ly = top + lane * laneH;
            if (lane == auto.PlayerLane)
                Raylib.DrawRectangle((int)x0, (int)ly, (int)(x1 - x0), (int)MathF.Ceiling(laneH), auto.Exhausted ? TiredLane : auto.Sprint ? SprintLane : MyLane);
            Raylib.DrawLine((int)x0, (int)(ly + laneH), (int)x1, (int)(ly + laneH), LaneLine);
        }
        Raylib.DrawLine((int)x0, (int)top, (int)x0, (int)(top + trackH), Color.LightGray); // start
        for (int row = 0; row * 4 < trackH; row++)                                          // finish (checkered)
            for (int c = 0; c < 2; c++)
                if ((row + c) % 2 == 0)
                    Raylib.DrawRectangle((int)x1 - 8 + c * 4, (int)top + row * 4, 4, 4, Color.Black);

        // racers (during the break they wait at the finish)
        float runWidth = x1 - x0 - 26;
        for (int lane = 0; lane < AutoRace.Lanes; lane++)
        {
            bool mine = lane == auto.PlayerLane;
            float progress = auto.State == AutoRace.Phase.Racing ? MathF.Min(1f, auto.Timer / auto.FinishTimes[lane]) : 1f;
            float hx = x0 + 2 + progress * runWidth;
            float ly = top + lane * laneH;
            Color ink = mine ? (auto.Exhausted ? Toast.Bad : Art.HorseInk(auto.LaneTypes[lane])) : new Color(150, 150, 150, 255);
            UI.PictureFit(Art.HorseTexture(auto.LaneTypes[lane]), new Rectangle(hx, ly, 18, laneH), ink);
        }

        // what just happened (between races)
        if (auto.State != AutoRace.Phase.Racing && auto.News.Length > 0)
        {
            string news = Fit(auto.News, (int)col.Width - 16);
            int tw = Raylib.MeasureText(news, UI.SmallText) + 10;
            int tx = (int)(col.X + col.Width / 2 - tw / 2), ty = (int)(top + trackH / 2 - 9);
            Raylib.DrawRectangle(tx, ty, tw, 18, new Color(255, 255, 255, 235));
            Raylib.DrawRectangleLines(tx, ty, tw, 18, Color.Black);
            Raylib.DrawText(news, tx + 5, ty + 3, UI.SmallText, auto.Exhausted ? Toast.Bad : Color.Black);
        }

        // --- footer: status, Sprint toggle, Pull out
        int fy = (int)(col.Y + col.Height - 21);
        Rectangle pull = new(col.X + col.Width - 46, fy, 46, 21);
        Rectangle sprint = new(pull.X - 76, fy, 72, 21);
        string status = auto.State switch
        {
            AutoRace.Phase.WaitingForDecision => "EXHAUSTED!",
            AutoRace.Phase.Racing => auto.Exhausted ? "Racing tired" : "Racing...",
            _ => $"Next in {auto.BreakLeft:0}s",
        };
        Raylib.DrawText(Fit(status, (int)(sprint.X - col.X) - 4), x + 2, fy + 5, UI.SmallText, auto.Exhausted ? Toast.Bad : UI.Muted);

        string sprintLabel = auto.Sprint ? $"Sprint {auto.SprintRisk:0%}" : "Sprint";
        if (UI.Button(sprint, sprintLabel, true, UI.SmallText, selected: auto.Sprint))
        {
            auto.Sprint = !auto.Sprint;
            Toast.Show(auto.Sprint
                ? $"{horse.Name} is SPRINTING: {Balance.AutoRaceSprintBreakSeconds:0}s breaks, but a {auto.SprintRisk:0%} chance to die each race (+{Balance.SprintRiskPerRace:0%} every race)."
                : $"{horse.Name} is back to a safe pace. (Its strain only resets when you pull it out.)",
                auto.Sprint ? Toast.Bad : Toast.Info);
        }
        if (Input.IsOver(sprint))
            PendingTooltip = (new[]
            {
                "Sprint: races every few seconds instead of every 12s.",
                $"But each sprint race has a {auto.SprintRisk:0%} chance the horse DIES,",
                $"and the risk grows {Balance.SprintRiskPerRace:0%} with every sprint race.",
                "Pull it out to rest and eat: that resets the risk.",
            });

        if (UI.Button(pull, "Pull out", true, UI.SmallText))
            auto.PullOut();
    }

    /// <summary> Cuts text with "..." so it fits in maxWidth pixels. </summary>
    private static string Fit(string text, int maxWidth)
    {
        if (Raylib.MeasureText(text, UI.SmallText) <= maxWidth) return text;
        while (text.Length > 1 && Raylib.MeasureText(text + "...", UI.SmallText) > maxWidth) text = text[..^1];
        return text + "...";
    }
}
