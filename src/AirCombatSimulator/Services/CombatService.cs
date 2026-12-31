using AirCombatSimulator.Configuration;
using AirCombatSimulator.Models;

namespace AirCombatSimulator.Services
{
    public class CombatService
    {
        private readonly Defines defines;

        public CombatService(Defines defines)
        {
            this.defines = defines;
        }

        /// <summary>
        /// The damage each wing takes over all sorties. Every sortie starts with the same planes, so
        /// the total is one sortie's damage times their number.
        /// </summary>
        public CombatResult Simulate(AirWing a, AirWing b, CombatConfiguration configuration, int sorties)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sorties);
            ValidateWing(a, configuration.DetectChanceFromLandA, configuration.RadarCoverageA);
            ValidateWing(b, configuration.DetectChanceFromLandB, configuration.RadarCoverageB);
            if (defines.DescribeInvalidValues() is { Length: > 0 } invalid) throw new InvalidOperationException(invalid);

            int detectedByA = CountDetected(a, b, configuration.DetectChanceFromLandA, configuration.RadarCoverageA);
            int detectedByB = CountDetected(b, a, configuration.DetectChanceFromLandB, configuration.RadarCoverageB);
            var damageByA = CalculateDamageForWing(a, b, detectedByA);
            var damageByB = CalculateDamageForWing(b, a, detectedByB);
            var result = new CombatResult(damageByB * sorties, damageByA * sorties, detectedByA, detectedByB);
            if (!double.IsFinite(result.DamageToA) || !double.IsFinite(result.DamageToB))
            {
                throw new OverflowException("Damage is outside the numeric range. Check the inputs and defines.txt.");
            }
            return result;
        }

        private static void ValidateWing(AirWing wing, double occupation, double radar)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(wing.Count);
            var plane = wing.Plane;
            if (!double.IsFinite(plane.Attack) || plane.Attack < 0 ||
                !double.IsFinite(plane.Defense) || plane.Defense <= 0 ||
                !double.IsFinite(plane.Agility) || plane.Agility <= 0 ||
                !double.IsFinite(plane.Speed) || plane.Speed <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(wing), "Plane stats must be finite and positive. Attack can be zero.");
            }

            if (occupation is not (>= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(occupation));
            if (radar is not (>= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(radar));
        }

        // Whole planes, as in the game, so a small wing can detect none.
        private int CountDetected(AirWing a, AirWing b, double occupation, double radar) =>
            Convert.ToInt32(Math.Round(CalculateDetection(a, occupation, radar) * b.Count));

        private double CalculateDamageForWing(AirWing a, AirWing b, int detected)
        {
            // The game's COMBAT_MULTIPLANE_CAP: up to three attackers per detected enemy plane.
            int attackers = (int)Math.Min(a.Count, 3L * detected);
            double baseDamage = CalculateBaseDamage(a, attackers);
            double agilityPenalty = 0;
            if (a.Plane.Agility < b.Plane.Agility)
            {
                agilityPenalty = CalculateAgilityPenalty(a, b, baseDamage);
            }

            double speedBonus = 0;
            if (a.Plane.Speed > b.Plane.Speed)
            {
                speedBonus = CalculateRelativeSpeedBonus(a, b, baseDamage);
                speedBonus += CalculateAbsoluteSpeedBonus(a, baseDamage);
            }

            // A large agility gap can cost more than the whole damage. The game never goes below zero.
            return Math.Max(0, defines.BaseDamageMultuplier * (baseDamage - agilityPenalty + speedBonus) / b.Plane.Defense);
        }

        private double CalculateAbsoluteSpeedBonus(AirWing a, double baseDamage)
        {
            return baseDamage * defines.SpeedDamageBonusFactor * a.Plane.Speed / defines.AirWingMaxSpeed;
        }

        private double CalculateRelativeSpeedBonus(AirWing a, AirWing b, double baseDamage)
        {
            return baseDamage * defines.BetterSpeedDamageIncrease * Math.Min((a.Plane.Speed - b.Plane.Speed) / b.Plane.Speed, defines.SpeedFactorDiff - 1);
        }

        private double CalculateAgilityPenalty(AirWing a, AirWing b, double baseDamage)
        {
            return baseDamage * defines.AgilityDamageReduction * Math.Min((b.Plane.Agility - a.Plane.Agility) / a.Plane.Agility, defines.BiggestAgilityFactorDiff - 1);
        }

        private double CalculateBaseDamage(AirWing attacker, int numberOfPlanes)
        {
            return numberOfPlanes * attacker.Plane.Attack * defines.CombatDamageStatMultiplier;
        }

        private double CalculateDetection(AirWing wing, double occupation, double radar)
        {
            var step = defines.DetectChanceFromAircrafts / defines.DetectChanceFromAircraftsEffectiveCount;
            // More planes than the effective count add nothing.
            var detection = Math.Min(wing.Count, defines.DetectChanceFromAircraftsEffectiveCount) * step;
            detection += occupation * defines.DetectChanceFromOccupation;
            detection += radar * defines.DetectChanceFromRadars;
            return Math.Clamp(detection, 0, 1);
        }
    }
}
