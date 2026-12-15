using Raylib_cs;

namespace HorseClicker;

/// <summary>
/// Auto-race: mid-game passive money. Unlocks once you've WON every league at least once.
/// There is one auto-race slot per league (GameState.AutoRaces), so up to 3 horses can race at once.
/// Each slot's horse races its league over and over (watch them on the little tracks at the bottom of the pen):
///
///   race (the same race simulation as the Race screen) -> prize -> break: a stablehand brings a hay snack -> race ...
///
/// Every race costs the league's entry fee, and after it a hay snack (Balance.AutoRaceSnackCost: 10 / 20 / 30 hay).
/// No stablehands, or not enough hay = the horse is EXHAUSTED. Everything stops and the game asks:
/// pull it out, or keep racing it exhausted (each exhausted race: Balance.AutoRaceDeathChance that it DIES).
/// It runs in every scene while the game is open (not while it's closed). The racing horse is "away":
/// it isn't in the pen and can't be raced, battled or sold until you pull it out.
///
/// SPRINT mode (toggle on the little track): the break between races drops from 12s to 4s, but every
/// sprint race can kill the horse: 33% at first, +2% after every sprint race, until you pull it out.
/// </summary>
public class AutoRace
{
    public enum Phase { Racing, Break, WaitingForDecision }
    public const int Lanes = 5;

    public AutoRace(int league) => League = league;

    public Horse? Horse { get; private set; }
    public int League { get; }                       // this slot always races this league (index into Balance.Leagues)
    public Phase State { get; private set; } = Phase.Break;
    public bool Active => Horse != null;
    public bool NeedsDecision => Active && State == Phase.WaitingForDecision;

    public bool Sprint { get; set; }                 // short breaks, big risk (see Balance.SprintRisk)
    public int SprintRaces { get; private set; }     // sprint races run since it was enrolled: each one adds risk
    public float SprintRisk => Balance.SprintRisk(SprintRaces);
    private float BreakSeconds => Sprint ? Balance.AutoRaceSprintBreakSeconds : Balance.AutoRaceBreakSeconds;

    public bool Exhausted { get; private set; }     // missed its last snack
    public bool RiskAccepted { get; private set; }  // player chose "keep racing" while exhausted
    private bool raceIsExhausted;                    // the race running now started exhausted (+ risk accepted)
    private bool raceIsSprint;                       // the race running now is a sprint

    // The current race, for the mini track
    public readonly float[] FinishTimes = new float[Lanes];      // seconds each lane needs to finish
    public readonly int[] Places = new int[Lanes];               // 1..5
    public readonly HorseType[] LaneTypes = new HorseType[Lanes];
    public int PlayerLane { get; private set; }
    public float Timer { get; private set; }        // seconds into the race, or into the break
    public float RaceLength { get; private set; }   // the race "ends" a moment after your horse finishes

    // Since this horse was enrolled
    public int Races { get; private set; }
    public long Earned { get; private set; }
    public int LastPlace { get; private set; }
    public long LastPrize { get; private set; }
    public string News { get; private set; } = "";  // shown on the track during the break

    public int SnackCost => Horse == null ? 0 : Balance.AutoRaceSnackCost(Horse.Type);
    public float BreakLeft => MathF.Max(0, BreakSeconds - Timer);

    // ------------------------------------------------------------------ enroll / pull out
    public void Enroll(GameState s, Horse horse)
    {
        Horse = horse;
        Races = 0;
        Sprint = false;
        SprintRaces = 0;
        Earned = 0;
        LastPlace = 0;
        Exhausted = false;
        RiskAccepted = false;
        StartRace(s);
    }

    /// <summary> Back to the pen. It rests like after a normal race, and its sprint strain is forgotten. </summary>
    public void PullOut(string? why = null)
    {
        if (Horse == null) return;
        Sprint = false;
        SprintRaces = 0;
        Horse.PlaceRandomlyInPen();
        Horse.RestCooldown = Balance.RaceRestSeconds[0];
        Toast.Show(why ?? $"{Horse.Name} is back in the pen, resting.", Toast.Info);
        Horse = null;
        State = Phase.Break;
    }

    /// <summary> Answer to the "exhausted" pop-up: keep going, each exhausted race may kill it. </summary>
    public void KeepRacing()
    {
        if (!NeedsDecision) return;
        RiskAccepted = true;
        State = Phase.Break;
        Timer = 0;
        News = "EXHAUSTED - racing anyway!";
    }

    /// <summary> Used when loading a save: the horse goes straight back to auto-racing (after a break). </summary>
    public void Restore(Horse horse, int races, long earned, bool exhausted, bool sprint, int sprintRaces)
    {
        Horse = horse;
        Races = races;
        Sprint = sprint;
        SprintRaces = Math.Max(0, sprintRaces);
        Earned = earned;
        Exhausted = exhausted;
        RiskAccepted = false;
        State = Phase.Break;
        Timer = 0;
        News = "Back at the track!";
    }

    // ------------------------------------------------------------------ every frame
    public void Update(GameState s, float deltaTime)
    {
        if (Horse == null) return;
        if (!s.Horses.Contains(Horse)) { Horse = null; return; } // sold / lost some other way

        switch (State)
        {
            case Phase.Racing:
                Timer += deltaTime;
                if (Timer >= RaceLength) FinishRace(s);
                break;
            case Phase.Break:
                Timer += deltaTime;
                if (Timer >= BreakSeconds) StartRace(s);
                break;
            case Phase.WaitingForDecision:
                break; // the game shows the pop-up and waits for you
        }
    }

    private void StartRace(GameState s)
    {
        if (Horse == null) return;
        League league = Balance.Leagues[League];
        if (league.EntryFee > 0 && s.Money < league.EntryFee)
        {
            PullOut($"Not enough money for the {league.Name} entry fee. {Horse.Name} came home.");
            return;
        }
        if (league.EntryFee > 0) s.TrySpend(league.EntryFee);

        // Exhausted but there's hay again (or a stablehand now)? They bring the missed snack before the start.
        if (Exhausted && s.Stablehands.Count > 0 && s.Hay >= SnackCost)
        {
            s.Hay -= SnackCost;
            Exhausted = false;
            RiskAccepted = false;
            Toast.Show($"{Horse.Name} got its snack and isn't exhausted anymore.", Toast.Good);
        }

        // Same race as the Race screen: 4 rivals from the league's speed range, everyone wobbles
        PlayerLane = Random.Shared.Next(Lanes);
        for (int lane = 0; lane < Lanes; lane++)
        {
            bool mine = lane == PlayerLane;
            float mph = mine ? Horse.SpeedMph : league.MinMph + Random.Shared.NextSingle() * (league.MaxMph - league.MinMph);
            LaneTypes[lane] = mine ? Horse.Type : (HorseType)Random.Shared.Next(3);
            FinishTimes[lane] = SimulateFinishTime(mph);
        }
        int[] order = Enumerable.Range(0, Lanes).OrderBy(l => FinishTimes[l]).ToArray();
        for (int p = 0; p < Lanes; p++) Places[order[p]] = p + 1;

        // Like a real race: once your horse is in, a short wait, then everyone left is placed
        RaceLength = MathF.Min(FinishTimes.Max(), FinishTimes[PlayerLane] + 1.2f);
        raceIsExhausted = Exhausted && RiskAccepted;
        raceIsSprint = Sprint;
        s.RacesRun++;
        Timer = 0;
        State = Phase.Racing;
    }

    /// <summary> Runs one RaceHorse down the real track length with the real speed wobble. </summary>
    private static float SimulateFinishTime(float mph)
    {
        RaceHorse r = new(Art.Earth, "", mph, () => UI.Ink);
        const float step = 1f / 60f;
        float t = 0;
        while (r.Position.X < RaceScene.TrackLength && t < 120f)
        {
            r.Update(step);
            t += step;
        }
        return t;
    }

    private void FinishRace(GameState s)
    {
        if (Horse == null) return;
        Horse horse = Horse;
        League league = Balance.Leagues[League];

        // Racing exhausted is a coin flip; sprinting is a risk every time (and the risk grows)
        bool diedExhausted = raceIsExhausted && Random.Shared.NextSingle() < Balance.AutoRaceDeathChance;
        bool diedSprinting = !diedExhausted && raceIsSprint && Random.Shared.NextSingle() < SprintRisk;
        if (raceIsSprint) SprintRaces++;
        if (diedExhausted || diedSprinting)
        {
            string cause = diedSprinting ? "collapsed while sprinting" : "collapsed racing exhausted";
            s.RecordDeath(horse, league.Name, cause);
            Exhausted = false;
            RiskAccepted = false;
            Sprint = false;
            SprintRaces = 0;
            Toast.Show($"{horse.Name} {cause} in the {league.Name} and died. So sad.", Toast.Bad);
            Horse = null;
            State = Phase.Break;
            News = $"{horse.Name} died on the track.";
            return;
        }

        LastPlace = Places[PlayerLane];
        LastPrize = league.Payouts[LastPlace - 1];
        if (LastPrize > 0) { s.Earn(LastPrize); s.RaceEarnings += LastPrize; }
        if (LastPlace == 1) s.RacesWon++;
        Earned += LastPrize - league.EntryFee;
        Races++;

        // Snack time: a stablehand brings hay (counts as a normal feed too if it was hungry)
        int cost = SnackCost;
        string result = LastPrize > 0 ? $"{Ordinal(LastPlace)}! +${LastPrize}" : $"{Ordinal(LastPlace)}, no prize";
        if (s.Stablehands.Count > 0 && s.Hay >= cost)
        {
            s.Hay -= cost;
            if (horse.IsHungry) horse.Feed();
            Exhausted = false;
            RiskAccepted = false;
            News = $"{result}  -{cost} hay";
        }
        else
        {
            Exhausted = true;
            News = $"{result}  NO SNACK!";
            if (!RiskAccepted)
            {
                State = Phase.WaitingForDecision;
                return;
            }
        }
        State = Phase.Break;
        Timer = 0;
    }

    public static string Ordinal(int n) => n switch { 1 => "1st", 2 => "2nd", 3 => "3rd", _ => $"{n}th" };
}
