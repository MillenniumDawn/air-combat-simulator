using AirCombatSimulator.Configuration;
using AirCombatSimulator.Models;
using AirCombatSimulator.Services;
using Xunit.Abstractions;

namespace AirCombatSimulator.Tests
{
    public class CombatServiceTests(ITestOutputHelper output)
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

        [Fact]
        public void LargeWingCountsDoNotOverflowTheThreeTimesCap()
        {
            var result = SingleSortie(Wing(int.MaxValue), Wing(int.MaxValue));

            Assert.Equal(int.MaxValue * 0.5, result.DamageToA);
            Assert.Equal(int.MaxValue * 0.5, result.DamageToB);
        }

        [Fact]
        public void FiniteInputsThatOverflowOneSortieAreRejected()
        {
            var b = Wing(100);
            b.Plane.Attack = double.MaxValue;

            Assert.Throws<OverflowException>(() => SingleSortie(Wing(100), b));
        }

        [Fact]
        public void FiniteRowsCanOverflowWhenSummed()
        {
            var service = new CombatService(TestDefines());
            var a = Wing(100);
            a.Plane.Defense = 2e-306;
            var b = Wing(100);

            // Each row is 200 / 2e-306, but twice that exceeds double.MaxValue.
            var rows = service.Simulate(a, b, NoSupport, 2);
            Assert.All(rows, row => Assert.True(double.IsFinite(row.DamageToA)));
            Assert.Throws<OverflowException>(() => service.SimulateTotals(a, b, NoSupport, 2));
        }

        [Fact]
        public void AnEmptyWingIsRejectedEvenWithValidStats()
        {
            var empty = new AirWing { Plane = Wing(100).Plane };

            Assert.Throws<ArgumentOutOfRangeException>(() => SingleSortie(empty, Wing(100)));
        }

        [Theory]
        [InlineData(-1, 4, 100, 500)]
        [InlineData(10, 0, 100, 500)]
        [InlineData(10, 4, 0, 500)]
        [InlineData(10, 4, 100, -1)]
        [InlineData(double.NaN, 4, 100, 500)]
        [InlineData(10, double.PositiveInfinity, 100, 500)]
        public void InvalidStatsAreRejectedBeforeSimulating(double attack, double defense, double agility, double speed)
        {
            var wing = new AirWing(new Plane("Invalid", attack, defense, agility, speed), 100);
            var service = new CombatService(TestDefines());

            Assert.Throws<ArgumentOutOfRangeException>(() => service.Simulate(wing, Wing(100), NoSupport));
            Assert.Throws<ArgumentOutOfRangeException>(() => service.SimulateTotals(Wing(100), wing, NoSupport));
        }

        [Theory]
        [InlineData(-0.1, 1)]
        [InlineData(0, 1.1)]
        [InlineData(double.NaN, 0)]
        public void InvalidSupportFactorsAreRejected(double occupation, double radar)
        {
            var config = new CombatConfiguration(occupation, 0, 0, radar);
            Assert.Throws<ArgumentOutOfRangeException>(() => SingleSortie(Wing(10), Wing(10), config));
        }

        [Fact]
        public void InvalidSettingsDoNotSilentlyGiveFullDetection()
        {
            var defines = TestDefines();
            defines.DetectChanceFromAircraftsEffectiveCount = 0;
            var service = new CombatService(defines);

            Assert.Throws<InvalidOperationException>(() => service.SimulateTotals(Wing(10), Wing(10), NoSupport));
        }

        [Fact]
        public void ChangingOneResultDoesNotChangeAnotherSortie()
        {
            var results = new CombatService(TestDefines()).Simulate(Wing(100), Wing(100), NoSupport, 2);

            results[0].DamageToA = 0;

            Assert.Equal(50, results[1].DamageToA);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(1000)]
        public void TotalsMatchOrderedSumsForFractionalDamage(int sorties)
        {
            var service = new CombatService(TestDefines());
            var a = Wing(100, speed: 600);
            var b = Wing(75, speed: 400);
            a.Plane.Defense = 7;
            b.Plane.Defense = 11;

            var rows = service.Simulate(a, b, NoSupport, sorties);
            var totals = service.SimulateTotals(a, b, NoSupport, sorties);

            Assert.Equal(rows.Sum(row => row.DamageToA), totals.DamageToA);
            Assert.Equal(rows.Sum(row => row.DamageToB), totals.DamageToB);
        }

        [Fact]
        public void LargeComparisonKeepsBothTotals()
        {
            const int sorties = 100_000;
            var service = new CombatService(TestDefines());
            var a = Wing(100, speed: 600);
            var b = Wing(100, speed: 400);

            var start = GC.GetAllocatedBytesForCurrentThread();
            var rows = service.Simulate(a, b, NoSupport, sorties);
            var totalA = rows.Sum(row => row.DamageToA);
            var totalB = rows.Sum(row => row.DamageToB);
            var rowBytes = GC.GetAllocatedBytesForCurrentThread() - start;

            start = GC.GetAllocatedBytesForCurrentThread();
            var totals = service.SimulateTotals(a, b, NoSupport, sorties);
            var totalBytes = GC.GetAllocatedBytesForCurrentThread() - start;

            output.WriteLine($"{sorties} rows and sums: {rowBytes} bytes; totals: {totalBytes} bytes");
            Assert.Equal(50 * sorties, totalA);
            Assert.Equal(65.5 * sorties, totalB);
            Assert.Equal(totalA, totals.DamageToA);
            Assert.Equal(totalB, totals.DamageToB);
            Assert.True(totalBytes < sorties, "Totals should allocate less than one byte per sortie.");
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
