using System.Globalization;
using AirCombatSimulator.Models;

namespace AirCombatUI
{
    internal sealed class WingEditor : TableLayoutPanel
    {
        private readonly ComboBox designs = new() { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Field name = new() { PlaceholderText = "Optional" };
        private readonly Field count = new() { Text = "100" };
        private readonly Field attack = new() { Text = "10" };
        private readonly Field defense = new() { Text = "4" };
        private readonly Field speed = new() { Text = "500" };
        private readonly Field agility = new() { Text = "100" };
        private readonly Field occupation = new() { Text = "0" };
        private readonly Field radar = new() { Text = "0" };
        private readonly Label damage = new() { AutoSize = true, Text = "–" };
        private readonly ToolTip fullDamage = new();
        private IReadOnlyList<Plane> planes = [];

        internal string DesignName => name.Text;
        internal event EventHandler? InputsChanged;

        internal WingEditor(string side, Color accent)
        {
            SuspendLayout();
            Name = $"Wing{side}";
            AccessibleName = $"Wing {side}";
            BackColor = Color.White;
            Padding = new Padding(16);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Dock = DockStyle.Fill;
            ColumnCount = 2;
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            Controls.Add(new Label
            {
                Text = AccessibleName,
                AutoSize = true,
                ForeColor = accent,
                Font = new Font("Segoe UI", 15, FontStyle.Bold)
            }, 0, 0);
            designs.Name = "SavedDesigns";
            designs.AccessibleName = $"{AccessibleName} saved designs";
            designs.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            designs.SelectedIndexChanged += LoadDesign;
            designs.MouseWheel += ScrollWindow;
            Controls.Add(designs, 1, 0);

            AddField(0, 1, "Name", name);
            AddField(1, 1, "Planes", count);
            AddField(0, 3, "Attack", attack);
            AddField(1, 3, "Defense", defense);
            AddField(0, 5, "Speed", speed);
            AddField(1, 5, "Agility", agility);
            AddField(0, 7, "Occupation", occupation, " (0–1)");
            AddField(1, 7, "Radar", radar, " (0–1)");

            var result = new TableLayoutPanel
            {
                ColumnCount = 2,
                AutoSize = true,
                Dock = DockStyle.Fill,
                BackColor = accent,
                Padding = new Padding(10, 6, 10, 6),
                Margin = new Padding(3, 16, 3, 3)
            };
            result.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            result.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            result.Controls.Add(new Label
            {
                Text = "Damage taken",
                AutoSize = true,
                ForeColor = Color.White,
                Anchor = AnchorStyles.Left
            }, 0, 0);
            damage.Name = "Damage";
            damage.AccessibleName = $"Damage to {AccessibleName}";
            damage.Anchor = AnchorStyles.Right;
            damage.ForeColor = Color.White;
            damage.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            result.Controls.Add(damage, 1, 0);
            Controls.Add(result, 0, 9);
            SetColumnSpan(result, 2);
            Disposed += (_, _) => fullDamage.Dispose();
            ResumeLayout(true);
        }

        private void AddField(int column, int row, string label, TextBox field, string hint = "")
        {
            Controls.Add(new Label
            {
                Text = label + hint,
                AutoSize = true,
                Margin = new Padding(3, 10, 3, 0)
            }, column, row);
            field.Name = label;
            field.AccessibleName = $"{AccessibleName} {label}";
            field.Dock = DockStyle.Fill;
            field.TextChanged += (_, _) => InputsChanged?.Invoke(this, EventArgs.Empty);
            Controls.Add(field, column, row + 1);
        }

        internal void SetDesigns(IReadOnlyList<Plane> saved)
        {
            planes = saved;
            designs.BeginUpdate();
            designs.Items.Clear();
            designs.Items.Add(saved.Count == 0 ? "No saved designs" : "Load a design…");
            foreach (var plane in saved) designs.Items.Add(plane.Name);
            designs.SelectedIndex = 0;
            designs.Enabled = saved.Count > 0;
            designs.EndUpdate();
        }

        private void LoadDesign(object? sender, EventArgs e)
        {
            if (designs.SelectedIndex <= 0) return;
            var open = designs.DroppedDown;
            var plane = planes[designs.SelectedIndex - 1];
            name.Text = plane.Name;
            attack.Text = plane.Attack.ToString(CultureInfo.CurrentCulture);
            defense.Text = plane.Defense.ToString(CultureInfo.CurrentCulture);
            speed.Text = plane.Speed.ToString(CultureInfo.CurrentCulture);
            agility.Text = plane.Agility.ToString(CultureInfo.CurrentCulture);
            // Clearing the results lays out the window, and that closes a list you move through with the keys.
            if (open) designs.DroppedDown = true;
        }

        // The wheel over a closed list would load the next design over the stats typed here. It scrolls
        // the window instead.
        private void ScrollWindow(object? sender, MouseEventArgs e)
        {
            if (designs.DroppedDown || FindForm() is not Form form) return;
            form.AutoScrollPosition = new Point(-form.AutoScrollPosition.X, -form.AutoScrollPosition.Y - e.Delta);
            ((HandledMouseEventArgs)e).Handled = true;
        }

        internal Plane ReadPlane() => new(DesignName, Validator.Stat(attack, allowZero: true),
            Validator.Stat(defense), Validator.Stat(agility), Validator.Stat(speed));

        internal (AirWing Wing, double Occupation, double Radar) ReadWing() =>
            (new AirWing(ReadPlane(), Validator.Count(count)), Validator.Factor(occupation), Validator.Factor(radar));

        internal void ClearName() => name.Clear();

        // Four digits are enough to compare. The tooltip and the accessible name have the full number.
        internal void ShowDamage(double? value)
        {
            damage.Text = value?.ToString(value is >= 1000 and < 1e9 ? "N0" : "G4", CultureInfo.CurrentCulture) ?? "–";
            var full = value?.ToString("G10", CultureInfo.CurrentCulture);
            damage.AccessibleName = $"Damage to {AccessibleName}: {full ?? "–"}";
            fullDamage.SetToolTip(damage, full);
        }
    }
}
