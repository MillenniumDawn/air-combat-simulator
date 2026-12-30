namespace AirCombatSimulator.Models
{
    /// <summary>
    /// Occupation and radar support for each wing, as fractions from 0 to 1. They add to that
    /// wing's chance to detect enemy planes.
    /// </summary>
    public sealed record CombatConfiguration(
        double DetectChanceFromLandA, double RadarCoverageA, double DetectChanceFromLandB, double RadarCoverageB);
}
