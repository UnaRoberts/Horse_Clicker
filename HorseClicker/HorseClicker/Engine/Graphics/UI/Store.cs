using Raylib_cs;

namespace HorseClicker
{
    /// <summary>
    /// The panel on the right of the Home screen (from the mockup): tabs for
    /// Horses (buy / sell), Stablehands (automation) and Farm (hay upgrades).
    /// </summary>
    public class Store : DrawableGameComponent
    {
        public const int Width = 280;

        private enum Tab { Horses, Stablehands, Farm }
        private Tab tab = Tab.Horses;
        private float scroll; // for the horse list
        private Horse? confirmSell;
        private float confirmTimer;

        public override void Update(float deltaTime)
        {
            confirmTimer = MathF.Max(0, confirmTimer - deltaTime);
        }

        private static int PanelX => Game.ScreenWidth - Width;

        public override void Draw()
        {
            int x = PanelX;
            int screenH = Game.ScreenHeight;

            Raylib.DrawRectangle(x, 0, Width, screenH, Color.White);
            Raylib.DrawLine(x, 0, x, screenH, Color.Black);

            DrawTabs(x);

            switch (tab)
            {
                case Tab.Horses: DrawHorsesTab(x + 14, 56); break;
                case Tab.Stablehands: DrawStablehandsTab(x + 14, 56); break;
                case Tab.Farm: DrawFarmTab(x + 14, 56); break;
            }
        }

        private void DrawTabs(int x)
        {
            string[] names = { "Horses", "Hands", "Farm" };
            int tabW = Width / names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                Rectangle r = new(x + i * tabW, 0, tabW, 40);
                bool active = (int)tab == i;
                bool hover = Input.IsOver(r);
                if (hover) UI.ShowHandCursor();
                Raylib.DrawRectangleRec(r, active ? Color.White : hover ? UI.Hover : new Color(245, 245, 245, 255));
                UI.TextCentered(names[i], (int)(r.X + tabW / 2), 11, 20, active ? Color.Black : UI.Muted);
                if (active) Raylib.DrawRectangle((int)r.X + 14, 34, tabW - 28, 3, Color.Black); // underline like the mockup
                if (i > 0) Raylib.DrawLine((int)r.X, 0, (int)r.X, 40, Color.Black);
                if (Input.ClickedOn(r)) { tab = (Tab)i; scroll = 0; }
            }
            Raylib.DrawLine(x, 40, x + Width, 40, Color.Black);
        }

        // ------------------------------------------------------------------ Horses
        private static readonly (HorseType Type, string Blurb)[] ForSale =
        {
            (HorseType.Earth, "Steady and cheap"),
            (HorseType.Unicorn, "Hits harder in battle"),
            (HorseType.Pegasus, "Fastest + toughest"),
        };

        private void DrawHorsesTab(int x, int y)
        {
            GameState s = GameState.Current;
            int w = Width - 28;

            Raylib.DrawText("Buy a horse", x, y, 20, Color.Black);
            y += 26;

            foreach (var (type, blurb) in ForSale)
            {
                int price = Balance.HorsePrice(type);
                bool canBuy = !s.PenFull && s.Money >= price;
                Rectangle r = new(x, y, w, 58);

                if (UI.Button(r, "", canBuy))
                    s.TryBuyHorse(type);

                UI.PictureFit(Art.HorseTexture(type), new Rectangle(x + 6, y + 6, 66, 46), canBuy ? Art.HorseInk(type) : UI.Muted);
                Raylib.DrawText(type.ToString(), x + 80, y + 8, 20, canBuy ? Color.Black : UI.Muted);
                Raylib.DrawText(blurb, x + 80, y + 32, 10, UI.Muted);
                string priceText = s.PenFull ? "Pen full" : $"${price}";
                int pw = Raylib.MeasureText(priceText, 20);
                Raylib.DrawText(priceText, x + w - pw - 8, y + 8, 20, s.PenFull ? Toast.Bad : canBuy ? UI.MoneyGreen : UI.Muted);
                y += 64;
            }

            y += 8;
            Raylib.DrawText($"Your horses ({s.Horses.Count}/{s.PenCapacity})", x, y, 20, Color.Black);
            y += 28;

            // Scrollable list
            int listTop = y;
            int listBottom = Game.ScreenHeight - 10;
            int rowH = 46;
            Rectangle listArea = new(x, listTop, w, listBottom - listTop);
            if (Input.IsOver(listArea)) scroll -= Input.Wheel * 30;
            float maxScroll = MathF.Max(0, s.Horses.Count * rowH - listArea.Height);
            scroll = Math.Clamp(scroll, 0, maxScroll);

            if (s.Horses.Count == 0)
            {
                Raylib.DrawText("No horses yet!", x, y, 10, UI.Muted);
                return;
            }

            UI.BeginClip(new Rectangle(listArea.X, listArea.Y, listArea.Width + 2, listArea.Height));
            Horse? toSell = null;
            for (int i = 0; i < s.Horses.Count; i++)
            {
                Horse h = s.Horses[i];
                int ry = (int)(listTop + i * rowH - scroll);
                if (ry + rowH < listTop || ry > listBottom) continue;

                Raylib.DrawRectangleLines(x, ry, w, rowH - 4, new Color(180, 180, 180, 255));
                UI.PictureFit(h.Texture, new Rectangle(x + 4, ry + 4, 44, rowH - 12), h.Tint);
                Raylib.DrawText(h.Name, x + 54, ry + 5, 10, Color.Black);
                Raylib.DrawText($"{h.Description}  fit {h.Fitness}", x + 54, ry + 19, 10, UI.Muted);
                Raylib.DrawText($"{h.SpeedMph:0.0} mph  HP{h.MaxHealth} P{h.Power}", x + 54, ry + 31, 10, UI.Muted);

                // Selling takes two clicks so you don't lose a horse by accident
                Rectangle sell = new(x + w - 62, ry + 8, 56, rowH - 20);
                bool confirming = confirmSell == h && confirmTimer > 0;
                bool clicked = UI.Button(sell, confirming ? "Sure?" : "Sell", true, 10, UI.Money(h.SellPrice), selected: confirming);
                if (clicked && Input.IsOver(listArea))
                {
                    if (confirming || !Settings.ConfirmSell) toSell = h;
                    else { confirmSell = h; confirmTimer = 3f; }
                }
            }
            UI.EndClip();

            if (toSell != null) s.SellHorse(toSell);
        }

        // ------------------------------------------------------------------ Stablehands
        private static void DrawStablehandsTab(int x, int y)
        {
            GameState s = GameState.Current;
            int w = Width - 28;
            int tier = s.StablehandTier;

            Raylib.DrawText("Stablehands", x, y, 20, Color.Black);
            y += 26;
            Wrap("They gather hay and feed hungry horses for you, even while you're racing.", x, y, w);
            y += 40;

            Raylib.DrawText($"Hired: {s.Stablehands.Count}/{Balance.MaxStablehands}", x, y, 20, Color.Black);
            y += 26;
            long hireCost = s.NextStablehandCost;
            if (UI.Button(new Rectangle(x, y, w, 50), "Hire a stablehand", hireCost >= 0 && s.Money >= hireCost, 20,
                    hireCost >= 0 ? $"${hireCost}" : "Ranch is fully staffed"))
                s.HireStablehand();
            y += 64;

            Raylib.DrawText($"Rank: {Balance.StablehandTierNames[tier]}", x, y, 20, Color.Black);
            y += 24;
            Raylib.DrawText($"Gathers {Balance.StablehandHayPerSecond[tier]:0.##} hay/s each", x, y, 10, UI.Muted); y += 14;
            Raylib.DrawText($"Feeds a horse every {Balance.StablehandFeedDelay[tier]:0.##}s each", x, y, 10, UI.Muted); y += 22;

            long tierCost = s.NextTierCost;
            if (tierCost >= 0)
            {
                string next = Balance.StablehandTierNames[tier + 1];
                if (UI.Button(new Rectangle(x, y, w, 50), $"Train to {next}", s.Money >= tierCost, 20, $"${tierCost}"))
                    s.UpgradeStablehandTier();
                y += 56;
                Raylib.DrawText($"{next}: {Balance.StablehandHayPerSecond[tier + 1]:0.##} hay/s, feeds every {Balance.StablehandFeedDelay[tier + 1]:0.##}s", x, y, 10, UI.Muted);
                y += 24;
            }
            else
            {
                Raylib.DrawText("Your stablehands are Masters!", x, y, 10, UI.MoneyGreen);
                y += 24;
            }

            Raylib.DrawLine(x, y, x + w, y, new Color(200, 200, 200, 255));
            y += 12;
            Raylib.DrawText($"Total: {s.HayPerSecond:0.##} hay per second", x, y, 10, Color.Black);
            y += 14;
            Raylib.DrawText("Tip: they skip horses at max fitness.", x, y, 10, UI.Muted);
        }

        // ------------------------------------------------------------------ Farm
        private static void DrawFarmTab(int x, int y)
        {
            GameState s = GameState.Current;
            int w = Width - 28;

            Raylib.DrawText("Farm upgrades", x, y, 20, Color.Black);
            y += 30;

            long fork = s.NextPitchforkCost;
            if (UI.Button(new Rectangle(x, y, w, 50), $"Pitchfork (+{s.HayPerClick}/click)", fork >= 0 && s.Money >= fork, 20,
                    fork >= 0 ? $"${fork} -> +{Balance.HayPerClick[s.PitchforkLevel + 1]} per click" : "Best pitchfork in town"))
                s.UpgradePitchfork();
            y += 58;

            long barn = s.NextHayCapCost;
            if (UI.Button(new Rectangle(x, y, w, 50), $"Barn (holds {s.HayCapacity})", barn >= 0 && s.Money >= barn, 20,
                    barn >= 0 ? $"${barn} -> holds {Balance.HayCapacity[s.HayCapLevel + 1]}" : "Biggest barn around"))
                s.UpgradeHayStorage();
            y += 58;

            long pen = s.NextPenCost;
            if (UI.Button(new Rectangle(x, y, w, 50), $"Pen (fits {s.PenCapacity})", pen >= 0 && s.Money >= pen, 20,
                    pen >= 0 ? $"${pen} -> fits {Balance.PenCapacity[s.PenLevel + 1]} horses" : "Biggest pen around"))
                s.UpgradePen();
            y += 70;

            Raylib.DrawText("Farmer's market", x, y, 20, Color.Black);
            y += 30;

            if (UI.Button(new Rectangle(x, y, w, 50), $"Buy {Balance.HayBundleSize} hay", s.Money >= Balance.HayBundleCost, 20, $"${Balance.HayBundleCost}"))
                s.BuyHayBundle();
            y += 58;

            // Sell 1 | Sell all
            int half = (w - 8) / 2;
            if (UI.Button(new Rectangle(x, y, half, 50), "Sell 1 hay", s.Hay >= 1, 20, $"+${Balance.HaySellPrice}"))
                s.SellHay(1);
            long value = (int)s.Hay * Balance.HaySellPrice;
            if (UI.Button(new Rectangle(x + half + 8, y, w - half - 8, 50), "Sell all", value > 0, 20, $"+${value}"))
                s.SellAllHay();
        }

        private static void Wrap(string text, int x, int y, int maxWidth)
        {
            string line = "";
            foreach (string word in text.Split(' '))
            {
                string attempt = line.Length == 0 ? word : line + " " + word;
                if (Raylib.MeasureText(attempt, 10) > maxWidth)
                {
                    Raylib.DrawText(line, x, y, 10, UI.Muted);
                    y += 13;
                    line = word;
                }
                else line = attempt;
            }
            if (line.Length > 0) Raylib.DrawText(line, x, y, 10, UI.Muted);
        }
    }
}
