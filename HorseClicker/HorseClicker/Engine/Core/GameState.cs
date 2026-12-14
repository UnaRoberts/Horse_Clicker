namespace HorseClicker
{
    /// <summary> A horse that died, for the graveyard. Place = territory or league, Cause = how. RunSeconds = run clock when it died. </summary>
    public record FallenHorse(string Name, HorseType Type, HorseSize Size, int Fitness, string Place, string Cause, double RunSeconds);

    /// <summary>
    /// Everything about the player's progress: money, hay, horses, upgrades, territory.
    /// There is exactly one at a time: GameState.Current. Restarting the game just makes a new one.
    ///
    /// Tick() runs every frame no matter which scene you're looking at, so stablehands
    /// keep working while you're at the races (it's an idle game!).
    /// </summary>
    public class GameState
    {
        public static GameState Current { get; set; } = new();

        public string PlayerName = "unknown";
        public string RanchName = "";   // typed on New Game, shown on the save slots
        public long LastSaved;          // unix seconds, read from the save (the title screen sorts by it)
        public long Money = Balance.StartingMoney;
        public double Hay = Balance.StartingHay;

        public int PenLevel;        // index into Balance.PenCapacity
        public int PitchforkLevel;  // index into Balance.HayPerClick
        public int StablehandTier;  // index into Balance.StablehandTierNames

        public readonly List<Horse> Horses = new();
        public readonly List<StableHand> Stablehands = new();

        // Auto-race: unlocks when you've won every league once (index = Balance.Leagues)
        public readonly bool[] LeaguesWon = new bool[Balance.Leagues.Length];
        // One auto-race slot per league (index = Balance.Leagues), so up to 3 horses can auto-race at once
        public readonly AutoRace[] AutoRaces = Enumerable.Range(0, Balance.Leagues.Length).Select(i => new AutoRace(i)).ToArray();

        public int TerritoriesConquered; // 0..5. Conquer them all to win.
        public double RunSeconds;        // play time since New Game (stops when you win)
        public int RunNumber;            // which New Game this is: run #001, #002... (0 = old save)
        public bool HasSeenVictory;

        // Tutorials (see Tutorial.cs): which pop-ups were seen / steps done on THIS ranch, and "Skip tutorials"
        public readonly HashSet<string> TutorialFlags = new();
        public bool TutorialsOff;

        // Fun stats
        public int RacesRun, RacesWon, BattlesWon, BattlesLost, HorsesLost, HorsesBought;
        public int EnemiesKilled;       // rival horses your horses have killed in battle
        public long TotalEarned;
        public double TotalHayGathered; // every hay you got (clicks, stablehands, offline), for the "Hay Baron" achievement
        public long RaceEarnings;       // prize money from races (manual + auto), for "Track Tycoon"

        // Every horse that died on this ranch (newest last)
        public readonly List<FallenHorse> Graveyard = new();

        // Raised when a stablehand feeds a horse, so the pen can show hay flying over
        public event Action<int, Horse>? StablehandFed;

        // ------------------------------------------------------------ handy numbers
        public int PenCapacity => Balance.PenCapacity[PenLevel];
        public int HayPerClick => Balance.HayPerClick[PitchforkLevel];
        public bool PenFull => Horses.Count >= PenCapacity;
        public bool HasWon => TerritoriesConquered >= Balance.Territories.Length;
        public bool AutoRaceUnlocked => LeaguesWon.All(w => w);
        public int LeaguesWonCount => LeaguesWon.Count(w => w);

        /// <summary> Auto-racers are "away": not in the pen, and can't race, battle or be sold. </summary>
        public bool IsAway(Horse h) => AutoRaces.Any(a => a.Horse == h);
        public AutoRace? AutoRaceOf(Horse h) => AutoRaces.FirstOrDefault(a => a.Horse == h);
        public int AutoRacersCount => AutoRaces.Count(a => a.Active);
        /// <summary> The first auto-racer waiting on the "exhausted" pop-up (null = none). </summary>
        public AutoRace? AutoRaceNeedingDecision => AutoRaces.FirstOrDefault(a => a.NeedsDecision);
        public List<Horse> HorsesHome => Horses.Where(h => !IsAway(h)).ToList();
        public float HayPerSecond => Stablehands.Count * Balance.StablehandHayPerSecond[StablehandTier];

        // No horses and can't afford one = stuck. The pen offers a free stray pony so you can always recover.
        public bool NeedsRescue => Horses.Count == 0 && Money < Balance.HorsePrice(HorseType.Earth);

        // ------------------------------------------------------------ every frame
        public void Tick(float deltaTime)
        {
            if (!HasWon) RunSeconds += deltaTime; // the speedrun clock

            foreach (Horse h in Horses)
                h.TickTimers(deltaTime);

            foreach (AutoRace auto in AutoRaces)
                auto.Update(this, deltaTime);

            // Stablehands gather hay...
            AddHay(HayPerSecond * deltaTime);

            // ...and feed whoever is hungry
            for (int i = 0; i < Stablehands.Count; i++)
            {
                StableHand hand = Stablehands[i];
                hand.BusyAnim = MathF.Max(0, hand.BusyAnim - deltaTime);
                hand.WorkTimer -= deltaTime;
                if (hand.WorkTimer > 0) continue;

                // Feed the first hungry horse we have enough hay for (Unicorns eat 2, Pegasi 3)
                Horse? hungry = Horses.FirstOrDefault(h => h.IsHungry && !IsAway(h) && Hay >= h.HayPerFeed);
                if (hungry == null)
                {
                    hand.WorkTimer = 0.25f; // check again soon
                    continue;
                }

                Hay -= hungry.HayPerFeed;
                bool grew = hungry.Feed();
                if (grew) Toast.Show($"{hungry.Name} grew to {hungry.Size}!", Toast.Good);
                hand.WorkTimer = Balance.StablehandFeedDelay[StablehandTier];
                hand.BusyAnim = 0.4f;
                StablehandFed?.Invoke(i, hungry);
            }
        }

        // ------------------------------------------------------------ deaths
        /// <summary> A horse died: it leaves the ranch for good and goes into the graveyard. </summary>
        public void RecordDeath(Horse horse, string place, string cause)
        {
            Horses.Remove(horse);
            HorsesLost++;
            Graveyard.Add(new FallenHorse(horse.Name, horse.Type, horse.Size, horse.Fitness, place, cause, RunSeconds));
        }

        // ------------------------------------------------------------ money & hay
        public bool TrySpend(long amount)
        {
            if (Money < amount)
            {
                Toast.Show($"Not enough money! Need ${amount}", Toast.Bad);
                return false;
            }
            Money -= amount;
            return true;
        }

        public void Earn(long amount)
        {
            Money += amount;
            TotalEarned += amount;
        }

        /// <summary> Adds hay (there's no storage limit). Returns how much was added. </summary>
        public double AddHay(double amount)
        {
            if (amount <= 0) return 0;
            Hay += amount;
            TotalHayGathered += amount;
            return amount;
        }

        /// <summary> Player feeds a horse by dragging hay onto it. </summary>
        public bool TryFeed(Horse horse)
        {
            if (horse.Fitness >= Balance.MaxFitness)
            {
                Toast.Show($"{horse.Name} is already at max fitness!", Toast.Info);
                return false;
            }
            if (horse.FeedCooldown > 0)
            {
                Toast.Show($"{horse.Name} isn't hungry yet ({horse.FeedCooldown:0}s)", Toast.Info);
                return false;
            }
            int cost = horse.HayPerFeed;
            if (Hay < cost)
            {
                Toast.Show(Hay < 1 ? "Out of hay! Click the hay bale to gather more."
                                   : $"{horse.Name} eats {cost} hay per feed. Click the bale for more!", Toast.Bad);
                return false;
            }

            Hay -= cost;
            Tutorial.CountFeed(this);
            if (horse.Feed())
                Toast.Show($"{horse.Name} grew to {horse.Size}!", Toast.Good);
            return true;
        }

        /// <summary>
        /// Hay snack for a horse resting after a race: takes up to Balance.RestSnackSeconds off its rest.
        /// If it was hungry too, the snack also counts as a normal feed (+1 Fitness) at no extra cost.
        /// Stablehands never do this: spending hay to race sooner is the player's call.
        /// </summary>
        public bool TrySnack(Horse horse)
        {
            if (horse.RestCooldown <= 0) return false;
            int cost = Balance.RestSnackCost(horse.Type, horse.RestCooldown);
            if (Hay < cost)
            {
                Toast.Show($"A snack for {horse.Name} costs {cost} hay. Click the bale for more!", Toast.Bad);
                return false;
            }

            Hay -= cost;
            horse.RestCooldown = MathF.Max(0, horse.RestCooldown - Balance.RestSnackSeconds);
            if (horse.IsHungry && horse.Feed())
                Toast.Show($"{horse.Name} grew to {horse.Size}!", Toast.Good);
            if (horse.IsRested)
                Toast.Show($"{horse.Name} is ready to race!", Toast.Good);
            return true;
        }

        // ------------------------------------------------------------ shop actions
        public bool TryBuyHorse(HorseType type)
        {
            if (PenFull)
            {
                Toast.Show("Your pen is full! Upgrade it first.", Toast.Bad);
                return false;
            }
            if (!TrySpend(Balance.HorsePrice(type))) return false;

            Horse horse = new(HorseNames.Random(Horses.Select(h => h.Name)), type);
            horse.PlaceRandomlyInPen();
            Horses.Add(horse);
            HorsesBought++;
            Toast.Show($"Welcome, {horse.Name} the {type.Label()}!", Toast.Good);
            return true;
        }

        /// <summary> Free Small Earth horse, only when you're completely stuck. </summary>
        public void AdoptStray()
        {
            if (!NeedsRescue) return;
            Horse horse = new(HorseNames.Random(Horses.Select(h => h.Name)), HorseType.Earth);
            horse.PlaceRandomlyInPen();
            Horses.Add(horse);
            Toast.Show($"{horse.Name} wandered in from the hills. Take good care of them!", Toast.Good);
        }

        public void SellHorse(Horse horse)
        {
            if (IsAway(horse))
            {
                Toast.Show($"{horse.Name} is auto-racing! Pull it out first.", Toast.Bad);
                return;
            }
            if (!Horses.Remove(horse)) return;
            Earn(horse.SellPrice);
            Toast.Show($"Sold {horse.Name} for ${horse.SellPrice}", Toast.Info);
        }

        /// <summary> Sells every horse at home (auto-racers are away, so they stay). Returns the money made. </summary>
        public long SellAllHorses()
        {
            List<Horse> home = HorsesHome;
            long total = home.Sum(h => h.SellPrice);
            foreach (Horse h in home) Horses.Remove(h);
            if (home.Count > 0)
            {
                Earn(total);
                Toast.Show($"Sold {home.Count} horse{(home.Count == 1 ? "" : "s")} for ${total}", Toast.Info);
            }
            return total;
        }

        public long NextPenCost => PenLevel + 1 < Balance.PenCapacity.Length ? Balance.PenUpgradeCost[PenLevel + 1] : -1;
        public long NextPitchforkCost => PitchforkLevel + 1 < Balance.HayPerClick.Length ? Balance.PitchforkCost[PitchforkLevel + 1] : -1;
        public long NextTierCost => StablehandTier + 1 < Balance.StablehandTierNames.Length ? Balance.StablehandTierCost[StablehandTier + 1] : -1;
        public long NextStablehandCost => Stablehands.Count < Balance.MaxStablehands ? Balance.StablehandHireCost(Stablehands.Count) : -1;

        public void UpgradePen()
        {
            if (NextPenCost < 0 || !TrySpend(NextPenCost)) return;
            PenLevel++;
            Tutorial.Done(this, Tutorial.PenUpgraded);
            Toast.Show($"Bigger pen! Room for {PenCapacity} horses.", Toast.Good);
        }

        public void UpgradePitchfork()
        {
            if (NextPitchforkCost < 0 || !TrySpend(NextPitchforkCost)) return;
            PitchforkLevel++;
            Toast.Show($"Better pitchfork! +{HayPerClick} hay per click.", Toast.Good);
        }

        public void HireStablehand()
        {
            if (NextStablehandCost < 0 || !TrySpend(NextStablehandCost)) return;
            Stablehands.Add(new StableHand());
            Toast.Show("A new stablehand joins the ranch!", Toast.Good);
        }

        public void UpgradeStablehandTier()
        {
            if (NextTierCost < 0 || !TrySpend(NextTierCost)) return;
            StablehandTier++;
            Toast.Show($"Your stablehands are now {Balance.StablehandTierNames[StablehandTier]}!", Toast.Good);
        }
    }
}
