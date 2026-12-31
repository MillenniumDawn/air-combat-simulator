using System.Diagnostics;

// One running copy of the packaged app.
sealed class App : IDisposable
{
    readonly Process process;
    readonly Dictionary<string, nint> found = [];
    internal nint Window { get; private set; }
    internal long Started { get; }
    internal int Id => process.Id;

    internal App(string folder, bool expectWindow = true)
    {
        var watch = Stopwatch.StartNew();
        process = Process.Start(new ProcessStartInfo(Path.Combine(folder, "AirCombatUI.exe")) { WorkingDirectory = folder, UseShellExecute = false })!;
        Win.Wait(() => process.HasExited || (Window = Win.TopWindows(Id).FirstOrDefault(IsMain)) != 0 || (!expectWindow && Dialog() != 0), 60000);
        Started = watch.ElapsedMilliseconds;
        if (Window == 0) return;
        Thread.Sleep(700);
        Activate();
    }

    static bool IsMain(nint window) => Win.Class(window).StartsWith("WindowsForms", StringComparison.Ordinal) && Win.Text(window) == "Air Combat Simulator";

    // On top of every other window, also of the build machine's own console.
    internal void Activate()
    {
        Win.SetWindowPos(Window, -2, 0, 0, 0, 0, 0x13);
        Win.SetWindowPos(Window, -1, 0, 0, 0, 0, 0x43);
        Win.SetForegroundWindow(Window);
        if (Win.GetForegroundWindow() == Window) { Thread.Sleep(100); return; }
        var box = Win.Bounds(Window);
        Win.Click(box.Left + box.Width / 2, box.Top + 12);
    }

    internal nint Dialog() => Win.TopWindows(Id).FirstOrDefault(window => Win.Class(window) == "#32770");

    internal nint Find(string path)
    {
        if (found.TryGetValue(path, out var known) && Win.IsWindow(known)) return known;
        var parent = Window;
        foreach (var name in path.Split('/')) parent = Win.Children(parent).First(window => Win.Name(window) == name);
        return found[path] = parent;
    }

    internal string this[string path] => Win.Text(Find(path));
    internal string Status => this["Status"];
    internal string Damage => $"{this["WingA/Damage"]} | {this["WingB/Damage"]}";

    // Another program can take the focus while this types, so it looks at the field afterwards.
    internal void Set(string path, string text)
    {
        for (var attempt = 1; attempt < 4; attempt++)
        {
            Win.Click(Find(path));
            Win.Press(Keys.A, Keys.ControlKey);
            if (text.Length == 0) Win.Press(Keys.Delete); else Win.Type(text);
            if (Win.Wait(() => this[path] == text, 3000)) return;
            Console.WriteLine($"      attempt {attempt} to type '{text}' in {path} left '{this[path]}', foreground: {Win.Who(Win.GetForegroundWindow())}");
            Win.Shot(Path.Combine(Scenarios.Out, $"type-{attempt}.png"));
            Activate();
        }
    }

    internal string Run()
    {
        Win.Press(Keys.Enter);
        Thread.Sleep(120);
        return $"{Damage} | {Status}";
    }

    internal string Click(string path, int wait = 200)
    {
        Win.Click(Find(path));
        Thread.Sleep(wait);
        return Status;
    }

    internal string Stats(string wing) =>
        string.Join(" ", new[] { "Name", "Attack", "Defense", "Speed", "Agility" }.Select(field => this[$"{wing}/{field}"]));

    internal string[] Designs(string wing)
    {
        var list = Find($"{wing}/SavedDesigns");
        return [.. Enumerable.Range(0, (int)Win.Send(list, 0x0146, 0, 0)).Select(index => Win.Item(list, index))];
    }

    // Picks a design with the keyboard in the open list, as a player would. Another program can take the
    // focus in between, so this looks where the list stands before it presses Enter.
    internal void Load(string wing, string design)
    {
        var list = Find($"{wing}/SavedDesigns");
        var index = Array.IndexOf(Designs(wing), design);
        if (index < 1) throw new InvalidOperationException($"{design} is not in the list.");
        for (var attempt = 1; attempt < 5; attempt++)
        {
            Win.Click(list);
            var there = Win.Wait(() => Win.Send(list, 0x0157, 0, 0) == 1, 3000);
            if (there)
            {
                Win.Press(Keys.Home);
                there = Win.Wait(() => Win.Send(list, 0x0147, 0, 0) == 0, 3000);
            }
            if (there)
            {
                for (var i = 0; i < index; i++) Win.Press(Keys.Down);
                there = Win.Wait(() => Win.Send(list, 0x0147, 0, 0) == index, 5000);
            }
            if (there) Win.Press(Keys.Enter);
            if (there && Win.Wait(() => this[$"{wing}/Name"] == design && Win.Send(list, 0x0157, 0, 0) == 0, 3000)) return;
            Console.WriteLine($"      attempt {attempt} to load {design} got to row {Win.Send(list, 0x0147, 0, 0)} of {index}, foreground: {Win.Who(Win.GetForegroundWindow())}");
            Win.Shot(Path.Combine(Scenarios.Out, $"load-{attempt}.png"));
            Activate();
            if (Win.Send(list, 0x0157, 0, 0) == 1) Win.Press(Keys.Escape);
        }
        throw new InvalidOperationException($"{design} could not be loaded.");
    }

    internal void Shot(string name) => Win.Shot(Path.Combine(Scenarios.Out, name + ".png"), Win.Bounds(Window));

    // Closes the window the way a player does. Anything still open after that is a finding.
    internal bool Close()
    {
        if (Window != 0) Win.Post(Window, 0x0010, 0, 0);
        return process.WaitForExit(8000);
    }

    internal void Kill()
    {
        try { process.Kill(); } catch (InvalidOperationException) { }
        process.WaitForExit();
    }

    public void Dispose()
    {
        if (!process.HasExited && !Close())
        {
            Console.WriteLine($"      still open: {string.Join("; ", Win.TopWindows(Id).Select(window => $"{Win.Class(window)} '{Win.Text(window)}'"))}");
            process.Kill();
            process.WaitForExit();
        }
        process.Dispose();
    }
}
