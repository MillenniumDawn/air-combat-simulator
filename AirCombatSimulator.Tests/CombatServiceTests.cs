using AirCombatSimulator.Configuration;
using AirCombatSimulator.Models;
using AirCombatSimulator.Services;

namespace AirCombatSimulator.Tests
{
    public class CombatServiceTests
    {
        private static readonly CombatConfiguration NoSupport = new(0, 0, 0, 0);

        private static Defines TestDefines() => new()
        {
            AirWingMaxSpeed = 1000,
            CombatDamageStatMultiplier = 0.1,
            BaseDamageMultuplier = 2,
            BiggestAgilityFactorDiff = 3,
            AgilityDamageReduction = 0.5,
            BetterSpeedDamageIncrease = 0.5,
            SpeedFactorDiff = 2,
            SpeedDamageBonusFactor = 0.1,
            DetectChanceFromOccupation = 1,
            DetectChanceFromRadars = 1,
            DetectChanceFromAircrafts = 1,
            DetectChanceFromAircraftsEffectiveCount = 100,
        };

        private static AirWing Wing(int count, double agility = 100, double speed = 500) =>
            new(new Plane("Test", attack: 10, defense: 4, agility, speed), count);

        private static CombatResult SingleSortie(AirWing a, AirWing b, CombatConfiguration? configuration = null) =>
            Assert.Single(new CombatService(TestDefines()).Simulate(a, b, configuration ?? NoSupport, sorties: 1));

        [Fact]
        public void EqualWingsDealEqualDamage()
        {
            // 100 planes detect fully; 100 * 10 attack * 0.1 = 100 base, * 2 / 4 defense = 50.
            var result = SingleSortie(Wing(100), Wing(100));

            Assert.Equal(50, result.DamageToA, 9);
            Assert.Equal(50, result.DamageToB, 9);
        }

        [Fact]
        public void LowDetectionCapsAttackersAtThreeTimesDetectedTargets()
        {
            // 10 planes detect 10% of 10 enemies = 1, so at most 3 attack: 3 * 10 * 0.1 * 2 / 4.
            var result = SingleSortie(Wing(10), Wing(10));

            Assert.Equal(1.5, result.DamageToA, 9);
            Assert.Equal(1.5, result.DamageToB, 9);
        }

        [Fact]
        public void RadarRaisesDetectionOnlyForItsSide()
        {
            var result = SingleSortie(Wing(10), Wing(10), new CombatConfiguration(0, 1, 0, 0));

            Assert.Equal(5, result.DamageToB, 9);
            Assert.Equal(1.5, result.DamageToA, 9);
        }

        [Fact]
        public void LowerAgilityReducesDamageDealt()
        {
            // Penalty = 100 base * 0.5 * (100 - 50) / 50 = 50, so (100 - 50) * 2 / 4.
            var result = SingleSortie(Wing(100, agility: 50), Wing(100, agility: 100));

            Assert.Equal(25, result.DamageToB, 9);
            Assert.Equal(50, result.DamageToA, 9);
        }

        [Fact]
        public void AgilityPenaltyIsCappedByBiggestAgilityFactorDiff()
        {
            // Ratio 9 is capped at 3 - 1 = 2, so the penalty is the whole 100 base damage.
            var result = SingleSortie(Wing(100, agility: 10), Wing(100, agility: 100));

            Assert.Equal(0, result.DamageToB, 9);
        }

        [Fact]
        public void HigherSpeedAddsRelativeAndAbsoluteBonus()
        {
            // Relative 100 * 0.5 * 200 / 400 = 25, absolute 100 * 0.1 * 600 / 1000 = 6.
            var result = SingleSortie(Wing(100, speed: 600), Wing(100, speed: 400));

            Assert.Equal(65.5, result.DamageToB, 9);
            Assert.Equal(50, result.DamageToA, 9);
        }

        [Fact]
        public void SimulateReturnsOneResultPerSortie()
        {
            var results = new CombatService(TestDefines()).Simulate(Wing(100), Wing(100), NoSupport, sorties: 7);

            Assert.Equal(7, results.Count);
            Assert.All(results, r => Assert.Equal(50, r.DamageToB, 9));
        }
    }
}
