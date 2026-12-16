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
        public void UnequalWingsUseTheirOwnAttackAndTheOtherWingsDefense()
        {
            var a = new AirWing(new Plane("A", attack: 12, defense: 8, agility: 100, speed: 500), 10);
            var b = new AirWing(new Plane("B", attack: 20, defense: 4, agility: 100, speed: 500), 100);

            var result = SingleSortie(a, b);

            // Only 30 of B's 100 contribute, while all 10 of A's do.
            Assert.Equal(15, result.DamageToA, 9);
            Assert.Equal(6, result.DamageToB, 9);
        }

        [Theory]
        [InlineData(5, 0)]
        [InlineData(10, 1.5)]
        [InlineData(15, 3)]
        [InlineData(25, 3)]
        public void LowDetectionCapsAttackersAtThreeTimesDetectedTargets(int countB, double expectedDamage)
        {
            // Both sides round countB / 10 to even before the 3x cap. Each attacker deals 0.5.
            var result = SingleSortie(Wing(10), Wing(countB));

            Assert.Equal(expectedDamage, result.DamageToA, 9);
            Assert.Equal(expectedDamage, result.DamageToB, 9);
        }

        [Theory]
        [InlineData(1, 0, 1.5, 5)]
        [InlineData(0, 1, 5, 1.5)]
        public void RadarRaisesDetectionOnlyForItsSide(double radarA, double radarB, double damageToA, double damageToB)
        {
            var result = SingleSortie(Wing(10), Wing(10), new CombatConfiguration(0, radarA, 0, radarB));

            Assert.Equal(damageToA, result.DamageToA, 9);
            Assert.Equal(damageToB, result.DamageToB, 9);
        }

        [Fact]
        public void OccupationAndRadarUseSeparateWeightsOnEachSide()
        {
            var defines = TestDefines();
            defines.DetectChanceFromOccupation = 0.2;
            defines.DetectChanceFromRadars = 0.1;
            var configuration = new CombatConfiguration
            {
                DetectChanceFromLandA = 1,
                RadarCoverageA = 1,
                DetectChanceFromLandB = 0.25
            };

            var results = new CombatService(defines).Simulate(Wing(20), Wing(10), configuration, sorties: 1);
            var result = Assert.Single(results);

            // A: (0.2 + 0.2 + 0.1) * 10 = 5. B: (0.1 + 0.05) * 20 = 3.
            Assert.Equal(4.5, result.DamageToA, 9);
            Assert.Equal(7.5, result.DamageToB, 9);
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

        [Theory]
        [InlineData(600, 65.5)]
        [InlineData(800, 79)]
        [InlineData(900, 79.5)]
        public void HigherSpeedAddsRelativeAndAbsoluteBonus(double speedA, double damageToB)
        {
            // At 800 the relative bonus stops at 50, but the absolute bonus keeps growing.
            var result = SingleSortie(Wing(100, speed: speedA), Wing(100, speed: 400));

            Assert.Equal(damageToB, result.DamageToB, 9);
            Assert.Equal(50, result.DamageToA, 9);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(7)]
        public void SimulateReturnsOneResultPerSortie(int sorties)
        {
            var results = new CombatService(TestDefines()).Simulate(Wing(100), Wing(100), NoSupport, sorties);

            Assert.Equal(sorties, results.Count);
            Assert.All(results, result =>
            {
                Assert.Equal(50, result.DamageToA, 9);
                Assert.Equal(50, result.DamageToB, 9);
            });
        }
    }
}
