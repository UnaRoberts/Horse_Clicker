namespace HorseClicker;

/// <summary>
/// (GDD 5.3) Stablehands are the automation: they gather hay and feed hungry horses for you.
/// The more stablehands you have, the more horses get fed. Their Tier (shared by all of them)
/// makes them faster.
/// </summary>
public class StableHand
{
    public float WorkTimer;    // seconds until they can feed another horse
    public float BusyAnim;     // > 0 while they are "throwing hay" (for the little animation)

    public StableHand()
    {
        WorkTimer = Random.Shared.NextSingle(); // so they don't all move in lockstep
    }
}
