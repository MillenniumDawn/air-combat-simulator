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

        /// <summary>What the player should know about the settings that were read. Empty if all is fine.</summary>
        public string SettingsWarning { get; private set; } = "";

        public Defines GetDefines()
        {
            if (File.Exists(definesPath))
            {
                var saved = Read<Defines>(definesPath);
                SettingsWarning = saved.DescribeInvalidValues();
                if (saved.UnknownKeys.Count > 0)
                {
                    SettingsWarning = $"Unknown keys in defines.txt are ignored: {string.Join(", ", saved.UnknownKeys.Keys)}. {SettingsWarning}";
                }
                return saved;
            }

            SettingsWarning = "";
            var defines = new Defines();
            var temporary = definesPath + "." + Path.GetRandomFileName();
            try
            {
                // Only publish a complete file. Never replace settings created by another window.
                try
                {
                    File.WriteAllText(temporary, JsonConvert.SerializeObject(defines));
                    File.Move(temporary, definesPath);
                }
                finally
                {
                    File.Delete(temporary);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                SettingsWarning = $"The built-in settings are used, because defines.txt can't be created. {ex.Message}";
            }
            return defines;
        }

        public List<Plane> GetPlanes() => File.Exists(planesPath) ? Read<List<Plane>>(planesPath) : [];

        public void SavePlanes(List<Plane> planes)
        {
            File.WriteAllText(planesPath, JsonConvert.SerializeObject(planes));
        }

        private static T Read<T>(string path)
        {
            try
            {
                return JsonConvert.DeserializeObject<T>(File.ReadAllText(path))
                    ?? throw new InvalidOperationException($"No data found in {path}.");
            }
            catch (JsonException ex)
            {
                throw new JsonException($"Could not read {path}. {ex.Message}", ex);
            }
        }
    }
}
