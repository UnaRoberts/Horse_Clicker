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
        private const float CountdownSeconds = 1.5f; // "3, 2, 1" before the start (0.5s each)
        private const float GoShowSeconds = 0.5f;    // "GO!" stays up this long after the start
        private const float StartX = Sidebar.Width + 70; // where horses line up

        private Phase phase = Phase.Choosing;
        private Horse? chosenHorse;
        private int chosenLeague;
        private float countdown;
        private float raceTime;     // seconds since GO!
        private float afterFinishTimer;
        private float pickScroll;
        private bool confirmEnroll;    // the "Enroll in auto-race?" pop-up is showing

        private readonly List<RaceHorse> racers = new();
        private readonly List<RaceHorse> finishOrder = new();
        private long payout;
        private float restGiven;
        private bool playerDied;       // clicked too much: it died on the track this race

        private static float LaneTop => 50;
        private static float LaneHeight => (Game.ScreenHeight - LaneTop) / LaneCount;
        private static float FinishX => Game.ScreenWidth - 50;

        /// <summary> How far a race is (pixels from the start line to the finish). Auto-race runs the same distance. </summary>
        public static float TrackLength => FinishX - StartX;

        public override void OnEnter()
        {
            // If you leave mid-race the race is lost; come back to the picker
            if (phase != Phase.Results) phase = Phase.Choosing;
            if (chosenHorse != null && (!GameState.Current.Horses.Contains(chosenHorse) || GameState.Current.IsAway(chosenHorse))) chosenHorse = null;
        }

        public override void OnExit()
        {
            if ((phase == Phase.Countdown || phase == Phase.Running) && !playerDied)
                Toast.Show("You left the race... your horse wandered home.", Toast.Info);
            if (phase != Phase.Results) phase = Phase.Choosing;
            confirmEnroll = false;
        }

        // ------------------------------------------------------------------ start / finish
        private void StartRace()
        {
            GameState s = GameState.Current;
            League league = Balance.Leagues[chosenLeague];
            if (chosenHorse == null || s.IsAway(chosenHorse)) return;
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
            playerDied = false;
            afterFinishTimer = 0;
            Tutorial.Done(s, Tutorial.Raced);
            countdown = CountdownSeconds;
            raceTime = 0;
            phase = Phase.Countdown;
        }

        private void FinishRace()
        {
            GameState s = GameState.Current;
            League league = Balance.Leagues[chosenLeague];
            RaceHorse mine = racers.First(r => r.IsPlayer);
            phase = Phase.Results;
            if (mine.Dead) { payout = 0; restGiven = 0; return; } // no prize, no rest: it's gone
            int place = mine.Place; // 1..5

            payout = league.Payouts[place - 1];
            restGiven = Balance.RaceRestSeconds[place - 1];
            if (payout > 0) { s.Earn(payout); s.RaceEarnings += payout; }
            if (place == 1) s.RacesWon++;
            if (mine.Owner != null) mine.Owner.RestCooldown = restGiven;

            // Winning every league once unlocks auto-race
            if (place == 1 && !s.LeaguesWon[chosenLeague])
            {
                s.LeaguesWon[chosenLeague] = true;
                if (s.AutoRaceUnlocked)
                    Toast.Show("AUTO-RACE UNLOCKED! Enroll a horse in each league below the START RACE button.", Toast.Good);
                else
                    Toast.Show($"First {league.Name} win! ({s.LeaguesWonCount}/{Balance.Leagues.Length} leagues won for auto-race)", Toast.Good);
            }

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
                    raceTime += deltaTime;
                    base.Update(deltaTime);
                    if (Input.Clicked) ClickRacer();
                    foreach (RaceHorse r in racers)
                    {
                        if (r.Dead) continue;
                        if (r.Place == 0 && r.Position.X >= FinishX)
                        {
                            finishOrder.Add(r);
                            r.Place = finishOrder.Count;
                            r.Position.X = FinishX;
                        }
                    }

                    // Once your horse is in, wait a moment then show results (stragglers finish instantly)
                    // (if your horse died, give the rivals a little longer so you can see it lying there)
                    if (racers.Any(r => r.IsPlayer && (r.Place > 0 || r.Dead)))
                    {
                        afterFinishTimer += deltaTime;
                        if (afterFinishTimer > (playerDied ? 2.5f : 1.2f) || racers.All(r => r.Place > 0 || r.Dead))
                        {
                            foreach (RaceHorse r in racers.Where(r => r.Place == 0 && !r.Dead).OrderByDescending(r => r.Position.X))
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

        // ------------------------------------------------------------------ click boost
        /// <summary> Clicking your horse mid-race: a burst of speed, or death (see Balance.RaceClickRisk). </summary>
        private void ClickRacer()
        {
            RaceHorse? mine = racers.FirstOrDefault(r => r.IsPlayer);
            if (mine == null || mine.Place > 0) return;
            Rectangle b = mine.Bounds;
            Rectangle hit = new(b.X - 10, b.Y - 10, b.Width + 20, b.Height + 20); // they're fast: be generous
            if (!Input.IsOver(hit)) return;

            if (mine.Dead)
            {
                SellCorpse(mine);
                return;
            }

            Vector2 top = new(mine.Position.X - mine.Width / 2, b.Y);
            if (!mine.Push())
            {
                FloatingText.Spawn(">>", top, Color.Black);
                // Red warning: the chance the NEXT click kills it
                FloatingText.Spawn($"{mine.NextClickRisk * 100:0}% death risk", top + new Vector2(0, 20), Toast.Bad, UI.SmallText);
                return;
            }

            // Pushed too hard
            playerDied = true;
            afterFinishTimer = 0;
            GameState s = GameState.Current;
            if (mine.Owner != null)
            {
                s.RecordDeath(mine.Owner, Balance.Leagues[chosenLeague].Name, "was pushed too hard and collapsed mid-race");
                if (chosenHorse == mine.Owner) chosenHorse = null;
            }
            FloatingText.Spawn("X_X", top, Color.Black, 30);
            Toast.Show($"{mine.Name} collapsed on the track and died! Click the corpse to sell it.", Toast.Bad);
        }

        private static void SellCorpse(RaceHorse corpse)
        {
            if (corpse.Sold || !corpse.Dead) return;
            long value = Balance.CorpseValue(corpse.Owner?.Size ?? HorseSize.Small);
            GameState.Current.Earn(value);
            corpse.Sold = true;
            FloatingText.Spawn($"+${value}", corpse.Position, UI.MoneyGreen);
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
                Raylib.DrawText(r.IsPlayer ? $"YOU: {r.Name}" : r.Name, Sidebar.Width + 8, laneTop + 6, UI.SmallText, r.IsPlayer ? Color.Black : UI.Muted);
                if (r.IsPlayer && r.Place == 0)
                {
                    if (r.Dead)
                        Raylib.DrawText(r.Sold ? "DIED (sold)" : "DIED: click the corpse to sell it", Sidebar.Width + 8, laneTop + 20, UI.SmallText, Toast.Bad);
                    else if (phase == Phase.Running)
                        Raylib.DrawText($"click it for a boost ({r.NextClickRisk * 100:0}% death risk)", Sidebar.Width + 8, laneTop + 20, UI.SmallText, Toast.Bad);
                    // ASCII speed lines behind a boosted horse
                    if (!r.Dead && r.Boost > 0)
                    {
                        Rectangle b = r.Bounds;
                        string lines = r.Boost > 0.4f ? "= = =" : r.Boost > 0.2f ? "= =" : "=";
                        int w = Raylib.MeasureText(lines, 20);
                        Raylib.DrawText(lines, (int)b.X - w - 6, (int)(b.Y + b.Height / 2 - 10), 20, Color.Black);
                    }
                    if (r.Dead && !r.Sold && Input.IsOver(r.Bounds)) UI.ShowHandCursor();
                }
                if (r.Place > 0)
                {
                    int lx = (int)FinishX + 18, ly = (int)r.Position.Y - 10;
                    Raylib.DrawRectangle(lx - 3, ly - 2, Raylib.MeasureText(Ordinal(r.Place), 20) + 6, 24, Color.White);
                    Raylib.DrawText(Ordinal(r.Place), lx, ly, 20, r.Place == 1 ? UI.MoneyGreen : Color.Black);
                }
            }

            League league = Balance.Leagues[chosenLeague];
            UI.TextCentered(league.Name, Sidebar.Width + (Game.ScreenWidth - Sidebar.Width) / 2, 12, 20, Color.Black);

            int centerX = Sidebar.Width + (Game.ScreenWidth - Sidebar.Width) / 2;
            float step = CountdownSeconds / 3f;
            if (phase == Phase.Countdown)
            {
                string n = countdown > 2 * step ? "3" : countdown > step ? "2" : "1";
                UI.TextCentered(n, centerX, Game.ScreenHeight / 2 - 40, 80, Color.Black);
            }
            else if (phase == Phase.Running && raceTime < GoShowSeconds)
            {
                UI.TextCentered("GO!", centerX, Game.ScreenHeight / 2 - 40, 80, Color.Black);
            }

            // After your first race you can skip straight to the results
            bool racing = phase == Phase.Countdown || phase == Phase.Running;
            if (racing && GameState.Current.RacesRun > 1 &&
                UI.Button(new Rectangle(Game.ScreenWidth - 150, 8, 136, 34), "Skip >>", true, 20))
                SkipToEnd();

            if (phase == Phase.Results) DrawResults();
        }

        /// <summary>
        /// Runs the rest of the race instantly, in the same small steps as watching it,
        /// so skipping gives exactly the kind of result you'd have seen.
        /// </summary>
        private void SkipToEnd()
        {
            if (phase == Phase.Countdown) phase = Phase.Running;
            const float step = 1f / 60f;
            for (int i = 0; i < 20000 && phase == Phase.Running; i++) // 20000 steps = 5+ minutes of race, never reached
                Update(step);
        }

        private void DrawTrack()
        {
            int screenW = Game.ScreenWidth;
            int screenH = Game.ScreenHeight;

            // Your lane is highlighted
            RaceHorse? mine = racers.FirstOrDefault(r => r.IsPlayer);
            if (mine != null)
                Raylib.DrawRectangle(Sidebar.Width, (int)(mine.Position.Y - LaneHeight * 0.55f), screenW - Sidebar.Width, (int)LaneHeight, new Color(238, 238, 238, 255)); // your lane: light grey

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
            int cx = Sidebar.Width + (Game.ScreenWidth - Sidebar.Width) / 2;
            Rectangle box = new(cx - 230, 150, 460, 360);
            Raylib.DrawRectangleRec(box, new Color(255, 255, 255, 240));
            Raylib.DrawRectangleLinesEx(box, 3, Color.Black);

            RaceHorse mine = racers.First(r => r.IsPlayer);
            string headline = mine.Dead ? $"{mine.Name} DIED" : mine.Place == 1 ? "YOU WON!" : $"{Ordinal(mine.Place)} place";
            UI.TextCentered(headline, cx, (int)box.Y + 16, 40, mine.Dead ? Toast.Bad : mine.Place == 1 ? UI.MoneyGreen : Color.Black);

            int y = (int)box.Y + 70;
            foreach (RaceHorse r in finishOrder)
            {
                Color c = r.IsPlayer ? Color.Black : UI.Muted;
                Raylib.DrawText($"{Ordinal(r.Place)}", (int)box.X + 40, y, 20, c);
                Raylib.DrawText(r.Name, (int)box.X + 100, y, 20, c);
                Raylib.DrawText($"{r.TopMph:0.0} mph", (int)box.X + 330, y, 20, c);
                y += 26;
            }

            if (mine.Dead)
            {
                Raylib.DrawText("DNF", (int)box.X + 40, y, 20, Toast.Bad);
                Raylib.DrawText(mine.Name, (int)box.X + 100, y, 20, Toast.Bad);
                Raylib.DrawText($"pushed {mine.Clicks}x", (int)box.X + 330, y, 20, Toast.Bad);
                y += 26;
            }

            y += 10;
            if (mine.Dead)
            {
                UI.TextCentered("It collapsed from being pushed too hard.", cx, y, 20, UI.Muted);
                y += 26;
                if (!mine.Sold)
                {
                    long value = Balance.CorpseValue(mine.Owner?.Size ?? HorseSize.Small);
                    if (UI.Button(new Rectangle(cx - 110, y - 2, 220, 26), $"Sell the corpse  +${value}", true, UI.SmallText))
                        SellCorpse(mine);
                }
            }
            else
            {
                UI.TextCentered(payout > 0 ? $"Prize: ${payout}" : "No prize this time", cx, y, 20, payout > 0 ? UI.MoneyGreen : UI.Muted);
                y += 26;
                UI.TextCentered($"{mine.Name} needs {restGiven:0}s of rest. A hay snack makes it shorter.", cx, y, UI.SmallText, UI.Muted);
            }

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
            UI.Blocked = UI.Blocked || confirmEnroll; // the pop-up blocks everything underneath
            int left = Sidebar.Width + 20;
            int screenW = Game.ScreenWidth;
            int screenH = Game.ScreenHeight;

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

            UI.BeginClip(listArea);
            for (int i = 0; i < s.Horses.Count; i++)
            {
                Horse h = s.Horses[i];
                int x = left + (i % cols) * (cardW + gap);
                int y = (int)(listTop + (i / cols) * (cardH + gap) - pickScroll);
                Rectangle r = new(x, y, cardW, cardH);

                bool picked = chosenHorse == h;
                bool away = s.IsAway(h); // auto-racing: can't be picked here
                if (UI.Button(r, "", !away, selected: picked) && Input.IsOver(listArea))
                    chosenHorse = h;

                UI.PictureFit(h.Texture, new Rectangle(x + 6, y + 6, 70, cardH - 12), away ? UI.Muted : h.Tint);
                Raylib.DrawText(h.Name, x + 84, y + 8, 20, away ? UI.Muted : Color.Black);
                Raylib.DrawText($"{h.Description} - {h.SpeedMph:0.0} mph", x + 84, y + 30, UI.SmallText, UI.Muted);
                string status = away ? "Auto-racing" : h.IsRested ? "Ready!" : $"Resting {h.RestCooldown:0}s";
                Raylib.DrawText(status, x + 84, y + 45, UI.SmallText, away ? Art.AccentInk : h.IsRested ? UI.MoneyGreen : Toast.Bad);

                // Hay snack: spend hay to cut the rest short
                if (!h.IsRested && !away)
                {
                    int cost = Balance.RestSnackCost(h.Type, h.RestCooldown);
                    if (UI.Button(new Rectangle(x + cardW - 106, y + 42, 98, 18), $"-{Balance.RestSnackSeconds:0}s: {cost} hay", s.Hay >= cost, UI.SmallText)
                        && Input.IsOver(listArea))
                        s.TrySnack(h);
                }
            }
            UI.EndClip();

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
                Raylib.DrawText(l.EntryFee > 0 ? $"Entry ${l.EntryFee}" : "Free entry", rx + 10, ly + 32, UI.SmallText, Color.Black);
                Raylib.DrawText($"Rivals run {l.MinMph:0}-{l.MaxMph:0} mph", rx + 10, ly + 46, UI.SmallText, UI.Muted);
                Raylib.DrawText($"Prizes: ${l.Payouts[0]} / ${l.Payouts[1]} / ${l.Payouts[2]} / ${l.Payouts[3]} / ${l.Payouts[4]}", rx + 10, ly + 60, UI.SmallText, UI.MoneyGreen);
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
                Raylib.DrawText(hint, rx, ly + 4, UI.SmallText, UI.Muted);
            }

            bool ready = chosenHorse != null && chosenHorse.IsRested;
            string sub = chosenHorse == null ? "pick a horse first" : !chosenHorse.IsRested ? $"{chosenHorse.Name} is resting" : $"{chosenHorse.Name} in the {Balance.Leagues[chosenLeague].Name}";
            Rectangle startButton = new(rx, ly + 24, rw, 70);
            if (UI.Button(startButton, "START RACE!", ready, 30, sub))
                StartRace();

            DrawAutoRaceButton(s, rx, ly + 102, rw);
            DrawRules(rx, ly + 156, rw);

            if (confirmEnroll) DrawEnrollPopup(s);
            else if (Tutorial.Guiding(s, Tutorial.Race, Tutorial.Raced))
                PointTutorial(s, new Rectangle(left, listTop - pickScroll, cardW, cardH), new Rectangle(rx, 98, rw, 92), startButton);
        }

        /// <summary> Tutorial "click here" pointers until your first race: pick a horse -> (a race you can afford) -> START RACE. </summary>
        private void PointTutorial(GameState s, Rectangle firstCard, Rectangle freeLeague, Rectangle startButton)
        {
            if (s.Horses.Count == 0)
                Tutorial.Point(Sidebar.ButtonRect(SceneId.Pen), "Buy a horse at Home first");
            else if (chosenHorse == null)
                Tutorial.Point(firstCard, "1. Pick your racer");
            else if (!chosenHorse.IsRested)
                return; // resting: the card already says how long
            else if (Balance.Leagues[chosenLeague].EntryFee > s.Money)
                Tutorial.Point(freeLeague, "2. Pick the free race");
            else
                Tutorial.Point(startButton, "3. Click START RACE!");
        }

        // ------------------------------------------------------------------ auto-race
        /// <summary>
        /// Under START RACE: locked (shows progress), or for the chosen league: Enroll / Pull out.
        /// Each league has its own auto-race slot, so up to 3 horses can auto-race at once.
        /// </summary>
        private void DrawAutoRaceButton(GameState s, int x, int y, int w)
        {
            Rectangle r = new(x, y, w, 44);
            League league = Balance.Leagues[chosenLeague];
            AutoRace auto = s.AutoRaces[chosenLeague];
            if (!s.AutoRaceUnlocked)
            {
                UI.Button(r, "Auto-race (locked)", false, 20, $"win every league once to unlock ({s.LeaguesWonCount}/{Balance.Leagues.Length} won)");
            }
            else if (auto.Horse != null)
            {
                if (UI.Button(r, $"Pull {auto.Horse.Name} out", true, 20, $"auto-racing the {league.Name} ({s.AutoRacersCount}/{Balance.Leagues.Length} leagues busy)"))
                    auto.PullOut();
            }
            else
            {
                // The horse must be rested: you can't skip its rest by sending it straight to auto-race
                bool canEnroll = chosenHorse != null && s.Stablehands.Count > 0 && chosenHorse.IsRested;
                string sub = chosenHorse == null ? $"pick a horse to race the {league.Name} on its own"
                           : s.Stablehands.Count == 0 ? "hire a stablehand first (they bring its snacks)"
                           : !chosenHorse.IsRested ? $"{chosenHorse.Name} has to finish resting first"
                           : $"{chosenHorse.Name} races the {league.Name} on a loop";
                if (UI.Button(r, $"Auto-race the {league.Name}", canEnroll, 20, sub))
                    confirmEnroll = true;
            }
        }

        private void DrawEnrollPopup(GameState s)
        {
            UI.Blocked = false; // this pop-up's own buttons must work
            if (chosenHorse == null) { confirmEnroll = false; return; }
            Horse h = chosenHorse;
            League l = Balance.Leagues[chosenLeague];

            Raylib.DrawRectangle(0, 0, Game.ScreenWidth, Game.ScreenHeight, new Color(0, 0, 0, 140));
            int cx = Sidebar.Width + (Game.ScreenWidth - Sidebar.Width) / 2;
            Rectangle box = new(cx - 330, 120, 660, 360);
            Raylib.DrawRectangleRec(box, UI.Paper);
            Raylib.DrawRectangleLinesEx(box, 3, Color.Black);

            int y = (int)box.Y + 20;
            UI.TextCentered($"Enroll {h.Name} in auto-race?", cx, y, 30, Color.Black); y += 46;
            UI.TextCentered($"{h.Name} will race the {l.Name} over and over,", cx, y, 20, Color.Black); y += 24;
            UI.TextCentered("even while you're at Home or in battle.", cx, y, 20, Color.Black); y += 32;
            UI.TextCentered($"Every race: ${l.EntryFee} entry fee, then a stablehand brings a {Balance.AutoRaceSnackCost(h.Type)}-hay snack.", cx, y, UI.SmallText, UI.Muted); y += 18;
            UI.TextCentered("Watch it on the little track at the bottom of the pen.", cx, y, UI.SmallText, UI.Muted); y += 30;
            UI.TextCentered("No stablehand or not enough hay = EXHAUSTED.", cx, y, 20, Toast.Bad); y += 24;
            UI.TextCentered($"Exhausted horses that keep racing have a {Balance.AutoRaceDeathChance:0%} chance to DIE each race.", cx, y, UI.SmallText, Toast.Bad); y += 18;
            UI.TextCentered($"Want more races? Switch on Sprint on its track: {Balance.AutoRaceSprintBreakSeconds:0}s breaks, but {Balance.SprintStartRisk:0%}+ death risk.", cx, y, UI.SmallText, UI.Muted);

            float by = box.Y + box.Height - 66;
            if (UI.Button(new Rectangle(cx - 210, by, 200, 48), "Enroll!", true, 20))
            {
                s.AutoRaces[chosenLeague].Enroll(s, h);
                Toast.Show($"{h.Name} is off to the {l.Name}! Watch it at the bottom of the pen.", Toast.Good);
                chosenHorse = null;
                confirmEnroll = false;
            }
            if (UI.Button(new Rectangle(cx + 10, by, 200, 48), "Cancel", true, 20))
                confirmEnroll = false;
        }

        private static void DrawRules(int x, int y, int w)
        {
            string[] lines =
            {
                "Feed horses to make them faster.",
                "Bigger horses + wings = more mph.",
                "After racing, horses rest 10-30s.",
                $"Hay snack: {Balance.RestSnackSeconds:0}s less rest ({Balance.RestSnackCost(HorseType.Earth, 99)}/{Balance.RestSnackCost(HorseType.Unicorn, 99)}/{Balance.RestSnackCost(HorseType.Pegasus, 99)}/{Balance.RestSnackCost(HorseType.Alicorn, 99)} hay).",
                "Win every league once to unlock auto-race",
                "(one auto-racer per league).",
            };
            foreach (string l in lines) { Raylib.DrawText(l, x, y, UI.SmallText, UI.Muted); y += 16; }
        }

        private static string Ordinal(int n) => n switch { 1 => "1st", 2 => "2nd", 3 => "3rd", _ => $"{n}th" };
    }
}
