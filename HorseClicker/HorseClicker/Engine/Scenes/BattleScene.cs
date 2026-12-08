using Raylib_cs;
using System.Numerics;

namespace HorseClicker
{
    /// <summary>
    /// (GDD 3) Battles: pick a team and attack a rival ranch's territory.
    /// Each territory has its own team size (Balance: MinTeam / MaxTeam).
    /// The enemy brings your team size +/- 1 horses. Horses charge, bite each other
    /// (Power damage every second) until one side is gone.
    ///   Win  -> LOTS of money, and you conquer the territory.
    ///   The FINAL territory only falls if you risk it all (send every horse you own);
    ///   then the enemy brings up to 20 horses, and winning wins the whole game.
    ///   Fallen horses are gone forever. Click the corpses to sell them for a little money.
    /// </summary>
    public class BattleScene : Scene
    {
        private enum Phase { Choosing, Fighting, Aftermath }

        private Phase phase = Phase.Choosing;
        private int chosenTerritory = -1;
        private int foughtTerritory;   // the one we're fighting over right now
        private readonly HashSet<Horse> team = new();
        private readonly List<BattleHorse> fighters = new();
        private float endTimer;
        private bool won;
        private long reward;
        private int lost;
        private bool wasConquest;
        private float teamScroll;
        private bool retreated;
        private float noHitTimer;  // seconds since anyone landed a bite
        private float reachBoost;  // grows during a stalemate so the fight always ends
        private bool confirmAllIn; // the "Risk it all?" pop-up is showing
        private bool allInBattle;  // this battle has every horse you own in it
        private bool wonGame;      // this battle won the whole game
        private bool lostWholeHerd;      // every horse you owned died in this battle
        private bool killedAllDismissed; // player closed the "YOU KILLED ALL YOUR HORSES" pop-up

        private static bool IsFinal(int territory) => territory == Balance.Territories.Length - 1;

        private static int MaxTeamNow(Territory t) => Math.Min(t.MaxTeam, GameState.Current.Horses.Count);

        private const float FieldTop = 60;

        public override void OnEnter()
        {
            GameState s = GameState.Current;
            team.RemoveWhere(h => !s.Horses.Contains(h));
            if (chosenTerritory < 0 || chosenTerritory > s.TerritoriesConquered || chosenTerritory >= Balance.Territories.Length)
                chosenTerritory = Math.Min(s.TerritoriesConquered, Balance.Territories.Length - 1);
        }

        public override void OnExit()
        {
            confirmAllIn = false;
            // Leaving mid-fight counts as retreating: no reward, and horses that
            // already fell stay gone, but nobody else gets hurt behind your back.
            if (phase == Phase.Fighting)
            {
                Retreat();
                Toast.Show(lost > 0 ? $"You retreated. {lost} horse(s) fell before you ran." : "You retreated. Everyone made it home.", Toast.Info);
            }
            if (phase == Phase.Aftermath) BackToMap();
        }

        // ------------------------------------------------------------------ setup
        private void StartBattle()
        {
            GameState s = GameState.Current;
            Territory t = Balance.Territories[chosenTerritory];
            if (team.Count < t.MinTeam || team.Count > t.MaxTeam)
            {
                Toast.Show($"{t.Name} needs a team of {t.TeamSizeText}.", Toast.Bad);
                return;
            }

            ClearComponents();
            fighters.Clear();

            foughtTerritory = chosenTerritory;
            allInBattle = team.Count == s.Horses.Count;
            wonGame = false;

            // Enemy size: your team +/- 1. Risking it all in the final battle: up to 20!
            int enemyCount = IsFinal(foughtTerritory) && allInBattle
                ? Random.Shared.Next(team.Count, Math.Max(team.Count, Balance.AllInEnemyMax) + 1)
                : Math.Max(1, team.Count + Random.Shared.Next(-1, 2));

            // Big battles: shrink everyone a bit so the field isn't a pile
            int total = team.Count + enemyCount;
            float crowdScale = total > 24 ? 0.6f : total > 12 ? 0.75f : 1f;

            List<Horse> mine = team.ToList();
            for (int i = 0; i < mine.Count; i++)
            {
                Horse h = mine[i];
                BattleHorse f = new(h.Type, h.Size, h.Name, true, h, bonusHp: Balance.FitnessBonusHp(h.Fitness));
                f.Scale *= crowdScale;
                Spawn(f, i, mine.Count);
            }

            List<string> enemyNames = new();
            for (int i = 0; i < enemyCount; i++)
            {
                HorseSize size = PickWeighted(t.SizeWeights);
                HorseType type = Random.Shared.NextSingle() < t.MagicChance
                    ? (Random.Shared.Next(2) == 0 ? HorseType.Unicorn : HorseType.Pegasus)
                    : HorseType.Earth;
                string name = HorseNames.RandomEnemy(enemyNames);
                enemyNames.Add(name);
                BattleHorse enemy = new(type, size, name, false);
                enemy.Scale *= crowdScale;
                Spawn(enemy, i, enemyCount);
            }

            endTimer = 0;
            noHitTimer = 0;
            reachBoost = 0;
            retreated = false;
            phase = Phase.Fighting;
        }

        private void Spawn(BattleHorse f, int index, int count)
        {
            // Up to 6 horses per column; extra columns line up further toward the middle
            const int perColumn = 6;
            int column = index / perColumn;
            int inThisColumn = Math.Min(perColumn, count - column * perColumn);
            int row = index % perColumn;

            float x = f.IsPlayer ? Sidebar.Width + 90 + column * 95 : Game.ScreenWidth - 90 - column * 95;
            float top = FieldTop + 150, span = Game.ScreenHeight - 40 - top;
            f.Position = new Vector2(x + Random.Shared.Next(-15, 16), top + span * (row + 0.5f) / inThisColumn);
            f.AttackTimer = 0.3f + Random.Shared.NextSingle() * 0.4f;
            fighters.Add(f);
            Add(f);
        }

        private static HorseSize PickWeighted(int[] weights)
        {
            int roll = Random.Shared.Next(weights.Sum());
            for (int i = 0; i < weights.Length; i++)
            {
                if (roll < weights[i]) return (HorseSize)i;
                roll -= weights[i];
            }
            return HorseSize.Small;
        }

        // ------------------------------------------------------------------ fighting
        public override void Update(float deltaTime)
        {
            switch (phase)
            {
                case Phase.Fighting:
                    Simulate(deltaTime);
                    base.Update(deltaTime);
                    break;

                case Phase.Aftermath:
                    base.Update(deltaTime);
                    // Click on horse corpses to sell them (GDD)
                    if (Input.Clicked && !ShowKilledAllPopup)
                    {
                        foreach (BattleHorse f in fighters)
                        {
                            if (f.Dead && !f.Sold && Input.IsOver(f.Bounds))
                            {
                                SellCorpse(f);
                                break;
                            }
                        }
                    }
                    break;
            }
        }

        private void Simulate(float deltaTime)
        {
            foreach (BattleHorse f in fighters)
            {
                if (f.Dead) continue;

                BattleHorse? target = Nearest(f);
                if (target == null) continue;

                if (f.InReach(target, reachBoost))
                {
                    f.FaceRight(target.Position.X > f.Position.X);
                    f.AttackTimer -= deltaTime;
                    if (f.AttackTimer <= 0)
                    {
                        f.AttackTimer = Balance.AttackInterval;
                        target.Hp -= f.Power;
                        target.HitFlash = 1f;
                        noHitTimer = 0;
                        reachBoost = 0;
                        FloatingText.Spawn($"-{f.Power}", new Vector2(target.Position.X, target.Bounds.Y - 10), new Color(220, 40, 40, 255));
                        if (target.Dead) target.Die();
                    }
                }
                else
                {
                    // Line up beside the target (not on top of it)
                    float side = f.Position.X < target.Position.X ? -1 : 1;
                    Vector2 spot = target.Position + new Vector2(side * (f.Width + target.Width) * 0.38f, 0);
                    f.MoveToward(spot, deltaTime);
                    f.AttackTimer = MathF.Max(f.AttackTimer, 0.25f);
                }
            }

            KeepApart(deltaTime);

            // Safety net: if nobody has bitten anyone for 2 seconds, let horses reach further
            // until someone can. A battle can never get stuck forever.
            noHitTimer += deltaTime;
            if (noHitTimer > 2f) reachBoost += deltaTime * 0.5f;

            bool playersAlive = fighters.Any(f => f.IsPlayer && !f.Dead);
            bool enemiesAlive = fighters.Any(f => !f.IsPlayer && !f.Dead);
            if (!playersAlive || !enemiesAlive)
            {
                endTimer += deltaTime;
                if (endTimer > 1.0f) EndBattle(playersAlive);
            }
        }

        // Pick the closest enemy, but prefer ones that aren't already being ganged up on
        // (otherwise every horse piles onto the same target)
        private BattleHorse? Nearest(BattleHorse f)
        {
            if (f.Target != null && !f.Target.Dead && f.InReach(f.Target, reachBoost)) return f.Target; // stay on it while biting

            BattleHorse? best = null;
            float bestScore = float.MaxValue;
            foreach (BattleHorse other in fighters)
            {
                if (other.IsPlayer == f.IsPlayer || other.Dead) continue;
                int crowd = fighters.Count(a => a != f && !a.Dead && a.Target == other);
                float score = MathF.Abs(other.Position.X - f.Position.X) + MathF.Abs(other.Position.Y - f.Position.Y) * 2.5f + crowd * 160f; // prefer horses in the same row
                if (score < bestScore) { bestScore = score; best = other; }
            }
            f.Target = best;
            return best;
        }

        // Horses on the SAME side gently push away from each other so they don't stack up.
        // Enemies are never pushed apart (that used to shove targets out of reach = stalemate),
        // and a horse that is busy biting stays planted; only the other one moves.
        private void KeepApart(float deltaTime)
        {
            for (int i = 0; i < fighters.Count; i++)
            {
                for (int j = i + 1; j < fighters.Count; j++)
                {
                    BattleHorse a = fighters[i], b = fighters[j];
                    if (a.Dead || b.Dead || a.IsPlayer != b.IsPlayer) continue;

                    // Horses are wide and short, so check overlap as a box, not a circle
                    Vector2 diff = b.Position - a.Position;
                    float overlapX = (a.Width + b.Width) * 0.4f - MathF.Abs(diff.X);
                    float overlapY = (a.Height + b.Height) * 0.4f - MathF.Abs(diff.Y);
                    if (overlapX <= 0 || overlapY <= 0) continue;

                    // Mostly push apart up/down so they stand side by side in rows
                    float dirY = diff.Y == 0 ? (i % 2 == 0 ? 1 : -1) : MathF.Sign(diff.Y);
                    Vector2 push = new(MathF.Sign(diff.X == 0 ? 1 : diff.X) * overlapX * 0.5f, dirY * overlapY * 3f);
                    push *= deltaTime;

                    bool aPlanted = IsBiting(a), bPlanted = IsBiting(b);
                    if (aPlanted && bPlanted) continue;
                    if (aPlanted) b.Position += push * 2f;
                    else if (bPlanted) a.Position -= push * 2f;
                    else { a.Position -= push; b.Position += push; }
                }
            }
            float top = FieldTop + 150, bottom = Game.ScreenHeight - 40; // stay below the result banner
            foreach (BattleHorse f in fighters)
                f.Position.Y = Math.Clamp(f.Position.Y, top, bottom);
        }

        private static long SellCorpse(BattleHorse f, bool showText = true)
        {
            long value = Balance.CorpseValue(f.Size);
            GameState.Current.Earn(value);
            f.Sold = true;
            if (showText) FloatingText.Spawn($"+${value}", f.Position, UI.MoneyGreen);
            return value;
        }

        private long UnsoldCorpseValue => fighters.Where(f => f.Dead && !f.Sold).Sum(f => Balance.CorpseValue(f.Size));

        /// <summary> Your whole herd died, but you can afford a new horse: offer one. </summary>
        private bool ShowKilledAllPopup =>
            phase == Phase.Aftermath && lostWholeHerd && !killedAllDismissed &&
            GameState.Current.Horses.Count == 0 &&
            GameState.Current.Money >= Balance.HorsePrice(HorseType.Earth);

        private bool IsBiting(BattleHorse f) => f.Target != null && !f.Target.Dead && f.InReach(f.Target, reachBoost);

        private void Retreat()
        {
            retreated = true;
            EndBattle(playerWon: false);
        }

        private void EndBattle(bool playerWon)
        {
            GameState s = GameState.Current;
            Territory t = Balance.Territories[foughtTerritory];
            won = playerWon;
            // The final territory only counts if you risked it all
            wasConquest = playerWon && foughtTerritory == s.TerritoriesConquered && (!IsFinal(foughtTerritory) || allInBattle);

            // Fallen horses leave the stable forever
            lost = 0;
            foreach (BattleHorse f in fighters.Where(f => f.IsPlayer && f.Dead && f.Owner != null))
            {
                s.Horses.Remove(f.Owner!);
                team.Remove(f.Owner!);
                lost++;
            }
            s.HorsesLost += lost;
            lostWholeHerd = lost > 0 && s.Horses.Count == 0;
            killedAllDismissed = false;

            if (playerWon)
            {
                reward = wasConquest ? t.Reward : (long)(t.Reward * Balance.SkirmishRewardFraction);
                s.Earn(reward);
                s.BattlesWon++;
                if (wasConquest)
                {
                    s.TerritoriesConquered++;
                    chosenTerritory = Math.Min(s.TerritoriesConquered, Balance.Territories.Length - 1);

                    if (s.HasWon)
                    {
                        // You won the whole game! Remember this run (time + the horses that rode in)
                        wonGame = true;
                        RunHistory.Add(s, fighters.Where(f => f.IsPlayer)
                            .Select(f => new RunHorse(f.Name, f.Type, f.Size, !f.Dead)));
                    }
                }
            }
            else
            {
                reward = 0;
                if (!retreated) s.BattlesLost++;
            }

            SaveButton.Save(s);
            phase = Phase.Aftermath;
        }

        private void BackToMap()
        {
            ClearComponents();
            fighters.Clear();
            phase = Phase.Choosing;
        }

        // ------------------------------------------------------------------ drawing
        public override void Draw()
        {
            if (phase == Phase.Choosing)
            {
                DrawChooser();
                return;
            }

            Territory t = Balance.Territories[foughtTerritory];
            int cx = Sidebar.Width + (Game.ScreenWidth - Sidebar.Width) / 2;
            UI.TextCentered(phase == Phase.Fighting ? $"Battle for {t.Name}!" : t.Name, cx, 14, 20, Color.Black);
            Raylib.DrawLine(Sidebar.Width, (int)FieldTop, Game.ScreenWidth, (int)FieldTop, new Color(220, 220, 220, 255));

            // dead first so living horses are drawn on top
            foreach (BattleHorse f in fighters.Where(f => f.Dead)) f.Draw();
            foreach (BattleHorse f in fighters.Where(f => !f.Dead).OrderBy(f => f.Position.Y)) f.Draw();

            UI.Blocked = ShowKilledAllPopup; // the pop-up blocks the buttons underneath
            if (phase == Phase.Aftermath) DrawAftermath(cx);
            if (ShowKilledAllPopup) DrawKilledAllPopup(cx);

            // Run away! Horses that already fell stay gone; everyone else comes home.
            if (phase == Phase.Fighting &&
                UI.Button(new Rectangle(Game.ScreenWidth - 160, Game.ScreenHeight - 50, 140, 36), "Retreat", true, 20))
                Retreat();
        }

        private void DrawAftermath(int cx)
        {
            Rectangle box = new(cx - 250, FieldTop + 6, 500, 110);
            Raylib.DrawRectangleRec(box, new Color(255, 255, 255, 235));
            Raylib.DrawRectangleLinesEx(box, 3, Color.Black);

            int y = (int)box.Y + 10;
            UI.TextCentered(won ? (wonGame ? "YOU WON THE GAME!" : wasConquest ? "TERRITORY CONQUERED!" : "VICTORY!") : retreated ? "RETREAT!" : "DEFEAT...", cx, y, 30, won ? UI.MoneyGreen : Toast.Bad);
            y += 36;
            if (won) UI.TextCentered($"Reward: ${reward}", cx, y, 20, UI.MoneyGreen);
            else UI.TextCentered("The rival ranch keeps its land.", cx, y, 20, UI.Muted);
            y += 24;
            string losses = lost == 0 ? "All your horses made it home!" : lost == 1 ? "1 horse fell in battle. So sad." : $"{lost} horses fell in battle. So sad.";
            if (GameState.Current.Horses.Count == 0)
                losses += GameState.Current.NeedsRescue ? " Head Home: a stray pony needs a new owner." : " Head Home to buy a new horse.";
            UI.TextCentered(losses, cx, y, 10, Color.Black);
            y += 14;
            if (won && !wasConquest && IsFinal(foughtTerritory) && !allInBattle)
                UI.TextCentered("The Glue Factory only falls to a rider who risks it all (sends every horse).", cx, y, 10, Art.UnicornInk);
            else if (fighters.Any(f => f.Dead && !f.Sold))
                UI.TextCentered("Click the fallen horses to sell them for a little money.", cx, y, 10, UI.Muted);

            long unsold = UnsoldCorpseValue;
            if (unsold > 0 &&
                UI.Button(new Rectangle(Game.ScreenWidth - 280, Game.ScreenHeight - 120, 260, 54), "Sell all horse corpses", true, 20, $"+${unsold}"))
            {
                long total = 0;
                foreach (BattleHorse f in fighters.Where(f => f.Dead && !f.Sold).ToList()) total += SellCorpse(f, showText: false);
                Toast.Show($"Sold all the fallen horses for ${total}.", Toast.Good);
            }

            if (UI.Button(new Rectangle(Game.ScreenWidth - 200, Game.ScreenHeight - 56, 180, 42), "Continue"))
                BackToMap();

            // pointer when hovering a corpse
            foreach (BattleHorse f in fighters)
                if (f.Dead && !f.Sold && Input.IsOver(f.Bounds))
                    UI.ShowHandCursor();
        }

        private void DrawChooser()
        {
            GameState s = GameState.Current;
            UI.Blocked = confirmAllIn; // the "Risk it all?" pop-up blocks everything underneath
            int left = Sidebar.Width + 20;
            int screenW = Game.ScreenWidth;
            int screenH = Game.ScreenHeight;

            Raylib.DrawText("Battle for Territory", left, 16, 40, Color.Black);
            string progress = $"Conquered {s.TerritoriesConquered}/{Balance.Territories.Length}";
            Raylib.DrawText(progress, screenW - Raylib.MeasureText(progress, 20) - 20, 28, 20, Color.Black);

            // --- territories
            Raylib.DrawText("1. Choose a territory", left, 70, 20, Color.Black);
            int tw = 400, th = 92;
            for (int i = 0; i < Balance.Territories.Length; i++)
            {
                Territory t = Balance.Territories[i];
                int y = 98 + i * (th + 8);
                Rectangle r = new(left, y, tw, th);
                bool conquered = i < s.TerritoriesConquered;
                bool next = i == s.TerritoriesConquered;
                bool locked = i > s.TerritoriesConquered;

                if (UI.Button(r, "", !locked, selected: chosenTerritory == i))
                    chosenTerritory = i;

                Color c = locked ? UI.Muted : Color.Black;
                Raylib.DrawText($"{i + 1}. {t.Name}", left + 10, y + 8, 20, c);
                string status = conquered ? "CONQUERED" : next ? "NEXT TARGET" : "LOCKED";
                Color statusColor = conquered ? UI.MoneyGreen : next ? Toast.Bad : UI.Muted;
                Raylib.DrawText(status, left + tw - Raylib.MeasureText(status, 10) - 10, y + 12, 10, statusColor);

                long pay = conquered ? (long)(t.Reward * Balance.SkirmishRewardFraction) : t.Reward;
                Raylib.DrawText(locked ? "Conquer the one before it first" : $"Reward: ${pay}{(conquered ? " (skirmish)" : "")}", left + 10, y + 34, 10, locked ? UI.Muted : UI.MoneyGreen);
                Raylib.DrawText(DescribeEnemies(t), left + 10, y + 50, 10, UI.Muted);
                string teamText = IsFinal(i) ? $"Team: {t.TeamSizeText} - risk it all to win!" : $"Team: {t.TeamSizeText}";
                Raylib.DrawText(teamText, left + 10, y + 66, 10, IsFinal(i) && !locked ? Art.UnicornInk : c);
                DrawEnemyPreview(t, new Rectangle(left + tw - 150, y + 30, 140, th - 36), locked);
            }

            // --- team
            int rx = left + tw + 20;
            int rw = screenW - rx - 20;
            Territory chosen = Balance.Territories[Math.Clamp(chosenTerritory, 0, Balance.Territories.Length - 1)];
            int maxTeam = MaxTeamNow(chosen);
            string maxText = chosen.MaxTeam == Balance.AllHorses ? "all" : chosen.MaxTeam.ToString();
            string needs = chosen.MaxTeam == Balance.AllHorses ? $"{chosen.MinTeam}+" : $"{chosen.MinTeam}-{chosen.MaxTeam}";
            Raylib.DrawText($"2. Pick your team ({team.Count}, needs {needs})", rx, 70, 20, Color.Black);

            if (s.Horses.Count == 0)
            {
                Raylib.DrawText("You need horses to battle! Buy some at Home.", rx, 100, 10, UI.Muted);
            }
            else if (UI.Button(new Rectangle(rx + rw - 110, 66, 110, 26), "Pick strongest", true, 10))
            {
                // Strongest horses up to the limit, but leave one home as a witness if the team allows it
                int n = maxTeam;
                if (n == s.Horses.Count && n - 1 >= chosen.MinTeam) n--;
                team.Clear();
                foreach (Horse h in s.Horses.OrderByDescending(h => h.MaxHealth * h.Power).Take(n))
                    team.Add(h);
            }

            int cardH = 50;
            int listTop = 98;
            int listBottom = screenH - 150;
            Rectangle listArea = new(rx, listTop, rw, listBottom - listTop);
            if (Input.IsOver(listArea)) teamScroll -= Input.Wheel * 30;
            teamScroll = Math.Clamp(teamScroll, 0, MathF.Max(0, s.Horses.Count * (cardH + 6) - listArea.Height));

            UI.BeginClip(new Rectangle(listArea.X, listArea.Y, listArea.Width + 1, listArea.Height));
            for (int i = 0; i < s.Horses.Count; i++)
            {
                Horse h = s.Horses[i];
                int y = (int)(listTop + i * (cardH + 6) - teamScroll);
                bool inTeam = team.Contains(h);
                if (UI.Button(new Rectangle(rx, y, rw, cardH), "", true, selected: inTeam) && Input.IsOver(listArea))
                {
                    if (inTeam) team.Remove(h);
                    else if (team.Count < maxTeam) team.Add(h);
                    else Toast.Show($"{chosen.Name}: at most {maxText} horses.", Toast.Bad);
                }
                UI.PictureFit(h.Texture, new Rectangle(rx + 6, y + 5, 56, cardH - 10), h.Tint);
                Raylib.DrawText(h.Name, rx + 70, y + 8, 20, Color.Black);
                Raylib.DrawText($"{h.Description}   HP {h.MaxHealth}   Power {h.Power}", rx + 70, y + 31, 10, UI.Muted);
                Raylib.DrawText(inTeam ? "IN TEAM" : "", rx + rw - 60, y + 8, 10, UI.MoneyGreen);
            }
            UI.EndClip();

            // --- fight button
            int teamHp = team.Sum(h => h.MaxHealth), teamPow = team.Sum(h => h.Power);
            Raylib.DrawText($"Team: {team.Count} horses, {teamHp} HP, {teamPow} Power", rx, listBottom + 10, 10, Color.Black);
            bool allIn = team.Count > 0 && team.Count == s.Horses.Count;
            string enemyText = IsFinal(chosenTerritory) && allIn
                ? $"Risking it all: the enemy brings up to {Balance.AllInEnemyMax} horses!"
                : $"Enemy brings {Math.Max(1, team.Count - 1)}-{team.Count + 1} horses.";
            Raylib.DrawText(enemyText, rx, listBottom + 24, 10, UI.Muted);
            Raylib.DrawText(allIn ? (s.Horses.Count == 1 ? "This is your ONLY horse! If it falls, it's gone forever." : "You're sending EVERY horse you own! Fallen horses are gone forever.")
                                  : "Horses that fall in battle are gone forever!", rx, listBottom + 38, 10, Toast.Bad);

            bool unlocked = chosenTerritory >= 0 && chosenTerritory <= s.TerritoriesConquered && chosenTerritory < Balance.Territories.Length;
            bool sizeOk = team.Count >= chosen.MinTeam && team.Count <= chosen.MaxTeam && team.Count > 0;
            bool canFight = unlocked && sizeOk;
            string fightSub = !unlocked ? "pick a territory"
                : s.Horses.Count < chosen.MinTeam ? $"you need at least {chosen.MinTeam} horses (you own {s.Horses.Count})"
                : !sizeOk ? $"pick {chosen.TeamSizeText}"
                : $"Attack {chosen.Name}";
            if (UI.Button(new Rectangle(rx, screenH - 84, rw, 70), "FIGHT!", canFight, 40, fightSub))
            {
                if (allIn) confirmAllIn = true; // ask first: "Risk it all?"
                else StartBattle();
            }

            if (confirmAllIn) DrawRiskItAll(chosen);
        }

        /// <summary>
        /// Every horse you owned died, but there's enough money (thanks to their corpses)
        /// for a new one. Offers 3 horses based on what you can afford:
        /// only Earth -> Earth, Earth, Earth;  up to Unicorn -> Earth, Earth, Unicorn;  all -> Earth, Unicorn, Pegasus.
        /// </summary>
        private void DrawKilledAllPopup(int cx)
        {
            GameState s = GameState.Current;
            UI.Blocked = false; // this pop-up's own buttons must work

            Raylib.DrawRectangle(0, 0, Game.ScreenWidth, Game.ScreenHeight, new Color(0, 0, 0, 140));
            Rectangle box = new(cx - 330, 110, 660, 420);
            Raylib.DrawRectangleRec(box, UI.Paper);
            Raylib.DrawRectangleLinesEx(box, 3, Color.Black);

            int y = (int)box.Y + 22;
            UI.TextCentered("YOU KILLED ALL YOUR HORSES ;-;", cx, y, 30, Toast.Bad); y += 46;
            UI.TextCentered("But don't worry!", cx, y, 20, Color.Black); y += 28;
            UI.TextCentered("You have enough money from their corpses", cx, y, 20, Color.Black); y += 24;
            UI.TextCentered("to buy a new wee baby horse...", cx, y, 20, Color.Black); y += 30;
            UI.TextCentered("Would you like to purchase one?", cx, y, 20, UI.Muted); y += 36;

            // Which 3 horses to offer
            HorseType[] affordable = Enum.GetValues<HorseType>().Where(t => s.Money >= Balance.HorsePrice(t)).ToArray();
            HorseType[] offer = affordable.Length >= 3 ? new[] { HorseType.Earth, HorseType.Unicorn, HorseType.Pegasus }
                              : affordable.Length == 2 ? new[] { HorseType.Earth, HorseType.Earth, affordable[1] }
                              : new[] { HorseType.Earth, HorseType.Earth, HorseType.Earth };

            int cardW = 190, cardH = 130, gap = 16;
            int x0 = cx - (cardW * 3 + gap * 2) / 2;
            for (int i = 0; i < offer.Length; i++)
            {
                HorseType type = offer[i];
                Rectangle card = new(x0 + i * (cardW + gap), y, cardW, cardH);
                if (UI.Button(card, "", true) && s.TryBuyHorse(type))
                {
                    killedAllDismissed = true;
                    break;
                }
                UI.PictureFit(Art.HorseTexture(type), new Rectangle(card.X + 20, card.Y + 8, cardW - 40, 72), Art.HorseInk(type));
                UI.TextCentered(type.ToString(), (int)(card.X + cardW / 2), (int)card.Y + 84, 20, Color.Black);
                UI.TextCentered($"${Balance.HorsePrice(type)}", (int)(card.X + cardW / 2), (int)card.Y + 106, 20, UI.MoneyGreen);
            }

            if (UI.Button(new Rectangle(cx - 80, box.Y + box.Height - 52, 160, 36), "No thanks", true, 20))
                killedAllDismissed = true;
        }

        /// <summary>
        /// Pop-up when you send every horse you own. Leaving one behind as a witness means
        /// you can always keep playing; risking it all can lose you everything.
        /// </summary>
        private void DrawRiskItAll(Territory t)
        {
            GameState s = GameState.Current;
            UI.Blocked = false; // this pop-up's own buttons must work

            Raylib.DrawRectangle(0, 0, Game.ScreenWidth, Game.ScreenHeight, new Color(0, 0, 0, 140));
            int cx = Sidebar.Width + (Game.ScreenWidth - Sidebar.Width) / 2;
            Rectangle box = new(cx - 320, 130, 640, 330);
            Raylib.DrawRectangleRec(box, UI.Paper);
            Raylib.DrawRectangleLinesEx(box, 3, Color.Black);

            int y = (int)box.Y + 22;
            UI.TextCentered("Risk it all?", cx, y, 40, Toast.Bad); y += 54;
            UI.TextCentered($"You're sending EVERY horse you own ({s.Horses.Count}) into battle.", cx, y, 20, Color.Black); y += 28;
            UI.TextCentered("If things go wrong, you could lose them all.", cx, y, 20, Color.Black); y += 36;
            UI.TextCentered("Leave one behind in the pen as a witness,", cx, y, 20, UI.Muted); y += 24;
            UI.TextCentered("and you can always keep playing.", cx, y, 20, UI.Muted); y += 30;
            if (IsFinal(chosenTerritory))
                UI.TextCentered($"But {t.Name} only falls to a rider who risks it all - and that wins the game!", cx, y, 10, Art.UnicornInk);

            float by = box.Y + box.Height - 66;
            bool canLeaveOne = team.Count - 1 >= t.MinTeam;
            if (UI.Button(new Rectangle(cx - 300, by, 190, 48), "Risk it all!", true, 20))
            {
                confirmAllIn = false;
                StartBattle();
            }
            if (UI.Button(new Rectangle(cx - 95, by, 190, 48), "Leave one behind", canLeaveOne, 20,
                    canLeaveOne ? "keeps your weakest home" : $"needs at least {t.MinTeam}"))
            {
                Horse weakest = team.OrderBy(h => h.MaxHealth * h.Power).ThenBy(h => h.Fitness).First();
                team.Remove(weakest);
                confirmAllIn = false;
                Toast.Show($"{weakest.Name} stays home as a witness.", Toast.Info);
            }
            if (UI.Button(new Rectangle(cx + 110, by, 190, 48), "Go back", true, 20))
                confirmAllIn = false;

        }

        private static string DescribeEnemies(Territory t)
        {
            string[] sizes = { "Small", "Medium", "Large" };
            int most = Array.IndexOf(t.SizeWeights, t.SizeWeights.Max());
            string magic = t.MagicChance < 0.25f ? "mostly Earth" : t.MagicChance < 0.6f ? "some magic" : "lots of magic";
            return $"Enemies: mostly {sizes[most]}, {magic}";
        }

        private static void DrawEnemyPreview(Territory t, Rectangle box, bool locked)
        {
            // three little red horses sized like the territory's typical enemy
            int most = Array.IndexOf(t.SizeWeights, t.SizeWeights.Max());
            float w = 30 + most * 10;
            for (int i = 0; i < 3; i++)
            {
                Rectangle r = new(box.X + box.Width - (i + 1) * (w * 0.8f) - 4, box.Y + box.Height - w * 0.7f, w, w * 0.7f);
                UI.Picture(Art.Earth, r, locked ? new Color(200, 200, 200, 255) : Art.EnemyInk, flip: true);
            }
        }
    }
}
