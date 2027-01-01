using AirCombatSimulator.Data;
using AirCombatSimulator.Mod;
using AirCombatSimulator.Models;
using AirCombatSimulator.Services;
using Newtonsoft.Json;

namespace AirCombatUI
{
    public partial class MainUIForm : Form
    {
        private readonly CombatService combatService;
        private readonly DataService dataService;
        private List<Plane> planes;
        // Designs deleted here since the last save.
        private readonly HashSet<string> removed = new(StringComparer.Ordinal);

        public MainUIForm() : this(new DataService())
        {
        }

        public MainUIForm(DataService dataService)
        {
            this.dataService = dataService;
            planes = ReadPlanes();
            combatService = new CombatService(dataService.GetDefines());
            InitializeComponent();
            RefreshDesigns();
            if (dataService.SettingsWarning.Length > 0) SetStatus(dataService.SettingsWarning, error: true);
        }

        private void RunComparison(object? sender, EventArgs e)
        {
            try
            {
                var a = wingA.ReadWing();
                var b = wingB.ReadWing();
                var configuration = new CombatConfiguration(a.Occupation, a.Radar, b.Occupation, b.Radar);
                int count = Validator.Count(sorties);
                var result = combatService.Simulate(a.Wing, b.Wing, configuration, count);
                wingA.ShowDamage(result.DamageToA);
                wingB.ShowDamage(result.DamageToB);
                var undetected = (result.DetectedByA, result.DetectedByB) switch
                {
                    (0, 0) => " Neither wing detects an enemy plane. Add planes, occupation or radar.",
                    (0, _) => " Wing A detects no enemy plane.",
                    (_, 0) => " Wing B detects no enemy plane.",
                    _ => ""
                };
                SetStatus($"Total damage over {count:N0} {(count == 1 ? "sortie" : "sorties")}.{undetected}");
            }
            catch (Exception ex) when (ex is FormatException or ArgumentException or InvalidOperationException or OverflowException)
            {
                SetStatus(ex.Message, error: true);
            }
        }

        private void ClearResults(object? sender, EventArgs e)
        {
            wingA.ShowDamage(null);
            wingB.ShowDamage(null);
            SetStatus("Press Enter to compare the two wings.");
        }

        private void SetStatus(string message, bool error = false)
        {
            status.ForeColor = error ? Color.Firebrick : Navy;
            status.Text = removed.Count > 0 ? $"{message}   /   Save designs to keep deletions." : message;
        }

        // Every save starts from what planes.txt holds by then, since another window may have changed it.
        private List<Plane> ReadPlanes()
        {
            var saved = dataService.GetPlanes();
            if (saved.Any(plane => plane == null || string.IsNullOrWhiteSpace(plane.Name)))
            {
                throw new InvalidDataException("Each design in planes.txt needs a name.");
            }
            saved.RemoveAll(plane => removed.Contains(plane.Name));
            return saved;
        }

        private void RefreshDesigns()
        {
            wingA.SetDesigns(planes);
            wingB.SetDesigns(planes);
        }

        private void SaveDesigns(object? sender, EventArgs e)
        {
            try
            {
                using var update = dataService.BeginPlaneUpdate();
                var updated = ReadPlanes();
                var named = 0;
                foreach (var editor in new[] { wingA, wingB })
                {
                    if (string.IsNullOrWhiteSpace(editor.DesignName)) continue;
                    var plane = editor.ReadPlane();
                    int index = updated.FindIndex(saved => saved.Name == plane.Name);
                    if (index < 0) updated.Add(plane);
                    else updated[index] = plane;
                    named++;
                }

                if (named == 2 && wingA.DesignName == wingB.DesignName)
                {
                    SetStatus("Use different names or leave one name blank to save only one design.", error: true);
                    return;
                }
                if (named == 0 && removed.Count == 0)
                {
                    SetStatus("Enter a name for at least one design before saving.", error: true);
                    return;
                }

                dataService.SavePlanes(updated);
                planes = updated;
                removed.Clear();
                RefreshDesigns();
                SetStatus("Designs saved. Load them from either wing.");
            }
            catch (Exception ex) when (ex is FormatException or IOException or UnauthorizedAccessException or JsonException
                or InvalidDataException or InvalidOperationException)
            {
                SetStatus($"Could not save designs. {ex.Message}", error: true);
            }
        }

        private void ChooseModToImport(object? sender, EventArgs e)
        {
            using var dialog = new FolderBrowserDialog
            {
                Description = "Choose the Millennium Dawn folder, the one that holds common and history.",
                UseDescriptionForTitle = true
            };
            if (dialog.ShowDialog(this) == DialogResult.OK) ImportPlanes(dialog.SelectedPath);
        }

        // Adds the mod's planes and designs that are not saved yet. A saved design keeps its stats,
        // so an import never overwrites an edit.
        public void ImportPlanes(string modFolder)
        {
            try
            {
                var import = ModPlaneImporter.Import(modFolder);
                using var update = dataService.BeginPlaneUpdate();
                var updated = ReadPlanes();
                var names = new HashSet<string>(updated.Select(plane => plane.Name), StringComparer.Ordinal);
                var added = import.Planes.Concat(import.Designs).Where(plane => names.Add(plane.Name)).ToList();
                updated.AddRange(added);
                dataService.SavePlanes(updated);
                planes = updated;
                removed.Clear();
                RefreshDesigns();
                int total = import.Planes.Count + import.Designs.Count + import.LeftOut.Count;
                var message = $"Added {added.Count} of {total} planes from the mod. Designer variants are estimates.";
                if (import.LeftOut.Count > 0)
                {
                    message += $" Left out {import.LeftOut.Count} with an estimated speed, agility or defense of zero or less: ";
                    message += string.Join(", ", import.LeftOut.Take(10)) + (import.LeftOut.Count > 10 ? ", …" : ".");
                }
                SetStatus(message);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException
                or InvalidDataException or InvalidOperationException)
            {
                SetStatus($"Could not import planes. {ex.Message}", error: true);
            }
        }

        private void DeleteDesigns(object? sender, EventArgs e)
        {
            string a = wingA.DesignName, b = wingB.DesignName;
            bool removeA = planes.Exists(plane => plane.Name == a);
            bool removeB = planes.Exists(plane => plane.Name == b);
            if (!removeA && !removeB)
            {
                SetStatus("Enter or load a saved design name to remove it.", error: true);
                return;
            }

            int count = planes.RemoveAll(plane => plane.Name == a || plane.Name == b);
            if (removeA)
            {
                removed.Add(a);
                wingA.ClearName();
            }
            if (removeB)
            {
                removed.Add(b);
                wingB.ClearName();
            }
            RefreshDesigns();
            SetStatus($"Removed {count} {(count == 1 ? "design" : "designs")} from the list.");
        }
    }
}
