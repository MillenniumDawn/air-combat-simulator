using System.Runtime.InteropServices;

// The window on a larger screen at 100, 125 and 150 percent, also when the scaling changes while it is open.
static class Scaling
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Mode
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Device;
        public ushort SpecVersion, DriverVersion, Size, DriverExtra;
        public uint Fields;
        public int X, Y;
        public uint Orientation, FixedOutput;
        public short Color, Duplex, YResolution, TrueType, Collate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Form;
        public ushort LogPixels;
        public uint Bits, Width, Height, Flags, Frequency, IcmMethod, IcmIntent, Media, Dither, Reserved1, Reserved2, PanWidth, PanHeight;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettingsW(string? device, int number, ref Mode mode);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ChangeDisplaySettingsW(ref Mode mode, uint flags);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
    [DllImport("shcore.dll")] static extern int GetDpiForMonitor(nint monitor, int type, out uint x, out uint y);
    [DllImport("user32.dll")] static extern nint MonitorFromPoint(System.Drawing.Point point, uint flags);

    static uint Dpi()
    {
        GetDpiForMonitor(MonitorFromPoint(System.Drawing.Point.Empty, 1), 0, out var x, out _);
        return x;
    }

    static void Scale(int step)
    {
        // The call behind the scaling choice in the Settings app. Windows doesn't document it.
        Win.SystemParametersSet(0x009F, step, 0, 1);
        Thread.Sleep(2500);
    }

    internal static void Run()
    {
        var mode = new Mode { Size = (ushort)Marshal.SizeOf<Mode>() };
        EnumDisplaySettingsW(null, -1, ref mode);
        var before = (mode.Width, mode.Height);
        mode.Width = 1920; mode.Height = 1080; mode.Fields = 0x180000;
        var answer = ChangeDisplaySettingsW(ref mode, 0);
        Thread.Sleep(1500);
        Console.WriteLine($"      screen {before.Width}x{before.Height} -> {GetSystemMetrics(0)}x{GetSystemMetrics(1)} (answer {answer}), {Dpi()} DPI");
        using (var app = new App(Scenarios.Folder("scaling")))
        {
            Report(app, "100 at the start");
            var rounds = int.Parse(Environment.GetEnvironmentVariable("ROUNDS") ?? "1");
            for (var round = 0; round < rounds; round++)
            {
                foreach (var step in new[] { 1, 2, 0 })
                {
                    Scale(step);
                    app.Activate();
                    Report(app, $"step {step} while open{(round == 0 ? "" : $", round {round + 1}")}");
                }
            }
        }
        foreach (var step in new[] { 1, 2 })
        {
            Scale(step);
            using var app = new App(Scenarios.Folder("scaling"));
            Report(app, $"step {step} at the start");
        }
        Scale(0);
    }

    static void Report(App app, string when)
    {
        app.Set("WingB/Defense", "123.44");
        app.Run();
        var dpi = (int)Win.GetDpiForWindow(app.Window);
        var size = Win.Bounds(app.Window);
        Look(app, when, dpi);
        Win.SetWindowPos(app.Window, 0, size.Left, size.Top, 820 * dpi / 96, 440 * dpi / 96, 0x14);
        Thread.Sleep(400);
        Look(app, when + ", smallest size", dpi);
        Win.SetWindowPos(app.Window, 0, size.Left, size.Top, size.Width, size.Height, 0x14);
        Thread.Sleep(400);
    }

    static void Look(App app, string when, int dpi)
    {
        var problems = new List<string>();
        var window = Win.Bounds(app.Window);
        var all = Win.Children(app.Window).Where(Win.IsWindowVisible).Select(child => (Name: Win.Name(child), Box: Win.Bounds(child), Text: Win.Text(child))).ToList();
        foreach (var child in all)
        {
            if (child.Box.Right > window.Right || child.Box.Left < window.Left) problems.Add($"{child.Name} '{child.Text}' leaves the window");
        }
        var named = all.Where(child => child.Name is "Run" or "Save" or "Delete" or "Import" or "Sorties" or "Status" or "About" or "Damage").ToList();
        for (var i = 0; i < named.Count; i++)
        {
            for (var k = i + 1; k < named.Count; k++)
            {
                var (a, b) = (named[i].Box, named[k].Box);
                if (a.Left < b.Right && b.Left < a.Right && a.Top < b.Bottom && b.Top < a.Bottom) problems.Add($"{named[i].Name} and {named[k].Name} overlap");
            }
        }
        var damage = named.Where(child => child.Name == "Damage").Max(child => child.Box.Height);
        var (drawn, fields) = Borders(app);
        if (Scenarios.WantBorders && drawn < fields) problems.Add($"{fields - drawn} of {fields} fields have no border");
        Console.WriteLine($"      {when}: {drawn} of {fields} fields show their border");
        Scenarios.Check($"{when}: {dpi} DPI", problems.Count == 0, $"window {window.Width}x{window.Height}, lowest control at {all.Max(child => child.Box.Bottom) - window.Top}, damage label {damage} high{(problems.Count == 0 ? ", nothing cut off" : ": " + string.Join("; ", problems))}");
        app.Shot($"scaling-{when.Replace(",", "").Replace(' ', '-')}-{dpi}");
    }

    // When the borders go after a scaling change, and which.
    internal static void Timeline()
    {
        var mode = new Mode { Size = (ushort)Marshal.SizeOf<Mode>() };
        EnumDisplaySettingsW(null, -1, ref mode);
        mode.Width = 1920; mode.Height = 1080; mode.Fields = 0x180000;
        ChangeDisplaySettingsW(ref mode, 0);
        Thread.Sleep(1500);
        var folder = Scenarios.Folder("borders");
        using (var app = new App(folder))
        {
            var fields = new[] { "WingA", "WingB" }.SelectMany(wing => new[] { "Name", "Planes", "Attack", "Defense", "Speed", "Agility", "Occupation", "Radar" }.Select(name => $"{wing}/{name}")).Append("Sorties")
                .Select(path => (path, window: app.Find(path))).ToList();
            var missing = new HashSet<string>();
            void Watch(string step, int time)
            {
                Console.WriteLine($"      {Environment.TickCount64} == {step}");
                var end = Environment.TickCount64 + time;
                while (Environment.TickCount64 < end)
                {
                    var now = fields.Where(field => !HasBorder(field.window)).Select(field => field.path).ToHashSet();
                    if (!now.SetEquals(missing))
                    {
                        Console.WriteLine($"      {Environment.TickCount64} {now.Count} without border: {string.Join(" ", now.Select(name => name.Replace("Wing", "").Replace("/", ".")))}");
                        missing = now;
                    }
                    Thread.Sleep(5);
                }
            }
            for (var round = 0; round < 2; round++)
            {
                foreach (var step in new[] { 1, 2, 0 })
                {
                    var window = Win.Bounds(app.Window);
                    Win.Move(window.Left + 200, window.Top + 60);
                    Win.SystemParametersSet(0x009F, step, 0, 1);
                    Watch($"scaling step {step}, round {round + 1}", 2500);
                    app.Activate();
                    Watch("activated", 400);
                    Win.Type(" ");
                    Watch("space typed", 400);
                    app.Set("WingB/Defense", round % 2 == 0 ? "123.44" : "7");
                    Watch("defense typed", 400);
                    app.Run();
                    Watch("compared", 400);
                    window = Win.Bounds(app.Window);
                    Win.Move(window.Left + 200, window.Top + 60);
                    Watch("pointer moved away", 400);
                }
            }
        }
        Scale(0);
        var log = Path.Combine(folder, "spy.log");
        if (!File.Exists(log)) return;
        foreach (var line in File.ReadLines(log)) Console.WriteLine($"SPY {line}");
    }

    static bool HasBorder(nint field)
    {
        var box = Win.Bounds(field);
        using var edge = new Bitmap(1, 6);
        using (var graphics = Graphics.FromImage(edge)) graphics.CopyFromScreen(box.Right - box.Width / 6, box.Bottom - 6, 0, 0, edge.Size);
        var inside = edge.GetPixel(0, 0);
        return Enumerable.Range(1, 5).Any(y => Math.Abs(edge.GetPixel(0, y).G - inside.G) > 40);
    }

    // Looks at the lower edge of every field on the screen: a border is darker than the field.
    static (int Drawn, int Fields) Borders(App app)
    {
        var client = Win.Bounds(app.Window);
        int drawn = 0, fields = 0;
        // Away from the fields, so none of them is highlighted.
        Win.Move(client.Left + 200, client.Top + 60);
        Thread.Sleep(300);
        foreach (var field in Win.Children(app.Window).Where(child => Win.IsWindowVisible(child) && Win.Class(child).Contains(".EDIT.", StringComparison.OrdinalIgnoreCase)))
        {
            var box = Win.Bounds(field);
            if (box.Bottom >= client.Bottom - 12 || box.Top <= client.Top + 40) continue;
            fields++;
            if (HasBorder(field)) drawn++;
        }
        return (drawn, fields);
    }
}
