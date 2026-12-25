namespace AirCombatSimulator.Configuration
{
    /// <summary>
    /// The settings in <c>defines.txt</c>, with Millennium Dawn's values as defaults. The property
    /// names are keys in saved files, so renaming one drops the value players saved under it.
    /// docs/mod-support.md lists the game define behind each.
    /// </summary>
    public class Defines
    {
        public double AirWingMaxSpeed { get; set; } = 4000;
        public double AirWingMaxStatsAgility { get; set; } = 999;
        public double CombatDamageStatMultiplier { get; set; } = 0.3;
        public double DefaultCarrierFactor { get; set; } = 0.1;
        public double BiggestAgilityFactorDiff { get; set; } = 6;
        public double BaseDamageMultuplier { get; set; } = 0.01;

        public double DetectChanceFromOccupation { get; set; } = 0.05;
        public double DetectChanceFromRadars { get; set; } = 0.85;
        public double DetectChanceFromAircrafts { get; set; } = 0.975;
        public int DetectChanceFromAircraftsEffectiveCount { get; set; } = 100;
        public double AgilityDamageReduction { get; set; } = 0.70;
        public double BetterSpeedDamageIncrease { get; set; } = 0.45;
        public double SpeedFactorDiff { get; set; } = 3.5;
        public double SpeedDamageBonusFactor { get; set; } = 0.025;
    }
}
