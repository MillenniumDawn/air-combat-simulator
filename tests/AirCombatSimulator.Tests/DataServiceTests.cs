using AirCombatSimulator.Configuration;
using AirCombatSimulator.Data;
using AirCombatSimulator.Models;
using Newtonsoft.Json;

namespace AirCombatSimulator.Tests
{
    public sealed class DataServiceTests : IDisposable
    {
        private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory();
        private string DefinesPath => Path.Combine(directory.FullName, "defines.txt");
        private string PlanesPath => Path.Combine(directory.FullName, "planes.txt");

        private DataService OpenService() => new(directory.FullName);

        [Fact]
        public void FirstRunSavesMillenniumDawnDefaults()
        {
            var defines = OpenService().GetDefines();

            Assert.Equal(0.3, defines.CombatDamageStatMultiplier);
            Assert.Equal(3.5, defines.SpeedFactorDiff);
            Assert.Equal(6, defines.BiggestAgilityFactorDiff);
            Assert.Equal(0.70, defines.AgilityDamageReduction);
            Assert.Equal(0.45, defines.BetterSpeedDamageIncrease);
            Assert.Equal(100, defines.DetectChanceFromAircraftsEffectiveCount);
            Assert.True(File.Exists(DefinesPath));
            var service = OpenService();
            Assert.Equivalent(defines, service.GetDefines());
            Assert.Empty(service.SettingsWarning);
        }

        [Fact]
        public void ExistingDefinesKeepTheirFileAndTakeDefaultsForMissingKeys()
        {
            const string saved = """{ "DetectChanceFromAircraftsEffectiveCount": 3000 }""";
            File.WriteAllText(DefinesPath, saved);

            var defines = OpenService().GetDefines();

            Assert.Equal(3000, defines.DetectChanceFromAircraftsEffectiveCount);
            Assert.Equal(0.3, defines.CombatDamageStatMultiplier);
            Assert.Equal(saved, File.ReadAllText(DefinesPath));
        }

        [Fact]
        public void NullDefinesAreRejectedWithoutReplacingTheFile()
        {
            File.WriteAllText(DefinesPath, "null");

            Assert.Throws<InvalidOperationException>(() => OpenService().GetDefines());
            Assert.Equal("null", File.ReadAllText(DefinesPath));
        }

        [Fact]
        public void AFolderThatCannotBeWrittenGetsTheBuiltInSettings()
        {
            // Creating the file fails here for everyone, unlike in a folder without write access.
            var service = new DataService(Path.Combine(directory.FullName, "missing"));

            Assert.Equivalent(new Defines(), service.GetDefines());
            Assert.Contains("built-in settings", service.SettingsWarning);
        }

        [Fact]
        public void AFailedSettingsMoveKeepsTheDestinationAndCleansUp()
        {
            Directory.CreateDirectory(DefinesPath);
            var service = OpenService();
            try
            {
                Assert.Equivalent(new Defines(), service.GetDefines());
                Assert.Contains("built-in settings", service.SettingsWarning);
                Assert.Empty(directory.GetFiles());
            }
            finally
            {
                Directory.Delete(DefinesPath);
            }
            service.GetDefines();
            Assert.Empty(service.SettingsWarning);
        }

        [Fact]
        public void MistakesInTheSettingsAreNamed()
        {
            File.WriteAllText(DefinesPath, """
                { "AirWingMaxSpeeed": 800, "BaseDamageMultiplier": 0.02, "speedFactorDiff": 3, "AgilityDamageReduction": -1 }
                """);
            var service = OpenService();

            var defines = service.GetDefines();

            Assert.Equal("Unknown keys in defines.txt are ignored: AirWingMaxSpeeed. " +
                "AgilityDamageReduction in defines.txt must be 0 or more.", service.SettingsWarning);
            Assert.Equal(0.02, defines.BaseDamageMultuplier);
            Assert.Equal(3, defines.SpeedFactorDiff);
        }

        [Fact]
        public void MissingPlanesFileReturnsAnEmptyListWithoutCreatingTheFile()
        {
            Assert.Empty(OpenService().GetPlanes());
            Assert.False(File.Exists(PlanesPath));
        }

        [Fact]
        public void SavedPlanesReloadInOrderWithAllStats()
        {
            var first = new Plane("Zulu", 1.25, 2, 3, 4);
            var second = new Plane("Alpha", 5, 6.5, 7, 8);

            OpenService().SavePlanes([first, second]);

            Assert.True(File.Exists(PlanesPath));
            Assert.Collection(OpenService().GetPlanes(),
                plane => Assert.Equivalent(first, plane),
                plane => Assert.Equivalent(second, plane));
        }

        [Fact]
        public void SavingAnEmptyListRemovesTheLastSavedPlane()
        {
            File.WriteAllText(PlanesPath, """[{"Name":"Old"}]""");

            OpenService().SavePlanes([]);

            Assert.Empty(OpenService().GetPlanes());
        }

        [Fact]
        public void TruncatedPlaneDataIsNotTreatedAsAnEmptyList()
        {
            const string truncated = """[{"Name":"Alpha"}""";
            File.WriteAllText(PlanesPath, truncated);

            var error = Assert.ThrowsAny<JsonException>(() => OpenService().GetPlanes());
            Assert.Contains(PlanesPath, error.Message);
            Assert.Equal(truncated, File.ReadAllText(PlanesPath));
        }

        public void Dispose()
        {
            File.Delete(DefinesPath);
            File.Delete(PlanesPath);
            directory.Delete();
        }
    }
}
