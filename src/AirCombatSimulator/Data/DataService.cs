using AirCombatSimulator.Configuration;
using AirCombatSimulator.Models;
using Newtonsoft.Json;

namespace AirCombatSimulator.Data
{
    public class DataService
    {
        private readonly string definesPath;
        private readonly string planesPath;

        // Hold this across the whole read, edit and save so two windows cannot both
        // start with the same old list. A busy file reports an IO error to the caller.
        public FileStream BeginPlaneUpdate() =>
            new(planesPath + ".lock", FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);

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

            var defines = new Defines();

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
