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
            Assert.Equivalent(defines, OpenService().GetDefines());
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

            Assert.ThrowsAny<JsonException>(() => OpenService().GetPlanes());
            Assert.Equal(truncated, File.ReadAllText(PlanesPath));
        }

        [Fact]
        public void TwoWindowsCannotUpdateTheSameFileAtOnce()
        {
            using (OpenService().BeginPlaneUpdate())
            {
                Assert.ThrowsAny<IOException>(() => OpenService().BeginPlaneUpdate());
            }

            using var next = OpenService().BeginPlaneUpdate();
            Assert.True(next.CanWrite);
        }

        public void Dispose()
        {
            File.Delete(DefinesPath);
            File.Delete(PlanesPath);
            directory.Delete();
        }
    }
}
