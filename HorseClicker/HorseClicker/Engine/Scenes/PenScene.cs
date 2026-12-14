using Raylib_cs;
using System.Numerics;

namespace HorseClicker
{
    /// <summary>
    /// Home: where the player's horses live (layout from the mockup).
    ///
    ///  [ sidebar ][        pen with horses        ][ hay bale  ][   shop   ]
    ///             [ Horses 3/5 ^   Hay 20/25 ^    ][ stable-   ][  tabs    ]
    ///                                              [ hands     ]
    ///
    /// Click the hay bale to gather hay. DRAG hay from the bale onto a horse to feed it.
    /// Click a horse to pet it.
    /// </summary>
    public class PenScene : Scene
    {
        private readonly Store store = new();
        private readonly List<Hay> flyingHay = new();
        private readonly List<PenCorpse> corpses = new(); // horses that were petted until they exploded
        private GameState? listeningTo; // which GameState we're subscribed to (changes on Restart)

        // Layout
        private const int StripWidth = 90;
        private const int BottomBarHeight = 100; // room for the 3 little auto-race tracks
        private static int StripX => Game.ScreenWidth - Store.Width - StripWidth;
        private static Rectangle Fence => new(Sidebar.Width + 10, 10, StripX - Sidebar.Width - 20, Game.ScreenHeight - BottomBarHeight - 20);
        private static Rectangle BaleArea => new(StripX + 5, 14, StripWidth - 10, 70);

        // Hay dragging
        private bool pressedOnBale;
        private bool dragging;
        private Vector2 pressStart;
        private float baleSquish;

        // Hints pop up as toasts (like "Game saved!"), each one only once per play session
        private readonly HashSet<string> hintsShown = new();
        private string? pendingHint;
        private float pendingHintTimer;
        private const float HintDelaySeconds = 1.5f; // the situation has to last this long before the hint pops up

        public override int ToastCenterX => (Sidebar.Width + StripX) / 2;

        public PenScene()
        {
            Rectangle f = Fence;
            Horse.PenArea = new Rectangle(f.X + 22, f.Y + 40, f.Width - 44, f.Height - 52);
            AsciiBurst.SetWalls(new Rectangle(f.X + 8, f.Y + 8, f.Width - 16, f.Height - 16)); // exploded bits bounce off the fence
            Add(store);
        }

        public override void OnEnter()
        {
            foreach (Horse h in GameState.Current.Horses)
                if (!Raylib.CheckCollisionRecs(h.Bounds, Horse.PenArea))
                    h.PlaceRandomlyInPen();
        }

        public override void Update(float deltaTime)
        {
            GameState s = GameState.Current;
            ListenForStablehands(s);
            UpdateHint(s, deltaTime);

            base.Update(deltaTime); // the store

            foreach (Horse h in s.HorsesHome) // the auto-racer is away at the track
                h.Update(deltaTime);

            foreach (Hay hay in flyingHay.ToList())
            {
                hay.Update(deltaTime);
                if (hay.Arrived)
                {
                    flyingHay.Remove(hay);
                    FloatingText.Spawn("+1", hay.Position, Art.HayInk, UI.SmallText);
                }
            }

            foreach (PenCorpse c in corpses) c.Update(deltaTime);
            AsciiBurst.Update(deltaTime);

            baleSquish = MathF.Max(0, baleSquish - deltaTime * 6f);
            UpdateHayDragging(s);
        }

        private void UpdateHayDragging(GameState s)
        {
            Vector2 mouse = Input.MousePosition;

            if (Input.Clicked)
            {
                if (Input.IsOver(BaleArea))
                {
                    pressedOnBale = true;
                    pressStart = mouse;
                }
                else
                {
                    Horse? petted = HorseUnderMouse(s);
                    PenCorpse? corpse = petted == null ? CorpseUnderMouse() : null;
                    if (petted != null) Pet(s, petted);
                    else if (corpse != null) SellCorpse(s, corpse);
                }
            }

            if (pressedOnBale && Input.Held && !dragging && Vector2.Distance(mouse, pressStart) > 8)
            {
                if (s.Hay >= 1) dragging = true;
                else
                {
                    pressedOnBale = false;
                    Toast.Show("Out of hay! Click the bale to gather some.", Toast.Bad);
                }
            }

            if (Input.Released)
            {
                if (dragging)
                {
                    Horse? target = HorseUnderMouse(s, slack: 15);
                    if (target != null && target.RestCooldown > 0)
                    {
                        // Resting after a race: a hay snack shortens the rest
                        int cost = Balance.RestSnackCost(target.Type, target.RestCooldown);
                        if (s.TrySnack(target))
                            FloatingText.Spawn($"-{Balance.RestSnackSeconds:0}s rest  -{cost} hay",
                                new Vector2(target.Position.X, target.Bounds.Y), Toast.Good, 20);
                    }
                    else if (target != null && s.TryFeed(target))
                        FloatingText.Spawn(target.HayPerFeed > 1 ? $"+1 fit  -{target.HayPerFeed} hay" : "+1 fit",
                            new Vector2(target.Position.X, target.Bounds.Y), Toast.Good, 20);
                }
                else if (pressedOnBale && Input.IsOver(BaleArea))
                {
                    GatherHay(s);
                }
                pressedOnBale = false;
                dragging = false;
            }
        }

        // ------------------------------------------------------------------ petting (and spontaneous combustion)
        private void Pet(GameState s, Horse horse)
        {
            Vector2 top = new(horse.Position.X, horse.Bounds.Y);
            if (!horse.Pet())
            {
                FloatingText.Spawn("<3", top, new Color(230, 60, 120, 255));
                // Red warning once it's getting dangerous (red = warning, like the rest of the game)
                if (horse.CombustChance >= Balance.CombustWarnChance)
                    FloatingText.Spawn($"{horse.CombustChance * 100:0}% hot!", top + new Vector2(0, 20), Toast.Bad, UI.SmallText);
                return;
            }
            Combust(s, horse);
        }

        private void Combust(GameState s, Horse horse)
        {
            AsciiBurst.Explode(horse.Position, horse.Width);
            corpses.Add(new PenCorpse(horse));
            FloatingText.Spawn("*KABOOM*", new Vector2(horse.Position.X, horse.Bounds.Y - 10), Color.Black, 30);
            s.RecordDeath(horse, "the pen", "spontaneously combusted from too much petting");
            Toast.Show($"{horse.Name} spontaneously combusted! Too much love.", Toast.Bad);
        }

        private PenCorpse? CorpseUnderMouse()
        {
            for (int i = corpses.Count - 1; i >= 0; i--)
                if (!corpses[i].Sold && Input.IsOver(corpses[i].Bounds))
                    return corpses[i];
            return null;
        }

        private void SellCorpse(GameState s, PenCorpse corpse)
        {
            s.Earn(corpse.Value);
            corpse.Sold = true;
            corpses.Remove(corpse);
            FloatingText.Spawn($"+${corpse.Value}", corpse.Position, UI.MoneyGreen);
        }

        private void GatherHay(GameState s)
        {
            double got = s.AddHay(s.HayPerClick);
            baleSquish = 1f;
            FloatingText.Spawn($"+{(int)Math.Round(got)}", Input.MousePosition - new Vector2(0, 20), Art.HayInk, 20);
        }

        private static Horse? HorseUnderMouse(GameState s, float slack = 0)
        {
            // The horse drawn on top is the one with the biggest Y, so check those first
            foreach (Horse h in s.HorsesHome.OrderByDescending(h => h.Position.Y))
            {
                Rectangle b = h.Bounds;
                b = new Rectangle(b.X - slack, b.Y - slack, b.Width + slack * 2, b.Height + slack * 2);
                if (Input.IsOver(b))
                    return h;
            }
            return null;
        }

        private void ListenForStablehands(GameState s)
        {
            if (listeningTo == s) return;
            if (listeningTo != null) listeningTo.StablehandFed -= OnStablehandFed;
            s.StablehandFed += OnStablehandFed;
            listeningTo = s;
            flyingHay.Clear();
            corpses.Clear(); // a different ranch (restart / loaded save)
            AsciiBurst.Clear();
        }

        private void OnStablehandFed(int handIndex, Horse horse)
        {
            Vector2 from = StablehandPosition(handIndex) + new Vector2(20, 10);
            Vector2 to = new(horse.Position.X, horse.Position.Y);
            flyingHay.Add(new Hay(from, to));
        }

        private static Vector2 StablehandPosition(int i) => new(StripX + 22, 160 + i * 72);

        // ------------------------------------------------------------------ drawing
        public override void Draw()
        {
            GameState s = GameState.Current;

            DrawPen(s);
            DrawStrip(s);
            DrawBottomBar(s);
            base.Draw(); // the store

            if (dragging)
                Hay.DrawAt(Input.MousePosition);
            else if (AutoRaceTrack.PendingTooltip != null)
                UI.Tooltip(AutoRaceTrack.PendingTooltip, Input.MousePosition);
            else if (s.Stablehands.Count == 0 && Input.IsOver(PlaceholderHandArea))
                UI.Tooltip(new[]
                {
                    "Stablehand (none hired yet)",
                    "Stablehands gather hay and feed your",
                    "hungry horses for you, even while",
                    "you're away at the races.",
                    "Hire one under Stablehands ->",
                }, Input.MousePosition); // drawn last so it sits on top of the shop

            PointTutorial(s);
        }

        /// <summary>
        /// Tutorial "click here" pointers for the pen: buy -> gather -> drag hay onto your horse,
        /// and later "pen full: Farm upgrades -> Pen" (or "go race for money" if you can't afford it).
        /// </summary>
        private static void PointTutorial(GameState s)
        {
            if (Tutorial.Guiding(s, Tutorial.PenFull, Tutorial.PenUpgraded) && s.PenFull && s.NextPenCost >= 0)
            {
                long cost = s.NextPenCost;
                if (s.Money < cost) Tutorial.Point(Sidebar.ButtonRect(SceneId.Race), $"Race to win ${cost - s.Money} more for a bigger pen");
                else if (!Store.PenButtonVisible) Tutorial.Point(Store.ScrollHintFor(Store.PenButton), $"Scroll {Store.ScrollWord(Store.PenButton)} to Farm upgrades");
                else Tutorial.Point(Store.PenButton, "Buy a bigger pen!");
                return;
            }

            // Fed a horse 3 times and never visited the Race tab: time to race it
            if (Tutorial.Guiding(s, Tutorial.FedThree, Tutorial.Race))
            {
                Tutorial.Point(Sidebar.ButtonRect(SceneId.Race), "Click Race to race your horse!");
                return;
            }

            if (!Tutorial.Guiding(s, Tutorial.Welcome, Tutorial.FedHorse) || s.NeedsRescue) return;
            if (s.Horses.Count == 0)
            {
                if (!Store.FirstHorseButtonVisible) Tutorial.Point(Store.ScrollHintFor(Store.FirstHorseButton), $"Scroll {Store.ScrollWord(Store.FirstHorseButton)} to Buy a horse");
                else Tutorial.Point(Store.FirstHorseButton, "1. Buy your first horse");
                return;
            }

            Horse? hungry = s.HorsesHome.FirstOrDefault(h => h.IsHungry);
            if (hungry == null) return; // just ate: wait until it's hungry again
            if (s.Hay < hungry.HayPerFeed)
                Tutorial.Point(BaleArea, "2. Click the hay bale to gather hay");
            else
            {
                Rectangle bale = BaleArea;
                Tutorial.PointDrag(new Vector2(bale.X + bale.Width / 2, bale.Y + bale.Height / 2), hungry.Bounds,
                    $"3. Drag hay from the bale onto {hungry.Name}");
            }
        }

        // The grey "empty" stablehand and its "hire under Stablehands" note
        private static Rectangle PlaceholderHandArea => new(StripX + 4, StablehandPosition(0).Y - 4, StripWidth - 8, 84);

        private void DrawPen(GameState s)
        {
            Rectangle f = Fence;
            Raylib.DrawRectangleRec(f, Color.White);
            UI.Picture(Art.Pen, f, Art.FenceInk);

            // Horses further down the screen are drawn last so they appear in front
            List<Horse> ordered = s.HorsesHome.OrderBy(h => h.Position.Y).ToList();
            Horse? hovered = dragging || pressedOnBale ? null : HorseUnderMouse(s);
            Horse? dropTarget = dragging ? HorseUnderMouse(s, slack: 15) : null;

            // Charred corpses lie under the living horses
            foreach (PenCorpse c in corpses) c.Draw();

            foreach (Horse h in ordered)
            {
                if (h == dropTarget)
                {
                    Color c = h.IsHungry ? new Color(60, 180, 60, 255) : new Color(200, 60, 60, 255);
                    Raylib.DrawRectangleLinesEx(h.Bounds, 2, c);
                }
                h.Draw();
            }

            foreach (Horse h in ordered) h.DrawStatus(false);
            DrawRescue(s, f);
            foreach (Hay hay in flyingHay) hay.Draw();
            AsciiBurst.Draw();
            hovered?.DrawStatus(true);

            // Hovering a corpse: it can be sold, like the ones after a battle
            if (hovered == null && !dragging && !pressedOnBale && CorpseUnderMouse() is PenCorpse corpse)
            {
                UI.ShowHandCursor();
                UI.Tooltip(new[] { "Charred horse corpse", $"Click to sell for ${corpse.Value}" }, Input.MousePosition);
            }
        }

        // Out of horses AND out of money: offer a free pony so the game can never get stuck
        private static void DrawRescue(GameState s, Rectangle f)
        {
            if (!s.NeedsRescue) return;
            int cx = (int)(f.X + f.Width / 2), cy = (int)(f.Y + f.Height / 2);
            UI.TextCentered("Your pen is empty and you can't afford a horse...", cx, cy - 90, 20, UI.Muted);
            UI.TextCentered("...but a stray pony is waiting by the gate.", cx, cy - 64, 20, UI.Muted);
            if (UI.Button(new Rectangle(cx - 150, cy - 30, 300, 64), "Adopt the stray", true, 30, "free! (a Small horse)"))
                s.AdoptStray();
        }

        private static string? CurrentHint(GameState s)
        {
            if (s.NeedsRescue) return null; // the rescue button is showing instead
            if (Tutorial.Guiding(s, Tutorial.Welcome, Tutorial.FedHorse)) return null; // the tutorial is already pointing the way
            if (s.Horses.Count == 0) return "Your pen is empty! Buy your first horse in the shop ->";
            if (s.Hay < 1) return "Click the hay bale (top right) to gather hay";
            if (s.Stablehands.Count == 0 && s.HorsesHome.Any(h => h.IsHungry)) return "Drag hay from the bale onto a hungry horse to feed it";
            return null;
        }

        /// <summary> Pops a hint up as a toast once its situation has lasted a moment. Each hint only shows once. </summary>
        private void UpdateHint(GameState s, float deltaTime)
        {
            string? hint = CurrentHint(s);
            if (hint == null || hintsShown.Contains(hint))
            {
                pendingHint = null;
                return;
            }
            if (hint != pendingHint)
            {
                pendingHint = hint;
                pendingHintTimer = 0;
            }
            pendingHintTimer += deltaTime;
            if (pendingHintTimer >= HintDelaySeconds)
            {
                Toast.Show(hint, Toast.Info);
                hintsShown.Add(hint);
                pendingHint = null;
            }
        }

        private void DrawStrip(GameState s)
        {
            int x = StripX;
            int h = Game.ScreenHeight;
            Raylib.DrawLine(x, 0, x, h, new Color(200, 200, 200, 255));

            // Hay bale: click to gather, drag to feed
            Rectangle bale = BaleArea;
            bool hover = Input.IsOver(bale);
            if (hover) UI.ShowHandCursor();
            float squish = 1f - baleSquish * 0.12f;
            Rectangle pic = new(bale.X + bale.Width * (1 - squish) / 2, bale.Y + 4 + bale.Height * (1 - squish), bale.Width * squish, (bale.Height - 18) * squish);
            if (hover) Raylib.DrawRectangleRec(bale, UI.Hover);
            UI.PictureFit(Art.Hay, pic, Art.HayInk);
            UI.TextCentered($"+{s.HayPerClick}", (int)(bale.X + bale.Width / 2), (int)(bale.Y + bale.Height - 12), UI.SmallText, UI.Muted);

            // Hay you have, right under the bale
            int mid = x + StripWidth / 2;
            string hay = ((int)s.Hay).ToString();
            int haySize = Raylib.MeasureText(hay, 20) > StripWidth - 8 ? UI.SmallText : 20;
            UI.TextCentered(hay, mid, 90, haySize, Color.Black);
            UI.TextCentered(s.HayPerSecond > 0 ? $"hay  +{s.HayPerSecond:0.##}/s" : "hay", mid, 112, UI.SmallText, UI.Muted);

            // Stablehands (stick figures like the mockup)
            for (int i = 0; i < s.Stablehands.Count; i++)
            {
                Vector2 p = StablehandPosition(i);
                bool throwing = s.Stablehands[i].BusyAnim > 0;
                UI.StickFigure((int)p.X, (int)p.Y + (throwing ? -3 : 0), throwing, Color.Black);
            }
            if (s.Stablehands.Count == 0)
            {
                UI.StickFigure((int)StablehandPosition(0).X, (int)StablehandPosition(0).Y, false, new Color(210, 210, 210, 255));
                UI.TextCentered("hire in", mid, 213, UI.SmallText, UI.Muted);
                UI.TextCentered("Stablehands", mid, 227, UI.SmallText, UI.Muted);
            }

            // Horses, then money, at the bottom of the column
            UI.TextCentered("horses", mid, h - 76, UI.SmallText, UI.Muted);
            UI.TextCentered($"{s.Horses.Count}/{s.PenCapacity}", mid, h - 62, 20, Color.Black);
            string money = UI.Money(s.Money);
            int moneySize = Raylib.MeasureText(money, 20) > StripWidth - 8 ? UI.SmallText : 20;
            UI.TextCentered(money, mid, h - 32, moneySize, UI.MoneyGreen);
        }

        /// <summary> The bottom bar holds the little auto-race tracks, one per league (horses, hay and money are in the right-hand column). </summary>
        private static void DrawBottomBar(GameState s)
        {
            Rectangle bar = new(Sidebar.Width + 10, Game.ScreenHeight - BottomBarHeight + 4, StripX - Sidebar.Width - 20, BottomBarHeight - 8);
            AutoRaceTrack.Draw(s, bar);
        }

    }
}
