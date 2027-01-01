#if WINDOWS
using System.Globalization;
using System.Runtime.InteropServices;
using AirCombatSimulator.Data;
using AirCombatSimulator.Models;
using AirCombatUI;

namespace AirCombatSimulator.Tests
{
    public sealed class MainUIFormTests : IDisposable
    {
        private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory();

        [DllImport("user32.dll", EntryPoint = "SendMessageW")]
        private static extern nint SendMessage(nint window, int message, nint wParam, nint lParam);

        [Fact]
        public async Task TheWheelOverAListScrollsTheWindowInsteadOfLoadingADesign()
        {
            await RunForm((form, _) =>
            {
                var a = Find<Control>(form, "WingA");
                var designs = Find<ComboBox>(a, "SavedDesigns");
                var attack = Find<TextBox>(a, "Attack");
                Find<TextBox>(a, "Name").Text = "Saved";
                Find<Button>(form, "Save").PerformClick();
                attack.Text = "99";
                form.Size = form.MinimumSize;

                const int wheelMessage = 0x020A;
                SendMessage(designs.Handle, wheelMessage, -120 << 16, 0);

                Assert.Equal(0, designs.SelectedIndex);
                Assert.Equal("99", attack.Text);
                Assert.True(form.AutoScrollPosition.Y < 0);
                return Task.CompletedTask;
            });
        }

        [Fact]
        public async Task CompareWingsAndCorrectInvalidInput()
        {
            await RunForm((form, _) =>
            {
                var a = Find<Control>(form, "WingA");
                var b = Find<Control>(form, "WingB");
                var run = Find<Button>(form, "Run");
                Assert.Same(run, form.AcceptButton);
                Assert.Same(Find<TextBox>(a, "Name"), form.ActiveControl);
                form.Size = form.MinimumSize;
                Assert.True(a.Width > 0 && a.Right <= b.Left);
                Assert.True(run.Width > 0 && run.Right <= run.Parent!.ClientSize.Width);
                var import = Find<Button>(form, "Import");
                var actions = Assert.IsType<TableLayoutPanel>(import.Parent);
                Assert.InRange(import.PreferredSize.Width + import.Margin.Horizontal, 1,
                    actions.GetColumnWidths()[actions.GetColumn(import)]);
                var damageA = Find<Label>(a, "Damage");
                var damageB = Find<Label>(b, "Damage");
                var status = Find<Label>(form, "Status");
                var defense = Find<TextBox>(a, "Defense");
                defense.Text = "0";
                run.PerformClick();
                Assert.Contains("Wing A Defense", status.Text);
                Assert.True(defense.Focused);

                defense.Text = "8";
                Find<TextBox>(form, "Sorties").Text = "2";
                run.PerformClick();

                // Each sortie: 100 planes * 10 attack * 0.3 * 0.01 = 3, divided by 8 and 4 defense.
                Assert.Equal(0.75, double.Parse(damageA.Text, CultureInfo.CurrentCulture));
                Assert.Equal(1.5, double.Parse(damageB.Text, CultureInfo.CurrentCulture));

                defense.Text = "7";
                run.PerformClick();
                Assert.Equal(0.8571, double.Parse(damageA.Text, CultureInfo.CurrentCulture));
                Assert.EndsWith("8571428571", damageA.AccessibleName);
                Find<TextBox>(form, "Sorties").Text = "2000000";
                run.PerformClick();
                Assert.Equal(857143.ToString("N0", CultureInfo.CurrentCulture), damageA.Text);

                Find<TextBox>(b, "Radar").Text = "NaN";
                run.PerformClick();
                Assert.Contains("Wing B Radar", status.Text);
                Assert.Equal("–", damageA.Text);
                Assert.Equal("–", damageB.Text);

                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
                Find<TextBox>(b, "Radar").Text = "0.5";
                run.PerformClick();
                Assert.Equal("Wing B Radar: enter a number like 0,5.", status.Text);
                return Task.CompletedTask;
            });
        }

        [Fact]
        public async Task TheStatusNamesAWingThatDetectsNobody()
        {
            await RunForm((form, _) =>
            {
                var a = Find<Control>(form, "WingA");
                var b = Find<Control>(form, "WingB");
                var run = Find<Button>(form, "Run");
                var status = Find<Label>(form, "Status");
                Find<TextBox>(a, "Planes").Text = "7";
                Find<TextBox>(b, "Planes").Text = "7";
                run.PerformClick();
                Assert.Contains("Neither wing detects", status.Text);

                Find<TextBox>(b, "Radar").Text = "1";
                run.PerformClick();
                Assert.Contains("Wing A detects no enemy plane", status.Text);
                Assert.Equal("0", Find<Label>(b, "Damage").Text);

                Find<TextBox>(a, "Planes").Text = "8";
                run.PerformClick();
                Assert.DoesNotContain("detects", status.Text);
                return Task.CompletedTask;
            });
        }

        [Fact]
        public async Task SavedDesignsAreSharedAndInvalidEditsDoNotOverwriteThem()
        {
            await RunForm((form, data) =>
            {
                var a = Find<Control>(form, "WingA");
                var b = Find<Control>(form, "WingB");
                var save = Find<Button>(form, "Save");
                var nameA = Find<TextBox>(a, "Name");
                var nameB = Find<TextBox>(b, "Name");
                nameA.Text = "Example";
                Find<TextBox>(a, "Speed").Text = "600";
                save.PerformClick();
                Assert.Equal(600, Assert.Single(data.GetPlanes()).Speed);

                using (File.OpenRead(Path.Combine(directory.FullName, "planes.txt")))
                {
                    save.PerformClick();
                    Assert.Contains("planes.txt can be written", Find<Label>(form, "Status").Text);
                }

                var countB = Find<TextBox>(b, "Planes");
                countB.Text = "75";
                Find<ComboBox>(b, "SavedDesigns").SelectedIndex = 1;
                Assert.Equal("Example", nameB.Text);
                Assert.Equal("600", Find<TextBox>(b, "Speed").Text);
                Assert.Equal("75", countB.Text);
                save.PerformClick();
                Assert.Contains("different names", Find<Label>(form, "Status").Text);

                nameB.Text = "Draft";
                Find<TextBox>(b, "Speed").Text = "invalid";
                Find<TextBox>(a, "Speed").Text = "800";
                save.PerformClick();
                Assert.Equal(600, Assert.Single(data.GetPlanes()).Speed);
                Assert.Contains("Wing B Speed", Find<Label>(form, "Status").Text);

                Find<Button>(form, "Delete").PerformClick();
                Assert.Empty(nameA.Text);
                Assert.Equal("Draft", nameB.Text);
                Assert.Single(data.GetPlanes());
                nameB.Clear();
                save.PerformClick();
                Assert.Empty(data.GetPlanes());
                return Task.CompletedTask;
            });
        }

        [Fact]
        public async Task ASaveKeepsWhatAnotherWindowSaved()
        {
            await RunForm((form, data) =>
            {
                var name = Find<TextBox>(Find<Control>(form, "WingA"), "Name");
                var save = Find<Button>(form, "Save");
                void SaveInAnotherWindow(string design) =>
                    data.SavePlanes([.. data.GetPlanes(), new Plane(design, 1, 2, 3, 4)]);
                string[] Saved() => [.. data.GetPlanes().Select(plane => plane.Name)];

                name.Text = "First";
                save.PerformClick();
                SaveInAnotherWindow("Second");
                name.Text = "Third";
                save.PerformClick();
                Assert.Equal(["First", "Second", "Third"], Saved());

                Find<Button>(form, "Delete").PerformClick();
                SaveInAnotherWindow("Fourth");
                save.PerformClick();
                Assert.Equal(["First", "Second", "Fourth"], Saved());

                var emptyMod = Directory.CreateTempSubdirectory();
                Directory.CreateDirectory(Path.Combine(emptyMod.FullName, "common", "units", "equipment"));
                SaveInAnotherWindow("Fifth");
                form.ImportPlanes(emptyMod.FullName);
                emptyMod.Delete(recursive: true);
                Assert.Equal(["First", "Second", "Fourth", "Fifth"], Saved());
                return Task.CompletedTask;
            });
        }

        [Theory]
        [InlineData("null")]
        [InlineData("[null]")]
        [InlineData("[{")]
        public async Task ASaveLeavesAFileSomebodyBrokeAlone(string broken)
        {
            await RunForm((form, _) =>
            {
                var path = Path.Combine(directory.FullName, "planes.txt");
                File.WriteAllText(path, broken);
                Find<TextBox>(Find<Control>(form, "WingA"), "Name").Text = "New";
                Find<Button>(form, "Save").PerformClick();
                Assert.Contains("Could not save", Find<Label>(form, "Status").Text);
                Assert.Equal(broken, File.ReadAllText(path));
                return Task.CompletedTask;
            });
        }

        [Fact]
        public async Task ImportAddsModPlanesWithoutOverwritingSavedDesigns()
        {
            var mod = Directory.CreateTempSubdirectory();
            try
            {
                var equipment = Path.Combine(mod.FullName, "common", "units", "equipment");
                Directory.CreateDirectory(equipment);
                File.WriteAllText(Path.Combine(equipment, "planes.txt"), """
                    equipments = {
                        jet = { interface_category = interface_category_air maximum_speed = 900 air_agility = 40 air_attack = 20 air_defence = 50 }
                        Example = { interface_category = interface_category_air maximum_speed = 1 air_agility = 1 air_attack = 1 air_defence = 1 }
                        balloon = { interface_category = interface_category_air maximum_speed = 1 air_defence = 1 }
                    }
                    """);
                var countries = Directory.CreateDirectory(Path.Combine(mod.FullName, "history", "countries"));
                File.WriteAllLines(Path.Combine(countries.FullName, "TST.txt"), Enumerable.Range(1, 11).Select(i =>
                    $"create_equipment_variant = {{ name = \"Balloon {i:00}\" type = balloon modules = {{ }} }}"));
                File.WriteAllText(Path.Combine(directory.FullName, "planes.txt.lock"), "");
                await RunForm((form, data) =>
                {
                    var a = Find<Control>(form, "WingA");
                    Find<TextBox>(a, "Name").Text = "Example";
                    Find<TextBox>(a, "Speed").Text = "600";
                    Find<Button>(form, "Save").PerformClick();

                    form.ImportPlanes(mod.FullName);

                    var saved = data.GetPlanes();
                    Assert.Equal(["Example", "jet"], saved.Select(plane => plane.Name));
                    Assert.Equal(600, saved[0].Speed);
                    Assert.Equal(900, saved[1].Speed);
                    var status = Find<Label>(form, "Status").Text;
                    Assert.Contains("Added 1 of 13", status);
                    Assert.EndsWith("Balloon 09, Balloon 10, …", status);

                    // The import saves the list, so no deletion is left to save.
                    Find<Button>(form, "Delete").PerformClick();
                    form.ImportPlanes(mod.FullName);
                    Assert.Equal(["jet", "Example"], data.GetPlanes().Select(plane => plane.Name));
                    Assert.DoesNotContain("keep deletions", Find<Label>(form, "Status").Text);

                    form.ImportPlanes(Path.Combine(mod.FullName, "missing"));
                    Assert.Contains("Could not import", Find<Label>(form, "Status").Text);
                    return Task.CompletedTask;
                });
            }
            finally
            {
                mod.Delete(recursive: true);
            }
        }

        [Fact]
        public async Task AMistakeInTheSettingsShowsWhenTheAppStarts()
        {
            File.WriteAllText(Path.Combine(directory.FullName, "defines.txt"), """{ "AirWingMaxSpeeed": 800 }""");
            await RunForm((form, _) =>
            {
                Assert.Contains("AirWingMaxSpeeed", Find<Label>(form, "Status").Text);
                return Task.CompletedTask;
            });
        }

        private static T Find<T>(Control parent, string name) where T : Control =>
            Assert.IsAssignableFrom<T>(Assert.Single(parent.Controls.Find(name, true)));

        private Task RunForm(Func<MainUIForm, DataService, Task> exercise)
        {
            var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var thread = new Thread(() =>
            {
                try
                {
                    // The app turns these on, and Windows treats an open list differently without them.
                    Application.EnableVisualStyles();
                    var data = new DataService(directory.FullName);
                    using var form = new MainUIForm(data) { ShowInTaskbar = false, Opacity = 0 };
                    form.Shown += async (_, _) =>
                    {
                        try { await exercise(form, data); }
                        catch (Exception ex) { finished.TrySetException(ex); }
                        finally { form.Close(); }
                    };
                    Application.Run(form);
                    finished.TrySetResult();
                }
                catch (Exception ex) { finished.TrySetException(ex); }
            }) { IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            return finished.Task.WaitAsync(TimeSpan.FromSeconds(30));
        }

        [Fact]
        public async Task AnOpenListStaysOpenWhileYouMoveThroughTheDesigns()
        {
            await RunForm((form, _) =>
            {
                var a = Find<Control>(form, "WingA");
                Find<TextBox>(a, "Name").Text = "First";
                Find<TextBox>(Find<Control>(form, "WingB"), "Name").Text = "Second";
                Find<Button>(form, "Save").PerformClick();
                Find<Button>(form, "Run").PerformClick();
                var designs = Find<ComboBox>(a, "SavedDesigns");
                designs.DroppedDown = true;

                designs.SelectedIndex = 2;

                Assert.Equal("Second", Find<TextBox>(a, "Name").Text);
                Assert.Equal("–", Find<Label>(a, "Damage").Text);
                Assert.True(designs.DroppedDown);
                return Task.CompletedTask;
            });
        }

        public void Dispose()
        {
            File.Delete(Path.Combine(directory.FullName, "defines.txt"));
            File.Delete(Path.Combine(directory.FullName, "planes.txt"));
            File.Delete(Path.Combine(directory.FullName, "planes.txt.lock"));
            directory.Delete();
        }

        [Fact]
        public async Task EveryFieldDrawsItsBorderAgainWhenItGetsANewTheme()
        {
            await RunForm((form, _) =>
            {
                TextBox[] fields =
                [
                    .. Find<Control>(form, "WingA").Controls.OfType<TextBox>(),
                    .. Find<Control>(form, "WingB").Controls.OfType<TextBox>(),
                    Find<TextBox>(form, "Sorties")
                ];
                Assert.Equal(17, fields.Length);
                Assert.All(fields, field =>
                {
                    var window = new WatchedWindow();
                    window.AssignHandle(field.Handle);
                    const int themeChanged = 0x031A;
                    var message = Message.Create(field.Handle, themeChanged, 0, 0);
                    window.DefWndProc(ref message);
                    window.ReleaseHandle();
                    Assert.True(window.DrewBorder, field.AccessibleName);
                });
                return Task.CompletedTask;
            });
        }

        private sealed class WatchedWindow : NativeWindow
        {
            internal bool DrewBorder { get; private set; }

            protected override void WndProc(ref Message m)
            {
                const int drawBorder = 0x0085;
                if (m.Msg == drawBorder) DrewBorder = true;
                base.WndProc(ref m);
            }
        }
    }
}
#endif
