using Raylib_cs;
using System.Numerics;

namespace HorseClicker
{
    /// <summary>
    /// (GDD 4) Pick one of your horses and a league, race 4 rivals, earn money by place.
    /// After a race your horse needs to rest (30s for 1st ... 10s for 5th) so you can't spam races.
    /// </summary>
    public class RaceScene : Scene
    {
        private enum Phase { Choosing, Countdown, Running, Results }

        private const int LaneCount = 5;
        private const float StartX = Sidebar.Width + 70; // where horses line up

        private Phase phase = Phase.Choosing;
        private Horse? chosenHorse;
        private int chosenLeague;
        private float countdown;
        private float afterFinishTimer;
        private float pickScroll;

        private readonly List<RaceHorse> racers = new();
        private readonly List<RaceHorse> finishOrder = new();
        private long payout;
        private float restGiven;

        private static float LaneTop => 50;
        private static float LaneHeight => (Raylib.GetScreenHeight() - LaneTop) / LaneCount;
        private static float FinishX => Raylib.GetScreenWidth() - 50;

        public override void OnEnter()
        {
            // If you leave mid-race the race is lost; come back to the picker
            if (phase != Phase.Results) phase = Phase.Choosing;
            if (chosenHorse != null && !GameState.Current.Horses.Contains(chosenHorse)) chosenHorse = null;
        }

        public override void OnExit()
        {
            if (phase == Phase.Countdown || phase == Phase.Running)
                Toast.Show("You left the race... your horse wandered home.", Toast.Info);
            if (phase != Phase.Results) phase = Phase.Choosing;
        }

        // ------------------------------------------------------------------ start / finish
        private void StartRace()
        {
            GameState s = GameState.Current;
            League league = Balance.Leagues[chosenLeague];
            if (chosenHorse == null) return;
            if (!chosenHorse.IsRested)
            {
                Toast.Show($"{chosenHorse.Name} is still resting!", Toast.Bad);
                return;
            }
            if (league.EntryFee > 0 && !s.TrySpend(league.EntryFee)) return;

            ClearComponents();
            racers.Clear();
            finishOrder.Clear();

            // Your horse goes in a random lane, rivals fill the rest
            int playerLane = Random.Shared.Next(LaneCount);
            for (int lane = 0; lane < LaneCount; lane++)
            {
                RaceHorse r;
                if (lane == playerLane)
                {
                    r = new RaceHorse(chosenHorse.Texture, chosenHorse.Name, chosenHorse.SpeedMph, chosenHorse.Tint) { Owner = chosenHorse };
                }
                else
                {
                    float mph = league.MinMph + Random.Shared.NextSingle() * (league.MaxMph - league.MinMph);
                    HorseType type = (HorseType)Random.Shared.Next(3);
                    r = new RaceHorse(Art.HorseTexture(type), HorseNames.Random(racers.Select(x => x.Name).Append(chosenHorse.Name)), mph, new Color(90, 90, 90, 255));
                }

                // Faster horses look bigger, like grown horses
                float width = MathF.Min(LaneHeight * 1.35f, 70f + (r.TopMph - 18f) * 3.5f);
                r.Scale = width / r.Texture.Width;
                r.Pivot = new Vector2(1f, 0.5f); // Position = nose of the horse
                r.Position = new Vector2(StartX, LaneTop + LaneHeight * (lane + 0.55f));
                racers.Add(r);
                Add(r);
            }

            s.RacesRun++;
            countdown = 3f;
            phase = Phase.Countdown;
        }

        private void FinishRace()
        {
            GameState s = GameState.Current;
            League league = Balance.Leagues[chosenLeague];
            RaceHorse mine = racers.First(r => r.IsPlayer);
            int place = mine.Place; // 1..5

            payout = league.Payouts[place - 1];
            restGiven = Balance.RaceRestSeconds[place - 1];
            if (payout > 0) s.Earn(payout);
            if (place == 1) s.RacesWon++;
            if (mine.Owner != null) mine.Owner.RestCooldown = restGiven;

            phase = Phase.Results;
        }

        // ------------------------------------------------------------------ update
        public override void Update(float deltaTime)
        {
            switch (phase)
            {
                case Phase.Countdown:
                    countdown -= deltaTime;
                    if (countdown <= 0) phase = Phase.Running;
                    break;

                case Phase.Running:
                    base.Update(deltaTime);
                    foreach (RaceHorse r in racers)
                    {
                        if (r.Place == 0 && r.Position.X >= FinishX)
                        {
                            finishOrder.Add(r);
                            r.Place = finishOrder.Count;
                            r.Position.X = FinishX;
                        }
                    }

                    // Once your horse is in, wait a moment then show results (stragglers finish instantly)
                    if (racers.Any(r => r.IsPlayer && r.Place > 0))
                    {
                        afterFinishTimer += deltaTime;
                        if (afterFinishTimer > 1.2f || racers.All(r => r.Place > 0))
                        {
                            foreach (RaceHorse r in racers.Where(r => r.Place == 0).OrderByDescending(r => r.Position.X))
                            {
                                finishOrder.Add(r);
                                r.Place = finishOrder.Count;
                            }
                            FinishRace();
                        }
                    }
                    else afterFinishTimer = 0;
                    break;
            }
        }

        // ------------------------------------------------------------------ draw
        public override void Draw()
        {
            if (phase == Phase.Choosing)
            {
                DrawChooser();
                return;
            }

            DrawTrack();
            base.Draw();

            foreach (RaceHorse r in racers)
            {
                int laneTop = (int)(r.Position.Y - LaneHeight * 0.55f);
                Raylib.DrawText(r.IsPlayer ? $"YOU: {r.Name}" : r.Name, Sidebar.Width + 8, laneTop + 6, 10, r.IsPlayer ? Color.Black : UI.Muted);
                if (r.Place > 0)
                {
                    int lx = (int)FinishX + 18, ly = (int)r.Position.Y - 10;
                    Raylib.DrawRectangle(lx - 3, ly - 2, Raylib.MeasureText(Ordinal(r.Place), 20) + 6, 24, Color.White);
                    Raylib.DrawText(Ordinal(r.Place), lx, ly, 20, r.Place == 1 ? UI.MoneyGreen : Color.Black);
                }
            }

            League league = Balance.Leagues[chosenLeague];
            UI.TextCentered(league.Name, Sidebar.Width + (Raylib.GetScreenWidth() - Sidebar.Width) / 2, 12, 20, Color.Black);

            if (phase == Phase.Countdown)
            {
                string n = countdown > 2 ? "3" : countdown > 1 ? "2" : countdown > 0.15f ? "1" : "GO!";
                int cx = Sidebar.Width + (Raylib.GetScreenWidth() - Sidebar.Width) / 2;
                UI.TextCentered(n, cx, Raylib.GetScreenHeight() / 2 - 40, 80, Color.Black);
            }

            if (phase == Phase.Results) DrawResults();
        }

        private void DrawTrack()
        {
            int screenW = Raylib.GetScreenWidth();
            int screenH = Raylib.GetScreenHeight();

            // Your lane is highlighted
            RaceHorse? mine = racers.FirstOrDefault(r => r.IsPlayer);
            if (mine != null)
                Raylib.DrawRectangle(Sidebar.Width, (int)(mine.Position.Y - LaneHeight * 0.55f), screenW - Sidebar.Width, (int)LaneHeight, new Color(255, 248, 215, 255));

            //  - - - - - -
            for (int lane = 0; lane <= LaneCount; lane++)
            {
                int y = (int)(LaneTop + lane * LaneHeight);
                for (int x = Sidebar.Width; x < screenW; x += 20)
                    Raylib.DrawLine(x, y, x + 10, y, Color.Gray);
            }

            // start and finish lines (checkered)
            Raylib.DrawLine((int)StartX, (int)LaneTop, (int)StartX, screenH, Color.LightGray);
            int sq = 8;
            for (int y = (int)LaneTop, row = 0; y < screenH; y += sq, row++)
                for (int c = 0; c < 2; c++)
                    if ((row + c) % 2 == 0)
                        Raylib.DrawRectangle((int)FinishX + c * sq, y, sq, sq, Color.Black);
        }

        private void DrawResults()
        {
            int cx = Sidebar.Width + (Raylib.GetScreenWidth() - Sidebar.Width) / 2;
            Rectangle box = new(cx - 230, 150, 460, 360);
            Raylib.DrawRectangleRec(box, new Color(255, 255, 255, 240));
            Raylib.DrawRectangleLinesEx(box, 3, Color.Black);

            RaceHorse mine = racers.First(r => r.IsPlayer);
            string headline = mine.Place == 1 ? "YOU WON!" : $"{Ordinal(mine.Place)} place";
            UI.TextCentered(headline, cx, (int)box.Y + 16, 40, mine.Place == 1 ? UI.MoneyGreen : Color.Black);

            int y = (int)box.Y + 70;
            foreach (RaceHorse r in finishOrder)
            {
                Color c = r.IsPlayer ? Color.Black : UI.Muted;
                Raylib.DrawText($"{Ordinal(r.Place)}", (int)box.X + 40, y, 20, c);
                Raylib.DrawText(r.Name, (int)box.X + 100, y, 20, c);
                Raylib.DrawText($"{r.TopMph:0.0} mph", (int)box.X + 330, y, 20, c);
                y += 26;
            }

            y += 10;
            UI.TextCentered(payout > 0 ? $"Prize: ${payout}" : "No prize this time", cx, y, 20, payout > 0 ? UI.MoneyGreen : UI.Muted);
            y += 26;
            UI.TextCentered($"{mine.Name} needs {restGiven:0}s of rest.", cx, y, 10, UI.Muted);

            float by = box.Y + box.Height - 58;
            if (UI.Button(new Rectangle(cx - 210, by, 200, 42), "Pick another"))
                phase = Phase.Choosing;
            if (UI.Button(new Rectangle(cx + 10, by, 200, 42), "Back home"))
            {
                phase = Phase.Choosing;
                RequestedScene = SceneId.Pen;
            }
        }

        // ------------------------------------------------------------------ choosing screen
        private void DrawChooser()
        {
            GameState s = GameState.Current;
            int left = Sidebar.Width + 20;
            int screenW = Raylib.GetScreenWidth();
            int screenH = Raylib.GetScreenHeight();

            Raylib.DrawText("The Racetrack", left, 16, 40, Color.Black);

            // --- 1. pick a horse
            Raylib.DrawText("1. Pick your racer", left, 70, 20, Color.Black);
            if (s.Horses.Count == 0)
            {
                Raylib.DrawText("You don't have any horses yet. Buy one at Home!", left, 100, 20, UI.Muted);
            }

            int cardW = 290, cardH = 62, gap = 8;
            int cols = 2;
            int listTop = 98;
            Rectangle listArea = new(left, listTop, cols * (cardW + gap), screenH - listTop - 10);
            int rows = (s.Horses.Count + cols - 1) / cols;
            if (Input.IsOver(listArea)) pickScroll -= Input.Wheel * 30;
            pickScroll = Math.Clamp(pickScroll, 0, MathF.Max(0, rows * (cardH + gap) - listArea.Height));

            Raylib.BeginScissorMode((int)listArea.X, (int)listArea.Y, (int)listArea.Width, (int)listArea.Height);
            for (int i = 0; i < s.Horses.Count; i++)
            {
                Horse h = s.Horses[i];
                int x = left + (i % cols) * (cardW + gap);
                int y = (int)(listTop + (i / cols) * (cardH + gap) - pickScroll);
                Rectangle r = new(x, y, cardW, cardH);

                bool picked = chosenHorse == h;
                if (UI.Button(r, "", true, selected: picked) && Input.IsOver(listArea))
                    chosenHorse = h;

                UI.PictureFit(h.Texture, new Rectangle(x + 6, y + 6, 70, cardH - 12), h.Tint);
                Raylib.DrawText(h.Name, x + 84, y + 8, 20, Color.Black);
                Raylib.DrawText($"{h.Description} - {h.SpeedMph:0.0} mph", x + 84, y + 32, 10, UI.Muted);
                string status = h.IsRested ? "Ready!" : $"Resting {h.RestCooldown:0}s";
                Raylib.DrawText(status, x + 84, y + 45, 10, h.IsRested ? UI.MoneyGreen : Toast.Bad);
            }
            Raylib.EndScissorMode();

            // --- 2. pick a league
            int rx = left + cols * (cardW + gap) + 16;
            int rw = screenW - rx - 20;
            Raylib.DrawText("2. Pick a race", rx, 70, 20, Color.Black);
            int ly = 98;
            for (int i = 0; i < Balance.Leagues.Length; i++)
            {
                League l = Balance.Leagues[i];
                Rectangle r = new(rx, ly, rw, 92);
                if (UI.Button(r, "", true, selected: chosenLeague == i))
                    chosenLeague = i;

                Raylib.DrawText(l.Name, rx + 10, ly + 8, 20, Color.Black);
                Raylib.DrawText(l.EntryFee > 0 ? $"Entry ${l.EntryFee}" : "Free entry", rx + 10, ly + 32, 10, Color.Black);
                Raylib.DrawText($"Rivals run {l.MinMph:0}-{l.MaxMph:0} mph", rx + 10, ly + 46, 10, UI.Muted);
                Raylib.DrawText($"Prizes: ${l.Payouts[0]} / ${l.Payouts[1]} / ${l.Payouts[2]} / ${l.Payouts[3]} / ${l.Payouts[4]}", rx + 10, ly + 60, 10, UI.MoneyGreen);
                ly += 100;
            }

            // Odds hint
            if (chosenHorse != null)
            {
                League l = Balance.Leagues[chosenLeague];
                string hint = chosenHorse.SpeedMph >= l.MaxMph ? "Your horse should win this easily!"
                            : chosenHorse.SpeedMph >= (l.MinMph + l.MaxMph) / 2 ? "Good odds!"
                            : chosenHorse.SpeedMph >= l.MinMph ? "It'll be close..."
                            : "Your horse is outclassed here.";
                Raylib.DrawText(hint, rx, ly + 4, 10, UI.Muted);
            }

            bool ready = chosenHorse != null && chosenHorse.IsRested;
            string sub = chosenHorse == null ? "pick a horse first" : !chosenHorse.IsRested ? $"{chosenHorse.Name} is resting" : $"{chosenHorse.Name} in the {Balance.Leagues[chosenLeague].Name}";
            if (UI.Button(new Rectangle(rx, ly + 24, rw, 70), "START RACE!", ready, 30, sub))
                StartRace();

            DrawRules(rx, ly + 110, rw);
        }

        private static void DrawRules(int x, int y, int w)
        {
            string[] lines =
            {
                "Feed horses to make them faster.",
                "Bigger horses + Pegasus wings = more mph.",
                "After racing, horses rest 10-30s.",
            };
            foreach (string l in lines) { Raylib.DrawText(l, x, y, 10, UI.Muted); y += 14; }
        }

        private static string Ordinal(int n) => n switch { 1 => "1st", 2 => "2nd", 3 => "3rd", _ => $"{n}th" };
    }
}
