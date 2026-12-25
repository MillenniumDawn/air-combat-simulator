namespace AirCombatSimulator.Models
{
    /// <summary>The damage each wing takes over all sorties.</summary>
    public sealed record CombatResult(double DamageToA, double DamageToB);
}
