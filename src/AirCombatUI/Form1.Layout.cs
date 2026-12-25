namespace AirCombatUI
{
    public partial class MainUIForm
    {
        private static readonly Color Navy = Color.FromArgb(22, 39, 63);
        private static readonly Color Blue = Color.FromArgb(28, 82, 174);
        private static readonly Color Teal = Color.FromArgb(0, 107, 99);
        private readonly TableLayoutPanel layout = new()
        {
            ColumnCount = 2,
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };
        private readonly WingEditor wingA = new("A", Blue) { Margin = new Padding(20, 18, 8, 16) };
        private readonly WingEditor wingB = new("B", Teal) { Margin = new Padding(8, 18, 20, 16) };
        private readonly TextBox sorties = new() { Name = "Sorties", AccessibleName = "Sorties", Text = "1", Width = 105 };
        private readonly Button run = CreateButton("Run", "&Run comparison", Blue);
        private readonly Label status = new()
        {
            Name = "Status",
            AutoSize = true,
            UseMnemonic = false,
            Dock = DockStyle.Fill,
            Margin = new Padding(24, 10, 24, 16),
            Text = "Press Enter to compare the two wings."
        };

        private void InitializeComponent()
        {
            SuspendLayout();
            Text = "Air Combat Simulator";
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScroll = true;
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(820, 440);
            ClientSize = new Size(920, 575);
            BackColor = Color.FromArgb(237, 242, 248);
            ForeColor = Navy;
            Font = new Font("Segoe UI", 10);

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            // Add the editors before About so Enter runs the comparison on startup.
            layout.Controls.Add(wingA, 0, 1);
            layout.Controls.Add(wingB, 1, 1);
            var actions = CreateActions();
            layout.Controls.Add(actions, 0, 2);
            layout.SetColumnSpan(actions, 2);
            var header = CreateHeader();
            layout.Controls.Add(header, 0, 0);
            layout.SetColumnSpan(header, 2);
            layout.Controls.Add(status, 0, 3);
            layout.SetColumnSpan(status, 2);
            Controls.Add(layout);

            wingA.InputsChanged += ClearResults;
            wingB.InputsChanged += ClearResults;
            sorties.TextChanged += ClearResults;
            run.Click += RunComparison;
            AcceptButton = run;
            ResumeLayout(true);
        }

        private TableLayoutPanel CreateHeader()
        {
            var header = new TableLayoutPanel
            {
                ColumnCount = 2,
                BackColor = Navy,
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                AutoSize = true,
                Padding = new Padding(20, 10, 20, 12)
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.Controls.Add(new Label
            {
                AutoSize = true,
                Text = Text,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 17, FontStyle.Bold)
            }, 0, 0);
            header.Controls.Add(new Label
            {
                AutoSize = true,
                Text = "Hearts of Iron IV   /   Millennium Dawn",
                ForeColor = Color.LightSteelBlue
            }, 0, 1);
            var about = CreateButton("About", "&About", Navy);
            about.Click += (_, _) => MessageBox.Show(this,
                $"Hearts of Iron IV air combat simulator\nVersion {Application.ProductVersion}\nMade by crocomoth, 2023",
                "About", MessageBoxButtons.OK, MessageBoxIcon.Information);
            header.Controls.Add(about, 1, 0);
            header.SetRowSpan(about, 2);
            return header;
        }

        private TableLayoutPanel CreateActions()
        {
            var actions = new TableLayoutPanel
            {
                ColumnCount = 6,
                AutoSize = true,
                Dock = DockStyle.Fill,
                Margin = new Padding(17, 0, 17, 0)
            };
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var save = CreateButton("Save", "&Save designs", Color.White);
            var delete = CreateButton("Delete", "&Delete designs", Color.White);
            var import = CreateButton("Import", "&Import from mod…", Color.White);
            save.Click += SaveDesigns;
            delete.Click += DeleteDesigns;
            import.Click += ChooseModToImport;
            actions.Controls.Add(new Label { Text = "Sorties", AutoSize = true, Anchor = AnchorStyles.Left }, 3, 0);
            sorties.Anchor = AnchorStyles.Left;
            sorties.Margin = new Padding(3, 3, 12, 3);
            actions.Controls.Add(sorties, 4, 0);
            actions.Controls.Add(run, 5, 0);
            actions.Controls.Add(save, 0, 0);
            actions.Controls.Add(delete, 1, 0);
            actions.Controls.Add(import, 2, 0);
            return actions;
        }

        private static Button CreateButton(string name, string text, Color background)
        {
            var button = new Button
            {
                Name = name,
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlatStyle = FlatStyle.Flat,
                Padding = new Padding(12, 5, 12, 5),
                BackColor = background,
                ForeColor = background == Color.White ? Navy : Color.White,
                Anchor = AnchorStyles.Left
            };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }
    }
}
