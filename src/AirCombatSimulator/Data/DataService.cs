using AirCombatSimulator.Configuration;
using AirCombatSimulator.Models;
using Newtonsoft.Json;

namespace AirCombatSimulator.Data
{
    public class DataService
    {
        private readonly string definesPath;
        private readonly string planesPath;

        public DataService() : this(AppContext.BaseDirectory)
        {
        }

        public DataService(string appPath)
        {
            definesPath = Path.Combine(appPath, "defines.txt");
            planesPath = Path.Combine(appPath, "planes.txt");
        }

        public Defines GetDefines()
        {
            if (File.Exists(definesPath))
            {
                return Read<Defines>(definesPath);
            }

            var defines = new Defines
            {
                AirWingMaxSpeed = 4000,
                BiggestAgilityFactorDiff = 6,
                AirWingMaxStatsAgility = 999,
                DefaultCarrierFactor = 0.1,
                CombatDamageStatMultiplier = 0.3,
                AgilityDamageReduction = 0.70,
                BetterSpeedDamageIncrease = 0.45,
                BaseDamageMultuplier = 0.01,
                DetectChanceFromOccupation = 0.05,
                DetectChanceFromRadars = 0.85,
                DetectChanceFromAircrafts = 0.975,
                DetectChanceFromAircraftsEffectiveCount = 100,
                SpeedFactorDiff = 3.5,
                SpeedDamageBonusFactor = 0.025
            };

            File.WriteAllText(definesPath, JsonConvert.SerializeObject(defines));
            return defines;
        }

        public List<Plane> GetPlanes() => File.Exists(planesPath) ? Read<List<Plane>>(planesPath) : [];

        public void SavePlanes(List<Plane> planes)
        {
            File.WriteAllText(planesPath, JsonConvert.SerializeObject(planes));
        }

        private static T Read<T>(string path)
        {
            return JsonConvert.DeserializeObject<T>(File.ReadAllText(path))
                ?? throw new InvalidOperationException($"No data found in {path}.");
        }
    }
}
