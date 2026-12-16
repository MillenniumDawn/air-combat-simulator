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

        public List<CombatResult> Simulate(AirWing a, AirWing b, CombatConfiguration configuration, int sorties = 100)
        {
            if (sorties <= 0) return [];

            var (damageToA, damageToB) = CalculateSortie(a, b, configuration);
            var results = new List<CombatResult>(sorties);
            for (int i = 0; i < sorties; i++)
            {
                results.Add(new CombatResult(damageToA, damageToB));
            }

            return results;
        }

        public CombatResult SimulateTotals(AirWing a, AirWing b, CombatConfiguration configuration, int sorties = 100)
        {
            if (sorties <= 0) return new CombatResult();

            var (damageToA, damageToB) = CalculateSortie(a, b, configuration);
            double totalA = 0, totalB = 0;
            // Preserve the rounding of the original sums, including for fractional damage.
            for (int i = 0; i < sorties; i++)
            {
                totalA += damageToA;
                totalB += damageToB;
            }

            CheckDamage(totalA, totalB);
            return new CombatResult(totalA, totalB);
        }

        private (double DamageToA, double DamageToB) CalculateSortie(AirWing a, AirWing b, CombatConfiguration configuration)
        {
            ValidateWing(a, configuration.DetectChanceFromLandA, configuration.RadarCoverageA);
            ValidateWing(b, configuration.DetectChanceFromLandB, configuration.RadarCoverageB);
            if (defines.DetectChanceFromAircraftsEffectiveCount <= 0 ||
                !double.IsFinite(defines.AirWingMaxSpeed) || defines.AirWingMaxSpeed <= 0)
            {
                throw new InvalidOperationException("Check AirWingMaxSpeed and DetectChanceFromAircraftsEffectiveCount in defines.txt. Both must be positive.");
            }

            var damageByA = CalculateDamageForWing(a, b, configuration.DetectChanceFromLandA, configuration.RadarCoverageA);
            var damageByB = CalculateDamageForWing(b, a, configuration.DetectChanceFromLandB, configuration.RadarCoverageB);
            CheckDamage(damageByA, damageByB);
            return (damageByB, damageByA);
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

        private static void CheckDamage(double a, double b)
        {
            if (!double.IsFinite(a) || !double.IsFinite(b))
            {
                throw new OverflowException("Damage is outside the numeric range. Check the inputs and defines.txt.");
            }
        }

        private double CalculateDamageForWing(AirWing a, AirWing b, double occupation, double radar)
        {
            var detection = CalculateDetection(a, occupation, radar);
            var detected = Convert.ToInt32(Math.Round(detection * b.Count));
            int attackers = (int)Math.Min(a.Count, 3L * detected);
            double newDamageByA = CalculateBaseDamage(a, attackers);
            double agilityPenaltyForA = 0;
            if (a.Plane.Agility < b.Plane.Agility)
            {
                agilityPenaltyForA = CalculateAgilityDisadvantageNew(a, b, newDamageByA);
            }

            double speedBonus = 0;
            if (a.Plane.Speed > b.Plane.Speed)
            {
                speedBonus = CalculateRelativeSpeedBonus(a, b, newDamageByA);
                speedBonus += CalculateAbsoluteSpeedBonus(a, newDamageByA);
            }

            return defines.BaseDamageMultuplier * (newDamageByA - agilityPenaltyForA + speedBonus) / b.Plane.Defense;
        }

        private double CalculateAbsoluteSpeedBonus(AirWing a, double newDamageByA)
        {
            return newDamageByA * defines.SpeedDamageBonusFactor * a.Plane.Speed / defines.AirWingMaxSpeed;
        }

        private double CalculateRelativeSpeedBonus(AirWing a, AirWing b, double newDamageByA)
        {
            return newDamageByA * defines.BetterSpeedDamageIncrease * Math.Min((a.Plane.Speed - b.Plane.Speed) / b.Plane.Speed, defines.SpeedFactorDiff - 1);
        }

        private double CalculateAgilityDisadvantageNew(AirWing a, AirWing b, double newDamageByA)
        {
            return newDamageByA * defines.AgilityDamageReduction * Math.Min((b.Plane.Agility - a.Plane.Agility) / a.Plane.Agility, defines.BiggestAgilityFactorDiff - 1);
        }

        private double CalculateBaseDamage(AirWing attacker, int numberOfPlanes)
        {
            return numberOfPlanes * attacker.Plane.Attack * defines.CombatDamageStatMultiplier;
        }

        private double CalculateDetection(AirWing wing, double occupation, double radar)
        {
            var step = defines.DetectChanceFromAircrafts / defines.DetectChanceFromAircraftsEffectiveCount;
            var detection = wing.Count * step;
            detection += occupation * defines.DetectChanceFromOccupation;
            detection += radar * defines.DetectChanceFromRadars;
            return Math.Clamp(detection, 0, 1);
        }
    }
}
