using Raylib_cs;
using System.Numerics;

namespace HorseClicker
{
    /// <summary>
    /// (GDD 3) Battles: pick up to 5 horses and attack a rival ranch's territory.
    /// The enemy brings your team size +/- 1 horses. Horses charge, bite each other
    /// (Power damage every second) until one side is gone.
    ///   Win  -> LOTS of money, and you conquer the territory. Conquer all 5 to win the game.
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
            // Leaving mid-fight: let it play out instantly so nobody can dodge losses
            if (phase == Phase.Fighting)
            {
                for (int i = 0; i < 2000 && phase == Phase.Fighting; i++)
                    Simulate(1f / 30f);
            }
            if (phase == Phase.Aftermath) BackToMap();
        }

        // ------------------------------------------------------------------ setup
        private void StartBattle()
        {
            GameState s = GameState.Current;
            if (team.Count == 0)
            {
                Toast.Show("Pick at least one horse for your team!", Toast.Bad);
                return;
            }

            ClearComponents();
            fighters.Clear();

            foughtTerritory = chosenTerritory;
            Territory t = Balance.Territories[chosenTerritory];
            int enemyCount = Math.Clamp(team.Count + Random.Shared.Next(-1, 2), 1, Balance.MaxBattleTeam + 1);

            List<Horse> mine = team.ToList();
            for (int i = 0; i < mine.Count; i++)
            {
                Horse h = mine[i];
                Spawn(new BattleHorse(h.Type, h.Size, h.Name, true, h, bonusHp: Balance.FitnessBonusHp(h.Fitness)), i, mine.Count);
            }

            List<string> enemyNames = new();
            for (int i = 0; i < enemyCount; i++)
            {
                HorseSize size = PickWeighted(t.SizeWeights);
                HorseType type = Random.Shared.NextSingle() < t.MagicChance
                    ? (Random.Shared.Next(2) == 0 ? HorseType.Unicorn : HorseType.Pegasus)
                    : HorseType.Earth;
                string name = HorseNames.RandomEnemy();
                while (enemyNames.Contains(name) && enemyNames.Count < 12) name = HorseNames.RandomEnemy();
                enemyNames.Add(name);
                Spawn(new BattleHorse(type, size, name, false), i, enemyCount);
            }

            endTimer = 0;
            phase = Phase.Fighting;
        }

        private void Spawn(BattleHorse f, int index, int count)
        {
            int screenW = Raylib.GetScreenWidth();
            int screenH = Raylib.GetScreenHeight();
            float x = f.IsPlayer ? Sidebar.Width + 90 : screenW - 90;
            float top = FieldTop + 150, span = screenH - 40 - top;
            f.Position = new Vector2(x + Random.Shared.Next(-20, 21), top + span * (index + 0.5f) / count);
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
                    if (Input.Clicked)
                    {
                        foreach (BattleHorse f in fighters)
                        {
                            if (f.Dead && !f.Sold && Input.IsOver(f.Bounds))
                            {
                                long value = Balance.CorpseValue(f.Size);
                                GameState.Current.Earn(value);
                                f.Sold = true;
                                FloatingText.Spawn($"+${value}", f.Position, UI.MoneyGreen);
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

                if (f.InReach(target))
                {
                    f.FaceRight(target.Position.X > f.Position.X);
                    f.AttackTimer -= deltaTime;
                    if (f.AttackTimer <= 0)
                    {
                        f.AttackTimer = Balance.AttackInterval;
                        target.Hp -= f.Power;
                        target.HitFlash = 1f;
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
            if (f.Target != null && !f.Target.Dead && f.InReach(f.Target)) return f.Target; // stay on it while biting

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

        // Horses on the same side gently push away from each other so they don't stack up
        private void KeepApart(float deltaTime)
        {
            for (int i = 0; i < fighters.Count; i++)
            {
                for (int j = i + 1; j < fighters.Count; j++)
                {
                    BattleHorse a = fighters[i], b = fighters[j];
                    if (a.Dead || b.Dead) continue;

                    // Horses are wide and short, so check overlap as a box, not a circle
                    Vector2 diff = b.Position - a.Position;
                    float overlapX = (a.Width + b.Width) * (a.IsPlayer == b.IsPlayer ? 0.45f : 0.3f) - MathF.Abs(diff.X);
                    float overlapY = (a.Height + b.Height) * 0.4f - MathF.Abs(diff.Y);
                    if (overlapX <= 0 || overlapY <= 0) continue;

                    // Mostly push apart up/down so they stand side by side in rows
                    float dirY = diff.Y == 0 ? (i % 2 == 0 ? 1 : -1) : MathF.Sign(diff.Y);
                    Vector2 push = new(0, dirY * overlapY * 4f * deltaTime);
                    if (a.IsPlayer == b.IsPlayer)
                        push.X = MathF.Sign(diff.X == 0 ? 1 : diff.X) * overlapX * 1.5f * deltaTime;
                    a.Position -= push;
                    b.Position += push;
                }
            }
            float top = FieldTop + 150, bottom = Raylib.GetScreenHeight() - 40; // stay below the result banner
            foreach (BattleHorse f in fighters)
                f.Position.Y = Math.Clamp(f.Position.Y, top, bottom);
        }

        private void EndBattle(bool playerWon)
        {
            GameState s = GameState.Current;
            Territory t = Balance.Territories[foughtTerritory];
            won = playerWon;
            wasConquest = playerWon && foughtTerritory == s.TerritoriesConquered;

            // Fallen horses leave the stable forever
            lost = 0;
            foreach (BattleHorse f in fighters.Where(f => f.IsPlayer && f.Dead && f.Owner != null))
            {
                s.Horses.Remove(f.Owner!);
                team.Remove(f.Owner!);
                lost++;
            }
            s.HorsesLost += lost;

            if (playerWon)
            {
                reward = wasConquest ? t.Reward : (long)(t.Reward * Balance.SkirmishRewardFraction);
                s.Earn(reward);
                s.BattlesWon++;
                if (wasConquest)
                {
                    s.TerritoriesConquered++;
                    chosenTerritory = Math.Min(s.TerritoriesConquered, Balance.Territories.Length - 1);
                }
            }
            else
            {
                reward = 0;
                s.BattlesLost++;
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
            int cx = Sidebar.Width + (Raylib.GetScreenWidth() - Sidebar.Width) / 2;
            UI.TextCentered(phase == Phase.Fighting ? $"Battle for {t.Name}!" : t.Name, cx, 14, 20, Color.Black);
            Raylib.DrawLine(Sidebar.Width, (int)FieldTop, Raylib.GetScreenWidth(), (int)FieldTop, new Color(220, 220, 220, 255));

            // dead first so living horses are drawn on top
            foreach (BattleHorse f in fighters.Where(f => f.Dead)) f.Draw();
            foreach (BattleHorse f in fighters.Where(f => !f.Dead).OrderBy(f => f.Position.Y)) f.Draw();

            if (phase == Phase.Aftermath) DrawAftermath(cx);
        }

        private void DrawAftermath(int cx)
        {
            Rectangle box = new(cx - 250, FieldTop + 6, 500, 110);
            Raylib.DrawRectangleRec(box, new Color(255, 255, 255, 235));
            Raylib.DrawRectangleLinesEx(box, 3, Color.Black);

            int y = (int)box.Y + 10;
            UI.TextCentered(won ? (wasConquest ? "TERRITORY CONQUERED!" : "VICTORY!") : "DEFEAT...", cx, y, 30, won ? UI.MoneyGreen : Toast.Bad);
            y += 36;
            if (won) UI.TextCentered($"Reward: ${reward}", cx, y, 20, UI.MoneyGreen);
            else UI.TextCentered("The rival ranch keeps its land.", cx, y, 20, UI.Muted);
            y += 24;
            string losses = lost == 0 ? "All your horses made it home!" : lost == 1 ? "1 horse fell in battle. So sad." : $"{lost} horses fell in battle. So sad.";
            if (GameState.Current.Horses.Count == 0)
                losses += GameState.Current.NeedsRescue ? " Head Home: a stray pony needs a new owner." : " Head Home to buy a new horse.";
            UI.TextCentered(losses, cx, y, 10, Color.Black);
            y += 14;
            if (fighters.Any(f => f.Dead && !f.Sold))
                UI.TextCentered("Click the fallen horses to sell them for a little money.", cx, y, 10, UI.Muted);

            if (UI.Button(new Rectangle(Raylib.GetScreenWidth() - 200, Raylib.GetScreenHeight() - 56, 180, 42), "Continue"))
                BackToMap();

            // pointer when hovering a corpse
            foreach (BattleHorse f in fighters)
                if (f.Dead && !f.Sold && Input.IsOver(f.Bounds))
                    UI.ShowHandCursor();
        }

        private void DrawChooser()
        {
            GameState s = GameState.Current;
            int left = Sidebar.Width + 20;
            int screenW = Raylib.GetScreenWidth();
            int screenH = Raylib.GetScreenHeight();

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
                DrawEnemyPreview(t, new Rectangle(left + tw - 150, y + 30, 140, th - 36), locked);
            }

            // --- team
            int rx = left + tw + 20;
            int rw = screenW - rx - 20;
            Raylib.DrawText($"2. Pick your team ({team.Count}/{Balance.MaxBattleTeam})", rx, 70, 20, Color.Black);

            if (s.Horses.Count == 0)
            {
                Raylib.DrawText("You need horses to battle! Buy some at Home.", rx, 100, 10, UI.Muted);
            }
            else if (UI.Button(new Rectangle(rx + rw - 110, 66, 110, 26), "Pick strongest", true, 10))
            {
                team.Clear();
                foreach (Horse h in s.Horses.OrderByDescending(h => h.MaxHealth * h.Power).Take(Balance.MaxBattleTeam))
                    team.Add(h);
            }

            int cardH = 50;
            int listTop = 98;
            int listBottom = screenH - 150;
            Rectangle listArea = new(rx, listTop, rw, listBottom - listTop);
            if (Input.IsOver(listArea)) teamScroll -= Input.Wheel * 30;
            teamScroll = Math.Clamp(teamScroll, 0, MathF.Max(0, s.Horses.Count * (cardH + 6) - listArea.Height));

            Raylib.BeginScissorMode((int)listArea.X, (int)listArea.Y, (int)listArea.Width + 1, (int)listArea.Height);
            for (int i = 0; i < s.Horses.Count; i++)
            {
                Horse h = s.Horses[i];
                int y = (int)(listTop + i * (cardH + 6) - teamScroll);
                bool inTeam = team.Contains(h);
                if (UI.Button(new Rectangle(rx, y, rw, cardH), "", true, selected: inTeam) && Input.IsOver(listArea))
                {
                    if (inTeam) team.Remove(h);
                    else if (team.Count < Balance.MaxBattleTeam) team.Add(h);
                    else Toast.Show($"Only {Balance.MaxBattleTeam} horses can fight at once.", Toast.Bad);
                }
                UI.PictureFit(h.Texture, new Rectangle(rx + 6, y + 5, 56, cardH - 10), h.Tint);
                Raylib.DrawText(h.Name, rx + 70, y + 8, 20, Color.Black);
                Raylib.DrawText($"{h.Description}   HP {h.MaxHealth}   Power {h.Power}", rx + 70, y + 31, 10, UI.Muted);
                Raylib.DrawText(inTeam ? "IN TEAM" : "", rx + rw - 60, y + 8, 10, UI.MoneyGreen);
            }
            Raylib.EndScissorMode();

            // --- fight button
            int teamHp = team.Sum(h => h.MaxHealth), teamPow = team.Sum(h => h.Power);
            Raylib.DrawText($"Team: {team.Count} horses, {teamHp} HP, {teamPow} Power", rx, listBottom + 10, 10, Color.Black);
            Raylib.DrawText($"Enemy brings {Math.Max(1, team.Count - 1)}-{team.Count + 1} horses.", rx, listBottom + 24, 10, UI.Muted);
            bool allIn = team.Count > 0 && team.Count == s.Horses.Count;
            Raylib.DrawText(allIn ? (s.Horses.Count == 1 ? "This is your ONLY horse! If it falls, it's gone forever." : "You're sending EVERY horse you own! Fallen horses are gone forever.")
                                  : "Horses that fall in battle are gone forever!", rx, listBottom + 38, 10, Toast.Bad);

            bool canFight = team.Count > 0 && chosenTerritory >= 0 && chosenTerritory <= s.TerritoriesConquered && chosenTerritory < Balance.Territories.Length;
            if (UI.Button(new Rectangle(rx, screenH - 84, rw, 70), "FIGHT!", canFight, 40,
                    canFight ? $"Attack {Balance.Territories[chosenTerritory].Name}" : "pick a territory and a team"))
                StartBattle();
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
