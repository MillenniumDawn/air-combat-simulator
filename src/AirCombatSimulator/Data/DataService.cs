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

        // Writes a second file and swaps it in, so a full disk or a power cut can't cost the saved designs.
        public void SavePlanes(List<Plane> planes)
        {
            var temporary = planesPath + ".tmp";
            // Never truncate a temporary file another save owns, or one left by a crash.
            if (File.Exists(temporary)) temporary += "." + Path.GetRandomFileName();
            var toDisk = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Options = FileOptions.WriteThrough };
            bool created = false;
            try
            {
                using (var writer = new StreamWriter(temporary, toDisk))
                {
                    created = true;
                    writer.Write(JsonConvert.SerializeObject(planes));
                }
                File.Move(temporary, planesPath, overwrite: true);
                created = false;
            }
            catch (UnauthorizedAccessException ex)
            {
                // The error from the swap doesn't name the file.
                throw new UnauthorizedAccessException($"Check that {planesPath} can be written and isn't open in another program.", ex);
            }
            finally
            {
                if (created) File.Delete(temporary);
            }
        }

        private static T Read<T>(string path)
        {
            return JsonConvert.DeserializeObject<T>(File.ReadAllText(path))
                ?? throw new InvalidOperationException($"No data found in {path}.");
        }
    }
}
