using Raylib_cs;

namespace HorseClicker
{
    /// <summary>
    /// The panel on the right of the Home screen: one long scrolling list with sections for
    /// buying horses, farm upgrades, stablehands, and the horses you own (buy / sell).
    /// Scroll it with the mouse wheel anywhere over the panel.
    /// </summary>
    public class Store : DrawableGameComponent
    {
        public const int Width = 280;
        private const int Pad = 14;          // space on the left and right of the content
        private const int SectionGap = 22;   // space between sections

        private float scroll;
        private float contentHeight;
        private Horse? confirmSell;
        private float confirmTimer;
        private float confirmSellAllTimer; // "Sell all" needs a second click within 3s (always, it's a big one)

        public override void Update(float deltaTime)
        {
            confirmTimer = MathF.Max(0, confirmTimer - deltaTime);
            confirmSellAllTimer = MathF.Max(0, confirmSellAllTimer - deltaTime);
        }

        private static int PanelX => Game.ScreenWidth - Width;

        // For the tutorial's "click here" pointers. Updated every frame as the panel scrolls.
        /// <summary> The "buy" button of the cheapest horse. </summary>
        public static Rectangle FirstHorseButton { get; private set; } = new(Game.ScreenWidth - Width + Pad, 40, Width - Pad * 2, 58);
        /// <summary> The pen upgrade button in the Farm section. </summary>
        public static Rectangle PenButton { get; private set; } = new(Game.ScreenWidth - Width + Pad, 380, Width - Pad * 2, 50);
        public static bool FirstHorseButtonVisible => IsOnScreen(FirstHorseButton);
        public static bool PenButtonVisible => IsOnScreen(PenButton);
        /// <summary> Where to point "scroll up/down" when a button is scrolled out of view: the top or bottom edge of the panel. </summary>
        public static Rectangle ScrollHintFor(Rectangle target) =>
            target.Y < 0 ? new(PanelX, 0, Width, 40) : new(PanelX, Game.ScreenHeight - 40, Width, 40);
        public static string ScrollWord(Rectangle target) => target.Y < 0 ? "up" : "down";
        private static bool IsOnScreen(Rectangle r) => r.Y >= 0 && r.Y + r.Height <= Game.ScreenHeight;

        public override void Draw()
        {
            int x = PanelX;
            int screenH = Game.ScreenHeight;
            Rectangle panel = new(x, 0, Width, screenH);

            Raylib.DrawRectangleRec(panel, Color.White);
            Raylib.DrawLine(x, 0, x, screenH, Color.Black);

            if (Input.IsOver(panel) && !UI.Blocked) scroll -= Input.Wheel * 40;
            scroll = Math.Clamp(scroll, 0, MathF.Max(0, contentHeight - screenH));

            UI.BeginClip(panel);
            int top = (int)(12 - scroll);
            int y = top;
            int cx = x + Pad;
            y = DrawBuySection(cx, y) + SectionGap;
            y = DrawFarmSection(cx, y) + SectionGap;
            y = DrawStablehandsSection(cx, y) + SectionGap;
            y = DrawOwnedSection(cx, y) + 12;
            UI.EndClip();
            contentHeight = y - top + 12;

            // Scrollbar, only when there's more than fits
            if (contentHeight > screenH)
            {
                float barH = MathF.Max(30, screenH * screenH / contentHeight);
                float barY = (screenH - barH) * scroll / (contentHeight - screenH);
                Raylib.DrawRectangleRec(new Rectangle(x + Width - 6, barY + 2, 4, barH - 4), new Color(170, 170, 170, 255));
            }
        }

        /// <summary> Section title with a line under it, like the old tab underline. Returns y below it. </summary>
        private static int SectionHeader(string title, int x, int y)
        {
            int w = Width - Pad * 2;
            Raylib.DrawText(title, x, y, 20, Color.Black);
            Raylib.DrawRectangle(x, y + 23, w, 2, Color.Black);
            return y + 32;
        }

        // ------------------------------------------------------------------ Buy horses
        private static readonly (HorseType Type, string Blurb)[] ForSale =
        {
            (HorseType.Earth, $"Most health - eats {Balance.HayPerFeed(HorseType.Earth)} hay"),
            (HorseType.Unicorn, $"Hits hardest - eats {Balance.HayPerFeed(HorseType.Unicorn)} hay"),
            (HorseType.Pegasus, $"Fastest - eats {Balance.HayPerFeed(HorseType.Pegasus)} hay"),
            (HorseType.Alicorn, $"Glass cannon - eats {Balance.HayPerFeed(HorseType.Alicorn)} hay"),
        };

        private static int DrawBuySection(int x, int y)
        {
            GameState s = GameState.Current;
            int w = Width - Pad * 2;
            y = SectionHeader("Buy a horse", x, y);

            for (int i = 0; i < ForSale.Length; i++)
            {
                var (type, blurb) = ForSale[i];
                int price = Balance.HorsePrice(type);
                bool canBuy = !s.PenFull && s.Money >= price;
                Rectangle r = new(x, y, w, 58);
                if (i == 0) FirstHorseButton = r;

                if (UI.Button(r, "", canBuy))
                    s.TryBuyHorse(type);

                UI.PictureFit(Art.HorseTexture(type), new Rectangle(x + 6, y + 6, 66, 46), canBuy ? Art.HorseInk(type) : UI.Muted);
                Raylib.DrawText(type.Label(), x + 80, y + 8, 20, canBuy ? Color.Black : UI.Muted);
                Raylib.DrawText(blurb, x + 80, y + 32, UI.SmallText, UI.Muted);
                string priceText = s.PenFull ? "Pen full" : $"${price}";
                int pw = Raylib.MeasureText(priceText, 20);
                Raylib.DrawText(priceText, x + w - pw - 8, y + 8, 20, s.PenFull ? Toast.Bad : canBuy ? UI.MoneyGreen : UI.Muted);
                y += 64;
            }
            return y - 6;
        }

        // ------------------------------------------------------------------ Your horses
        private int DrawOwnedSection(int x, int y)
        {
            GameState s = GameState.Current;
            int w = Width - Pad * 2;
            y = SectionHeader($"Your horses {s.Horses.Count}/{s.PenCapacity}", x, y);

            // Sell every horse at home in one go (auto-racers are away, so they stay). Always asks twice.
            List<Horse> home = s.HorsesHome;
            bool confirmingAll = confirmSellAllTimer > 0;
            Rectangle sellAll = new(x + w - 74, y - 30, 74, 24);
            if (UI.Button(sellAll, confirmingAll ? "Sure?" : "Sell all", home.Count > 0, UI.SmallText, selected: confirmingAll))
            {
                if (confirmingAll) { s.SellAllHorses(); confirmSellAllTimer = 0; }
                else confirmSellAllTimer = 3f;
            }
            if (Input.IsOver(sellAll) && home.Count > 0)
            {
                Raylib.DrawText($"+${home.Sum(h => h.SellPrice)} for {home.Count}", x, y, UI.SmallText, UI.MoneyGreen);
                y += 16;
            }

            if (s.Horses.Count == 0)
            {
                Raylib.DrawText("No horses yet!", x, y, UI.SmallText, UI.Muted);
                return y + 16;
            }

            const int rowH = 46;
            Horse? toSell = null;
            foreach (Horse h in s.Horses)
            {
                int ry = y;
                y += rowH;
                if (ry + rowH < 0 || ry > Game.ScreenHeight) continue;

                Raylib.DrawRectangleLines(x, ry, w, rowH - 4, new Color(180, 180, 180, 255));
                UI.PictureFit(h.Texture, new Rectangle(x + 4, ry + 4, 44, rowH - 12), h.Tint);
                Raylib.DrawText(h.Name, x + 54, ry + 3, UI.SmallText, Color.Black);
                Raylib.DrawText($"{h.Description}  fit {h.Fitness}", x + 54, ry + 17, UI.SmallText, UI.Muted);
                Raylib.DrawText($"{h.SpeedMph:0.0} mph  HP{h.MaxHealth} P{h.Power}", x + 54, ry + 30, UI.SmallText, UI.Muted);

                // Selling takes two clicks so you don't lose a horse by accident
                Rectangle sell = new(x + w - 62, ry + 8, 56, rowH - 20);
                bool confirming = confirmSell == h && confirmTimer > 0;
                bool away = s.IsAway(h); // auto-racing horses can't be sold
                bool clicked = UI.Button(sell, away ? "Racing" : confirming ? "Sure?" : "Sell", !away, UI.SmallText, away ? "away" : UI.Money(h.SellPrice), selected: confirming);
                if (clicked && IsOnScreen(sell))
                {
                    if (confirming || !Settings.ConfirmSell) toSell = h;
                    else { confirmSell = h; confirmTimer = 3f; }
                }
            }

            if (toSell != null) s.SellHorse(toSell);
            return y;
        }

        // ------------------------------------------------------------------ Stablehands
        private static int DrawStablehandsSection(int x, int y)
        {
            GameState s = GameState.Current;
            int w = Width - 28;
            int tier = s.StablehandTier;

            y = SectionHeader("Stablehands", x, y);
            y = Wrap("They gather hay and feed hungry horses for you, even while you're racing.", x, y, w) + 8;

            Raylib.DrawText($"Hired: {s.Stablehands.Count}/{Balance.MaxStablehands}", x, y, 20, Color.Black);
            y += 26;
            long hireCost = s.NextStablehandCost;
            if (UI.Button(new Rectangle(x, y, w, 50), "Hire a stablehand", hireCost >= 0 && s.Money >= hireCost, 20,
                    hireCost >= 0 ? $"${hireCost}" : "Ranch is fully staffed"))
                s.HireStablehand();
            y += 64;

            Raylib.DrawText($"Rank: {Balance.StablehandTierNames[tier]}", x, y, 20, Color.Black);
            y += 24;
            Raylib.DrawText($"Gathers {Balance.StablehandHayPerSecond[tier]:0.##} hay/s each", x, y, UI.SmallText, UI.Muted); y += 16;
            Raylib.DrawText($"Feeds a horse every {Balance.StablehandFeedDelay[tier]:0.##}s each", x, y, UI.SmallText, UI.Muted); y += 22;

            long tierCost = s.NextTierCost;
            if (tierCost >= 0)
            {
                string next = Balance.StablehandTierNames[tier + 1];
                if (UI.Button(new Rectangle(x, y, w, 50), $"Train to {next}", s.Money >= tierCost, 20, $"${tierCost}"))
                    s.UpgradeStablehandTier();
                y += 56;
                Raylib.DrawText($"{next}: {Balance.StablehandHayPerSecond[tier + 1]:0.##} hay/s, feeds every {Balance.StablehandFeedDelay[tier + 1]:0.##}s", x, y, UI.SmallText, UI.Muted);
                y += 24;
            }
            else
            {
                Raylib.DrawText("Your stablehands are Masters!", x, y, UI.SmallText, UI.MoneyGreen);
                y += 24;
            }

            Raylib.DrawLine(x, y, x + w, y, new Color(200, 200, 200, 255));
            y += 12;
            Raylib.DrawText($"Total: {s.HayPerSecond:0.##} hay per second", x, y, UI.SmallText, Color.Black);
            y += 14;
            Raylib.DrawText("Tip: they skip horses at max fitness.", x, y, UI.SmallText, UI.Muted);
            return y + 14;
        }

        // ------------------------------------------------------------------ Farm
        private static int DrawFarmSection(int x, int y)
        {
            GameState s = GameState.Current;
            int w = Width - 28;

            y = SectionHeader("Farm upgrades", x, y);

            long fork = s.NextPitchforkCost;
            if (UI.Button(new Rectangle(x, y, w, 50), $"Pitchfork (+{s.HayPerClick}/click)", fork >= 0 && s.Money >= fork, 20,
                    fork >= 0 ? $"${fork} -> +{Balance.HayPerClick[s.PitchforkLevel + 1]} per click" : "Best pitchfork in town"))
                s.UpgradePitchfork();
            y += 58;

            long pen = s.NextPenCost;
            PenButton = new Rectangle(x, y, w, 50);
            if (UI.Button(PenButton, $"Pen (fits {s.PenCapacity})", pen >= 0 && s.Money >= pen, 20,
                    pen >= 0 ? $"${pen} -> fits {Balance.PenCapacity[s.PenLevel + 1]} horses" : "Biggest pen around"))
                s.UpgradePen();
            return y + 50;
        }

        /// <summary> Word-wrapped small grey text. Returns the y below the last line. </summary>
        private static int Wrap(string text, int x, int y, int maxWidth)
        {
            string line = "";
            foreach (string word in text.Split(' '))
            {
                string attempt = line.Length == 0 ? word : line + " " + word;
                if (Raylib.MeasureText(attempt, UI.SmallText) > maxWidth)
                {
                    Raylib.DrawText(line, x, y, UI.SmallText, UI.Muted);
                    y += 15;
                    line = word;
                }
                else line = attempt;
            }
            if (line.Length > 0) { Raylib.DrawText(line, x, y, UI.SmallText, UI.Muted); y += 15; }
            return y;
        }
    }
}
