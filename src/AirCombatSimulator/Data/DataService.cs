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
