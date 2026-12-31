using Newtonsoft.Json;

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

        /// <summary>Keys in the file that aren't settings, such as misspelled ones.</summary>
        [JsonExtensionData]
        internal Dictionary<string, object> UnknownKeys { get; } = [];

        // The key in saved files is misspelled, so the right spelling works too.
        [JsonProperty]
        private double BaseDamageMultiplier { set => BaseDamageMultuplier = value; }

        /// <summary>Names the settings whose value the formulas can't use. Empty if all are fine.</summary>
        public string DescribeInvalidValues()
        {
            (string Key, double Value, double Minimum)[] settings =
            [
                (nameof(AirWingMaxSpeed), AirWingMaxSpeed, 1),
                (nameof(CombatDamageStatMultiplier), CombatDamageStatMultiplier, 0),
                (nameof(BiggestAgilityFactorDiff), BiggestAgilityFactorDiff, 1),
                (nameof(BaseDamageMultuplier), BaseDamageMultuplier, 0),
                (nameof(DetectChanceFromOccupation), DetectChanceFromOccupation, 0),
                (nameof(DetectChanceFromRadars), DetectChanceFromRadars, 0),
                (nameof(DetectChanceFromAircrafts), DetectChanceFromAircrafts, 0),
                (nameof(DetectChanceFromAircraftsEffectiveCount), DetectChanceFromAircraftsEffectiveCount, 1),
                (nameof(AgilityDamageReduction), AgilityDamageReduction, 0),
                (nameof(BetterSpeedDamageIncrease), BetterSpeedDamageIncrease, 0),
                (nameof(SpeedFactorDiff), SpeedFactorDiff, 1),
                (nameof(SpeedDamageBonusFactor), SpeedDamageBonusFactor, 0)
            ];
            var invalid = settings.Where(setting => !double.IsFinite(setting.Value) || setting.Value < setting.Minimum);
            return string.Join(' ', invalid.Select(setting => $"{setting.Key} in defines.txt must be {setting.Minimum} or more."));
        }
    }
}
