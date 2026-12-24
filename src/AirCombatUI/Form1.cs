using System.Diagnostics;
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
        private bool pendingRemoval;

        public MainUIForm() : this(new DataService())
        {
        }

        public MainUIForm(DataService dataService)
        {
            this.dataService = dataService;
            planes = dataService.GetPlanes();
            if (planes.Any(plane => plane == null || string.IsNullOrWhiteSpace(plane.Name)))
            {
                throw new InvalidDataException("Each design in planes.txt needs a name.");
            }
            combatService = new CombatService(dataService.GetDefines());
            InitializeComponent();
            RefreshDesigns();
        }

        private async void RunComparison(object? sender, EventArgs e)
        {
            try
            {
                var a = wingA.ReadWing();
                var b = wingB.ReadWing();
                var configuration = new CombatConfiguration(a.Occupation, a.Radar, b.Occupation, b.Radar);
                int count = Validator.Count(sorties);

                layout.Enabled = false;
                SetStatus("Comparing wings…");
                var start = Stopwatch.GetTimestamp();
                var result = await Task.Run(() => combatService.SimulateTotals(a.Wing, b.Wing, configuration, count));
                if (IsDisposed) return;

                var elapsed = Stopwatch.GetElapsedTime(start);
                wingA.ShowDamage(result.DamageToA);
                wingB.ShowDamage(result.DamageToB);
                SetStatus($"Total damage over {count:N0} {(count == 1 ? "sortie" : "sorties")}   /   {elapsed.TotalMilliseconds:N2} ms");
            }
            catch (Exception ex) when (ex is FormatException or ArgumentException or InvalidOperationException or OverflowException)
            {
                if (!IsDisposed) SetStatus(ex.Message, error: true);
            }
            finally
            {
                if (!IsDisposed) layout.Enabled = true;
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
            status.Text = pendingRemoval ? $"{message}   /   Save designs to keep deletions." : message;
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
                var updated = new List<Plane>(planes);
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
                if (named == 0 && !pendingRemoval)
                {
                    SetStatus("Enter a name for at least one design before saving.", error: true);
                    return;
                }

                dataService.SavePlanes(updated);
                planes = updated;
                pendingRemoval = false;
                RefreshDesigns();
                SetStatus("Designs saved. Load them from either wing.");
            }
            catch (Exception ex) when (ex is FormatException or IOException or UnauthorizedAccessException or JsonException)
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
                var updated = new List<Plane>(planes);
                var names = new HashSet<string>(planes.Select(plane => plane.Name), StringComparer.Ordinal);
                var added = import.Planes.Concat(import.Designs).Where(plane => names.Add(plane.Name)).ToList();
                updated.AddRange(added);
                dataService.SavePlanes(updated);
                planes = updated;
                pendingRemoval = false;
                RefreshDesigns();
                int total = import.Planes.Count + import.Designs.Count;
                SetStatus($"Added {added.Count} of {total} planes from the mod. Designer variants are estimates.");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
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

            var removed = planes.RemoveAll(plane => plane.Name == a || plane.Name == b);
            pendingRemoval = true;
            if (removeA) wingA.ClearName();
            if (removeB) wingB.ClearName();
            RefreshDesigns();
            SetStatus($"Removed {removed} {(removed == 1 ? "design" : "designs")} from the list.");
        }
    }
}
