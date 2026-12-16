using AirCombatSimulator.Data;

namespace AirCombatSimulator.Tests
{
    public class DataServiceTests : IDisposable
    {
        private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory();
        private string DefinesPath => Path.Combine(directory.FullName, "defines.txt");

        [Fact]
        public void FirstRunSavesMillenniumDawnDefaults()
        {
            var service = new DataService(directory.FullName);
            var defines = service.GetDefines();

            Assert.Equal(6, defines.BiggestAgilityFactorDiff);
            Assert.Equal(0.70, defines.AgilityDamageReduction);
            Assert.Equal(0.45, defines.BetterSpeedDamageIncrease);
            Assert.Equal(100, defines.DetectChanceFromAircraftsEffectiveCount);
            Assert.True(File.Exists(DefinesPath));
            Assert.Equivalent(defines, new DataService(directory.FullName).GetDefines());
        }

        [Fact]
        public void ExistingDefinesAreLoadedWithoutRewritingTheFile()
        {
            const string saved = """{ "DetectChanceFromAircraftsEffectiveCount": 3000 }""";
            File.WriteAllText(DefinesPath, saved);

            var defines = new DataService(directory.FullName).GetDefines();

            Assert.Equal(3000, defines.DetectChanceFromAircraftsEffectiveCount);
            Assert.Equal(saved, File.ReadAllText(DefinesPath));
        }

        public void Dispose()
        {
            File.Delete(DefinesPath);
            directory.Delete();
        }
    }
}
