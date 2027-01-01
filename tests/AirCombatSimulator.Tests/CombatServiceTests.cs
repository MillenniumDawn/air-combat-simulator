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
            new CombatService(TestDefines()).Simulate(a, b, configuration ?? NoSupport, sorties: 1);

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

        [Fact]
        public void TheResultCountsTheDetectedPlanes()
        {
            // A finds 10% of 5 planes, which rounds to none. B's radar shows it all 10.
            var result = SingleSortie(Wing(10), Wing(5), new CombatConfiguration(0, 0, 0, 1));

            Assert.Equal((0, 10), (result.DetectedByA, result.DetectedByB));
            Assert.Equal(0, result.DamageToB);
            Assert.Equal(2.5, result.DamageToA, 9);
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

        [Theory]
        [InlineData(100, 50)]
        [InlineData(200, 75)]
        [InlineData(1000, 75)]
        public void PlanesBeyondTheEffectiveCountDoNotRaiseDetection(int countA, double damageToB)
        {
            var defines = TestDefines();
            defines.DetectChanceFromAircrafts = 0.5;

            var result = new CombatService(defines).Simulate(Wing(countA), Wing(100), NoSupport, sorties: 1);

            // From 100 planes on, A detects half of B's 100. That lets up to 150 of its planes attack, each for 0.5.
            Assert.Equal(damageToB, result.DamageToB, 9);
        }

        [Fact]
        public void OccupationAndRadarUseSeparateWeightsOnEachSide()
        {
            var defines = TestDefines();
            defines.DetectChanceFromOccupation = 0.2;
            defines.DetectChanceFromRadars = 0.1;
            var configuration = new CombatConfiguration(1, 1, 0.25, 0);

            var result = new CombatService(defines).Simulate(Wing(20), Wing(10), configuration, sorties: 1);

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

        [Fact]
        public void AnAgilityPenaltyAboveTheDamageLeavesZeroDamage()
        {
            var defines = TestDefines();
            defines.AgilityDamageReduction = 0.75;

            var result = new CombatService(defines).Simulate(Wing(100, agility: 10), Wing(100, agility: 100), NoSupport, sorties: 1);

            // The penalty is 100 base * 0.75 * 2 = 150.
            Assert.Equal(0, result.DamageToB, 9);
            Assert.Equal(50, result.DamageToA, 9);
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
        public void AFiniteSortieCanOverflowOverSeveral()
        {
            var service = new CombatService(TestDefines());
            var a = Wing(100);
            a.Plane.Defense = 2e-306;
            var b = Wing(100);

            // One sortie is 200 / 2e-306, but twice that exceeds double.MaxValue.
            Assert.True(double.IsFinite(service.Simulate(a, b, NoSupport, 1).DamageToA));
            Assert.Throws<OverflowException>(() => service.Simulate(a, b, NoSupport, 2));
        }

        [Fact]
        public void AnEmptyWingIsRejectedEvenWithValidStats()
        {
            var empty = Wing(0);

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

            Assert.Throws<ArgumentOutOfRangeException>(() => service.Simulate(wing, Wing(100), NoSupport, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => service.Simulate(Wing(100), wing, NoSupport, 1));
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

            Assert.Throws<InvalidOperationException>(() => service.Simulate(Wing(10), Wing(10), NoSupport, 1));
        }

        [Theory]
        [InlineData(nameof(Defines.CombatDamageStatMultiplier), -1)]
        [InlineData(nameof(Defines.BiggestAgilityFactorDiff), 0.5)]
        [InlineData(nameof(Defines.SpeedFactorDiff), 0.5)]
        [InlineData(nameof(Defines.AirWingMaxSpeed), 0)]
        [InlineData(nameof(Defines.AirWingMaxSpeed), double.NaN)]
        [InlineData(nameof(Defines.AirWingMaxSpeed), double.PositiveInfinity)]
        public void ASettingTheFormulasCannotUseIsNamed(string key, double value)
        {
            var defines = TestDefines();
            typeof(Defines).GetProperty(key)!.SetValue(defines, value);

            var error = Assert.Throws<InvalidOperationException>(
                () => new CombatService(defines).Simulate(Wing(10), Wing(10), NoSupport, 1));

            Assert.StartsWith(key, error.Message);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(1000)]
        [InlineData(int.MaxValue)]
        public void TotalsAreOneSortieTimesTheirNumber(int sorties)
        {
            // Per sortie: B takes 65.5 from the faster A, and A takes 50.
            var result = new CombatService(TestDefines()).Simulate(Wing(100, speed: 600), Wing(100, speed: 400), NoSupport, sorties);

            Assert.Equal(50.0 * sorties, result.DamageToA);
            Assert.Equal(65.5 * sorties, result.DamageToB);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(0)]
        public void ASortieCountBelowOneIsRejected(int sorties)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new CombatService(TestDefines()).Simulate(Wing(100), Wing(100), NoSupport, sorties));
        }
    }
}
