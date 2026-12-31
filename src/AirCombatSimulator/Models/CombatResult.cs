namespace AirCombatSimulator.Models
{
    /// <summary>
    /// The damage each wing takes over all sorties, and how many enemy planes it detects in each of
    /// them. A wing that detects none deals no damage.
    /// </summary>
    public sealed record CombatResult(double DamageToA, double DamageToB, int DetectedByA, int DetectedByB);
}
