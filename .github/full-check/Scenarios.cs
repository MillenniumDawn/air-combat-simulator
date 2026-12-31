using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

static class Scenarios
{
    internal static string Out = "";
    static string exe = "", mod = "";
    static bool isNew;
    static int failed, passed;
    // BORDERS=1: a field without its border counts as a problem.
    internal static bool WantBorders => Environment.GetEnvironmentVariable("BORDERS") == "1";

    static int Main(string[] args)
    {
        // drive <new|old> <AirCombatUI.exe> <mod folder> <output folder> <scenario>...
        // Real pixels, also when Windows scales the screen.
        Win.SetProcessDpiAwarenessContext(-4);
        Console.OutputEncoding = new UTF8Encoding(false);
        isNew = args[0] == "new"; exe = args[1]; mod = args[2]; Out = args[3];
        Directory.CreateDirectory(Out);
        var wheel = 0;
        Win.SystemParameters(0x201C, 0, ref wheel, 0);
        Console.WriteLine($"{args[0]} app on {RuntimeInformation.OSDescription} {RuntimeInformation.OSArchitecture}, driver {RuntimeInformation.ProcessArchitecture}, exe {Machine(exe)}, screen {Screen.PrimaryScreen!.Bounds.Size}, wheel goes to {(wheel == 2 ? "the window under the pointer" : wheel == 0 ? "the focused window" : $"mode {wheel}")}, language {CultureInfo.CurrentCulture.Name}");
        if (Environment.GetEnvironmentVariable("WATCH") == "1") new Thread(Watch) { IsBackground = true }.Start();
        foreach (var name in args.Skip(4))
        {
            Console.WriteLine($"--- {name}");
            var watch = Stopwatch.StartNew();
            try
            {
                switch (name)
                {
                    case "input": Input(); break;
                    case "welcome": Welcome(); break;
                    case "first": First(); break;
                    case "results": Results(); break;
                    case "saving": Saving(); break;
                    case "typing": Typing(); break;
                    case "lockfile": LockFile(); break;
                    case "atonce": AtOnce(); break;
                    case "wheel": Wheel(); break;
                    case "windows": TwoWindows(); break;
                    case "locked": Locked(); break;
                    case "denied": Denied(); break;
                    case "settings": Settings(); break;
                    case "import": Import(); break;
                    case "german": German(); break;
                    case "disk": SmallDisk(); break;
                    case "killed": Killed(); break;
                    case "upgrade": Upgrade(); break;
                    case "scaling": Scaling.Run(); break;
                    case "borders": Scaling.Timeline(); break;
                    case "loading": Loading(); break;
                    case "lists": Lists(); break;
                    case "choosing": Choosing(); break;
                    case "reader": Reader(); break;
                    default: throw new ArgumentException(name);
                }
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine($"FAIL  {name} stopped: {ex}");
                Win.Shot(Path.Combine(Out, $"{name}-stopped.png"));
            }
            Console.WriteLine($"      ({watch.ElapsedMilliseconds / 1000.0:0.0} s)");
        }
        Console.WriteLine($"{passed} checks passed, {failed} failed");
        return failed == 0 ? 0 : 1;
    }

    static string Machine(string path)
    {
        using var reader = new BinaryReader(File.OpenRead(path));
        reader.BaseStream.Position = 0x3C;
        reader.BaseStream.Position = reader.ReadInt32() + 4;
        return reader.ReadUInt16() switch { 0x8664 => "x64", 0xAA64 => "arm64", var other => other.ToString("X") };
    }

    static void Check(string what, string saw, string wanted, string? wantedBefore = null)
    {
        var expected = isNew ? wanted : wantedBefore ?? wanted;
        var ok = saw == expected;
        if (ok) passed++; else failed++;
        var note = !isNew && wantedBefore != null && ok ? "  <- as before the fix" : "";
        Console.WriteLine($"{(ok ? "ok  " : "FAIL")}  {what}: {saw}{note}");
        if (!ok) Console.WriteLine($"      expected: {expected}");
    }

    internal static void Check(string what, bool ok, string saw)
    {
        if (ok) passed++; else failed++;
        Console.WriteLine($"{(ok ? "ok  " : "FAIL")}  {what}: {saw}");
    }

    internal static string Folder(string name)
    {
        var folder = Path.Combine(Path.GetTempPath(), $"acs {name} Größe Ж 飛 {Guid.NewGuid().ToString("N")[..6]}");
        Directory.CreateDirectory(folder);
        File.Copy(exe, Path.Combine(folder, "AirCombatUI.exe"));
        return folder;
    }

    static string Files(string folder) => string.Join(", ", Directory.GetFiles(folder).Select(Path.GetFileName).Where(name => name != "AirCombatUI.exe").Order(StringComparer.Ordinal));

    static string Saved(string folder)
    {
        var file = Path.Combine(folder, "planes.txt");
        if (!File.Exists(file)) return "no file";
        try { return string.Join("; ", JsonDocument.Parse(File.ReadAllText(file)).RootElement.EnumerateArray().Select(plane => plane.GetProperty("Name").GetString())); }
        catch (JsonException) { return $"broken file, {new FileInfo(file).Length} bytes"; }
    }

    // Windows 11 opens its privacy questions over everything after the first sign-in, then the Start menu
    // and a notification. This answers the first and waits for the rest to go.
    static void Welcome()
    {
        var screen = Screen.PrimaryScreen!.Bounds;
        string Front(int x, int y) => Win.Who(Win.GetAncestor(Win.WindowFromPoint(new Point(screen.Width * x / 1000, screen.Height * y / 1000)), 2));
        int clicks = 0, quiet = 0;
        var watch = Stopwatch.StartNew();
        while (quiet < 5 && watch.ElapsedMilliseconds < 90000)
        {
            var middle = Front(500, 500);
            if (middle.StartsWith("WWAHost", StringComparison.Ordinal))
            {
                Win.Click(screen.Width * 847 / 1000, screen.Height * 856 / 1000);
                clicks++;
                quiet = 0;
            }
            else if (middle.StartsWith("StartMenu", StringComparison.Ordinal) || middle.StartsWith("SearchHost", StringComparison.Ordinal))
            {
                Win.Press(Keys.Escape);
                quiet = 0;
            }
            else quiet = Front(860, 750).StartsWith("ShellExperienceHost", StringComparison.Ordinal) ? 0 : quiet + 1;
            Thread.Sleep(1500);
        }
        Console.WriteLine($"      {clicks} clicks, in front: {Front(500, 500)}");
        Win.Shot(Path.Combine(Out, "desktop.png"));
    }

    // What the machine's desktop looks like, for machines where the real mouse and keyboard don't reach the app.
    static void Input()
    {
        Win.Shot(Path.Combine(Out, "desktop.png"));
        foreach (var window in Win.AllVisible()) Console.WriteLine($"      {Win.Who(window)}");
        using var app = new App(Folder("input"));
        var box = Win.Bounds(app.Find("Run"));
        Console.WriteLine($"      {Win.Describe(box.Left + box.Width / 2, box.Top + box.Height / 2)}");
        app.Click("Run");
        Console.WriteLine($"      after a click on Run: {app.Damage} | {app.Status}");
        Win.Shot(Path.Combine(Out, "desktop-app.png"));
    }

    static void First()
    {
        var folder = Folder("first");
        using var app = new App(folder);
        Check("starts", app.Window != 0, $"window after {app.Started} ms, {Win.GetDpiForWindow(app.Window)} DPI");
        Check("status at the start", app.Status, "Press Enter to compare the two wings.");
        Check("files beside the exe", Files(folder), "defines.txt");
        app.Shot("first");
        Check("Enter compares", app.Run(), "0.75 | 0.75 | Total damage over 1 sortie.");
        Win.Click(app.Find("About"));
        Win.Wait(() => app.Dialog() != 0);
        var about = app.Dialog();
        var text = string.Join(" ", Win.Children(about).Where(window => Win.Class(window) == "Static").Select(Win.Text)).Replace("\n", " / ").Trim();
        Win.Shot(Path.Combine(Out, "about.png"), Win.Bounds(about));
        Check("About", text, "Hearts of Iron IV air combat simulator / Version 0.3.0 / Made by crocomoth, 2023", "Hearts of Iron IV air combat simulator / Version 0.2.1 / Made by crocomoth, 2023");
        Win.Press(Keys.Enter);
        Win.Wait(() => app.Dialog() == 0);
        Check("closes", app.Close(), "yes");
    }

    static void Results()
    {
        using var app = new App(Folder("results"));
        app.Set("WingA/Planes", "400");
        Check("a change clears the results", $"{app.Damage} | {app.Status}", "– | – | Press Enter to compare the two wings.");
        Check("400 planes against 100 (#27)", app.Run(), "0.75 | 2.205 | Total damage over 1 sortie.", "0.75 | 2.25 | Total damage over 1 sortie.");
        app.Set("WingA/Planes", "7");
        app.Set("WingB/Planes", "7");
        Check("7 planes against 7 (#26)", app.Run(), "0 | 0 | Total damage over 1 sortie. Neither wing detects an enemy plane. Add planes, occupation or radar.", "0 | 0 | Total damage over 1 sortie.");
        app.Set("WingA/Planes", "100");
        app.Set("WingB/Planes", "100");
        foreach (var (agility, now, before) in new[] { ("50", "0.225", "0.225"), ("40", "0", "-0.0375"), ("20", "0", "-1.35") })
        {
            app.Set("WingA/Agility", agility);
            app.Run();
            Check($"agility {agility} against 100, damage to B (#18)", app["WingB/Damage"], now, before);
        }
        app.Set("WingA/Agility", "100");
        app.Set("WingB/Defense", "123.44");
        app.Run();
        Check("long number (#31)", app["WingB/Damage"], "0.0243", "0.02430330525");
        var label = Win.Bounds(app.Find("WingB/Damage"));
        Win.Move(label.Left - 40, label.Top - 60);
        Win.Move(label.Left + label.Width / 2, label.Top + label.Height / 2);
        nint tip = 0;
        Win.Wait(() => (tip = Win.TopWindows(app.Id).FirstOrDefault(window => Win.Class(window).Contains("tooltips", StringComparison.Ordinal))) != 0, 3000);
        Check("tooltip on the damage (#31)", tip == 0 ? "none" : Win.Text(tip), "0.02430330525", "none");
        app.Shot("tooltip");
        app.Set("WingB/Defense", "0.000004");
        app.Set("Sorties", "3");
        Check("large number (#31)", $"{app.Run()}", "2.25 | 2,250,000 | Total damage over 3 sorties.", "2.25 | 2250000 | Total damage over 3 sorties.");
        app.Set("Sorties", "1");
        app.Set("WingB/Defense", "4");
        app.Set("WingA/Radar", "0,5");
        Check("a comma in an English Windows (#30)", app.Run(), "– | – | Wing A Radar: enter a number like 0.5.", "– | – | Wing A Radar: enter a finite number.");
        Check("the wrong field has the focus", Win.Focus(app.Window) == app.Find("WingA/Radar"), Win.Name(Win.Focus(app.Window)));
        Win.Type("0.5");
        app.Run();
        Check("typing over it works", app.Status, "Total damage over 1 sortie.");
    }

    static void Saving()
    {
        var folder = Folder("saving");
        using (var app = new App(folder))
        {
            Check("save without a name", app.Click("Save"), "Enter a name for at least one design before saving.");
            app.Set("WingA/Name", "Größe Ж 飛");
            app.Set("WingB/Name", "Second");
            app.Set("WingB/Speed", "1234.5");
            Check("save both", app.Click("Save"), "Designs saved. Load them from either wing.");
            Check("in the file", Saved(folder), "Größe Ж 飛; Second");
            Check("files beside the exe", Files(folder), "defines.txt, planes.txt");
            app.Load("WingA", "Second");
            Check("load in the other wing", app.Stats("WingA"), "Second 10 4 1234.5 100");
            Win.Click(app.Find("WingA/Name"));
            Win.Press(Keys.D, Keys.Menu);
            Thread.Sleep(200);
            Check("Alt+D deletes", app.Status, "Removed 1 design from the list.   /   Save designs to keep deletions.");
        }
        Check("a deletion without a save changes nothing", Saved(folder), "Größe Ж 飛; Second");
        using (var app = new App(folder))
        {
            Check("list after a restart", string.Join("; ", app.Designs("WingB")), "Load a design…; Größe Ж 飛; Second");
            app.Load("WingB", "Größe Ж 飛");
            app.Click("Delete");
            Check("delete and save", app.Click("Save"), "Designs saved. Load them from either wing.");
        }
        Check("in the file", Saved(folder), "Second");
    }

    // WATCH=1: names every window of another program that gets the focus.
    static void Watch()
    {
        var watch = Stopwatch.StartNew();
        var last = "";
        while (true)
        {
            var who = Win.Who(Win.GetForegroundWindow());
            if (who != last && !who.StartsWith("AirCombatUI ", StringComparison.Ordinal))
                Console.WriteLine($"      [{watch.ElapsedMilliseconds / 1000.0:0.00} s] in front: {who}");
            last = who;
            Thread.Sleep(10);
        }
    }

    // Types both names and saves, over and over. Both designs must be in the file every time.
    static void Typing()
    {
        var folder = Folder("typing");
        var rounds = int.Parse(Environment.GetEnvironmentVariable("ROUNDS") ?? "20", CultureInfo.InvariantCulture);
        var lost = 0;
        using var app = new App(folder);
        for (var round = 1; round <= rounds; round++)
        {
            app.Set("WingA/Name", $"First {round}");
            app.Set("WingB/Name", $"Second {round}");
            app.Set("WingB/Speed", $"{1000 + round}");
            var fields = $"{app["WingA/Name"]}; {app["WingB/Name"]}";
            var status = app.Click("Save");
            var saved = Saved(folder);
            if (saved.EndsWith($"First {round}; Second {round}", StringComparison.Ordinal)) continue;
            lost++;
            Console.WriteLine($"      round {round}: fields '{fields}', status '{status}', file ends with '{saved[Math.Max(0, saved.Length - 60)..]}', foreground: {Win.Who(Win.GetForegroundWindow())}");
            app.Shot($"typing-{round}");
        }
        Check("both designs are in the file after every save", lost == 0, $"{rounds} saves, {lost} without both");
        Check("designs in the file", JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "planes.txt"))).RootElement.GetArrayLength() == 2 * rounds, $"{2 * rounds}");
    }

    // Two windows save in the same moment, again and again. Every design a window calls saved must stay in the file.
    static void AtOnce()
    {
        var folder = Folder("atonce");
        var file = Path.Combine(folder, "planes.txt");
        File.WriteAllText(file, JsonSerializer.Serialize(Enumerable.Range(1, 1000).Select(i => new { Name = $"Design {i:0000}", Attack = i, Defense = i, Agility = i, Speed = i })));
        using App a = new(folder), b = new(folder);
        var windows = new[] { (App: a, Letter: "A"), (App: b, Letter: "B") };
        const uint click = 0x00F5;
        var saved = new HashSet<string>();
        int rounds = 30, refused = 0;
        var refusal = "";
        for (var round = 1; round <= rounds; round++)
        {
            foreach (var (app, letter) in windows)
            {
                Win.SetText(app.Find("WingA/Name"), $"{letter}{round}");
                Win.Send(app.Find("Run"), click, 0, 0);
            }
            foreach (var (app, _) in windows) Win.Post(app.Find("Save"), click, 0, 0);
            foreach (var (app, letter) in windows)
            {
                Win.Wait(() => !app.Status.StartsWith("Total", StringComparison.Ordinal), 10000);
                if (app.Status.StartsWith("Designs saved", StringComparison.Ordinal)) { saved.Add($"{letter}{round}"); continue; }
                refused++;
                refusal = app.Status.Replace(folder, "…");
            }
        }
        Console.WriteLine($"      {refused} of {2 * rounds} saves refused: {refusal}");
        saved.ExceptWith(Saved(folder).Split("; "));
        Check("two windows that save at once lose nothing", saved.Count == 0, $"lost: {string.Join(", ", saved)}");
        Check("files beside the exe", Files(folder), "defines.txt, planes.txt");
    }

    // A planes.txt.lock that a power cut left behind.
    static void LockFile()
    {
        var folder = Folder("lockfile");
        File.WriteAllText(Path.Combine(folder, "planes.txt.lock"), "");
        using var app = new App(folder);
        app.Set("WingA/Name", "First");
        var status = app.Click("Save", 500);
        Check("save with an old lock file", status == "Designs saved. Load them from either wing.", status.Replace(folder, "…"));
        Console.WriteLine($"      again: {app.Click("Save", 500).Replace(folder, "…")} | {Files(folder)} | {Saved(folder)}");
    }

    static void Wheel()
    {
        var folder = Folder("wheel");
        File.WriteAllText(Path.Combine(folder, "planes.txt"), JsonSerializer.Serialize(Enumerable.Range(1, 40).Select(i => new { Name = $"Design {i:00}", Attack = i, Defense = i, Agility = i, Speed = i })));
        using var app = new App(folder);
        var list = app.Find("WingA/SavedDesigns");
        void Point() { var box = Win.Bounds(list); Win.Move(box.Left + 30, box.Top + box.Height / 2); }

        app.Load("WingA", "Design 03");
        Check("list closed by Enter", Win.Send(list, 0x0157, 0, 0) == 0, $"open: {Win.Send(list, 0x0157, 0, 0)}");
        app.Set("WingA/Attack", "77");
        app.Set("WingA/Defense", "88");
        Point();
        Win.Wheel(-1);
        Check("wheel over the list, focus in a field (#20)", app.Stats("WingA"), "Design 03 77 88 3 3", "Design 04 4 4 4 4");
        app.Load("WingA", "Design 03");
        app.Set("WingA/Attack", "77");
        // Tab back to the list, so it has the focus without a click.
        Win.Click(app.Find("WingA/Name"));
        Win.Press(Keys.Tab, Keys.ShiftKey);
        Check("the list has the focus", Win.Focus(app.Window) == list, Win.Name(Win.Focus(app.Window)));
        Point();
        Win.Wheel(-2);
        Check("wheel over the focused list (#20)", app.Stats("WingA"), "Design 03 77 3 3 3", "Design 05 5 5 5 5");
        Check("the window did not move", Win.Send(app.Window, 0x0000, 0, 0) == 0, "yes");

        var size = Win.Bounds(app.Window);
        Win.SetWindowPos(app.Window, 0, size.Left, size.Top, 820, 440, 0x14);
        Thread.Sleep(300);
        var top = Win.Bounds(list).Top;
        app.Load("WingA", "Design 03");
        app.Set("WingA/Attack", "77");
        Point();
        Win.Wheel(-1);
        var moved = top - Win.Bounds(list).Top;
        Check("small window: the stats stay (#20)", app.Stats("WingA"), "Design 03 77 3 3 3", "Design 04 4 4 4 4");
        Check("small window: the wheel scrolls it", isNew ? moved > 0 : true, $"{moved} px");
        app.Shot("wheel-small");
        Win.SetWindowPos(app.Window, 0, size.Left, size.Top, size.Width, size.Height, 0x14);
        Thread.Sleep(300);

        app.Load("WingA", "Design 03");
        Thread.Sleep(700);
        Win.Click(list);
        Thread.Sleep(300);
        var first = Win.Send(list, 0x015B, 0, 0);
        Point();
        Win.Wheel(-3);
        var scrolled = Win.Send(list, 0x015B, 0, 0);
        Check("an open list still scrolls", Win.Send(list, 0x0157, 0, 0) == 1 && scrolled > first, $"first row {first} -> {scrolled}, open: {Win.Send(list, 0x0157, 0, 0)}");
        Win.Shot(Path.Combine(Out, "wheel-open.png"));
        Win.Press(Keys.Escape);
        Check("and Escape keeps the design", app.Stats("WingA"), "Design 03 3 3 3 3");
    }

    static void TwoWindows()
    {
        var folder = Folder("windows");
        using (var one = new App(folder))
        {
            one.Set("WingA/Name", "Saved before");
            one.Click("Save");
            using var two = new App(folder);
            one.Activate();
            one.Set("WingA/Name", "From one");
            Check("first window saves", one.Click("Save"), "Designs saved. Load them from either wing.");
            two.Activate();
            two.Set("WingA/Name", "From two");
            Check("second window saves", two.Click("Save"), "Designs saved. Load them from either wing.");
            Check("both are in the file (#23)", Saved(folder), "Saved before; From one; From two", "Saved before; From two");
            one.Activate();
            one.Set("WingA/Name", "Saved before");
            one.Click("Delete");
            one.Click("Save");
            Check("a deletion takes only its own design (#23)", Saved(folder), "From one; From two", "From one");
        }
        using var third = new App(folder);
        Check("list after a restart", string.Join("; ", third.Designs("WingA")), "Load a design…; From one; From two", "Load a design…; From one");
    }

    static void Locked()
    {
        var folder = Folder("locked");
        var file = Path.Combine(folder, "planes.txt");
        using var app = new App(folder);
        app.Set("WingA/Name", "Kept");
        app.Click("Save");
        app.Set("WingA/Name", "New");
        using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            var status = app.Click("Save", 400);
            Check("save while another program reads the file (#22)", status.Replace(folder, "…"), $"Could not save designs. Check that …{Path.DirectorySeparatorChar}planes.txt can be written and isn't open in another program.", "Could not save designs. The process cannot access the file '…\\planes.txt' because it is being used by another process.");
        }
        Check("the file stays (#22)", $"{Saved(folder)} | {Files(folder)}", "Kept | defines.txt, planes.txt");
        File.SetAttributes(file, FileAttributes.ReadOnly);
        Console.WriteLine($"      read-only file: {app.Click("Save", 400).Replace(folder, "…")}");
        Check("a read-only file stays", $"{Saved(folder)} | {Files(folder)}", "Kept | defines.txt, planes.txt");
        File.SetAttributes(file, FileAttributes.Normal);
        Check("and the next save works", app.Click("Save", 400), "Designs saved. Load them from either wing.");
        Check("in the file", $"{Saved(folder)} | {Files(folder)}", "Kept; New | defines.txt, planes.txt");
    }

    static string Tool(string name, params string[] arguments)
    {
        using var tool = Process.Start(new ProcessStartInfo(name, arguments) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false })!;
        var text = tool.StandardOutput.ReadToEnd() + tool.StandardError.ReadToEnd();
        tool.WaitForExit();
        return $"{tool.ExitCode} {text.Trim()}";
    }

    // A folder like C:\Program Files: programs may read and start there, but not write.
    static void Denied()
    {
        var folder = Folder("denied");
        Console.WriteLine($"      icacls: {Tool("icacls", folder, "/deny", "*S-1-1-0:(OI)(CI)(WD,AD,WEA,WA,DC)").Replace("\r\n", " ")}");
        try
        {
            var written = true;
            try { File.WriteAllText(Path.Combine(folder, "probe"), ""); } catch (UnauthorizedAccessException) { written = false; }
            Check("Windows refuses files in the folder", !written, $"written: {written}");
            using var app = new App(folder, expectWindow: false);
            if (app.Window == 0)
            {
                var box = app.Dialog();
                Win.Shot(Path.Combine(Out, "denied-box.png"));
                Check("start in a folder without write access (#28)", $"error box '{Win.Text(box)}'", "window", "error box 'Could not open simulator data'");
                Win.Press(Keys.Enter);
                return;
            }
            Check("start in a folder without write access (#28)", "window", "window", "error box 'Could not open simulator data'");
            Console.WriteLine($"      {app.Status.Replace(folder, "…")}");
            Check("the notice (#28)", app.Status.StartsWith("The built-in settings are used, because defines.txt can't be created. Access to the path '", StringComparison.Ordinal), "named");
            app.Shot("denied");
            app.Set("WingA/Name", "Mine");
            var status = app.Click("Save", 400);
            Check("saving there says why", status.StartsWith("Could not save designs. ", StringComparison.Ordinal), status.Replace(folder, "…"));
            Win.Click(app.Find("WingA/Name"));
            Check("and comparing works", app.Run(), "0.75 | 0.75 | Total damage over 1 sortie.");
        }
        finally
        {
            Tool("icacls", folder, "/remove:d", "*S-1-1-0");
        }
    }

    static void Settings()
    {
        var folder = Folder("settings");
        var file = Path.Combine(folder, "defines.txt");
        File.WriteAllText(file, "{\"AirWingMaxSpeeed\": 1500, \"SpeedFactorDiff\": 0}");
        using (var app = new App(folder, expectWindow: false))
        {
            Check("mistakes in defines.txt are named (#29)", app.Status, "Unknown keys in defines.txt are ignored: AirWingMaxSpeeed. SpeedFactorDiff in defines.txt must be 1 or more.", "Press Enter to compare the two wings.");
            app.Shot("settings");
            Check("and a comparison stops there (#29)", app.Run(), "– | – | SpeedFactorDiff in defines.txt must be 1 or more.", "0.75 | 0.75 | Total damage over 1 sortie.");
        }
        File.WriteAllText(file, "{\"BaseDamageMultiplier\": 0.02}");
        using (var app = new App(folder, expectWindow: false))
        {
            Check("the right spelling of BaseDamageMultiplier works (#29)", app.Run(), "1.5 | 1.5 | Total damage over 1 sortie.", "0.75 | 0.75 | Total damage over 1 sortie.");
        }
        File.WriteAllText(file, "{ not json");
        using (var app = new App(folder, expectWindow: false))
        {
            var box = app.Dialog();
            Check("a broken file gives an error box", box != 0 ? Win.Text(box) : "window", "Could not open simulator data");
            var text = string.Join(" ", Win.Children(box).Where(window => Win.Class(window) == "Static").Select(Win.Text)).Trim();
            Check("the box names the file (#28)", isNew ? text.Contains("defines.txt", StringComparison.Ordinal) : true, text.Replace(folder, "…").ReplaceLineEndings(" / "));
            Win.Shot(Path.Combine(Out, "settings-box.png"));
            Win.Press(Keys.Enter);
        }
    }

    static nint ChooseFolder(App app, string path)
    {
        Win.Click(app.Find("Import"));
        nint dialog = 0;
        if (!Win.Wait(() => (dialog = app.Dialog()) != 0 && Win.Children(dialog).Any(window => Win.Class(window) == "Edit" && Win.IsWindowVisible(window)), 20000)) throw new InvalidOperationException("no folder dialog");
        Thread.Sleep(1000);
        var edit = Win.Children(dialog).Where(window => Win.Class(window) == "Edit" && Win.IsWindowVisible(window)).OrderBy(window => Win.GetDlgCtrlID(window) == 1152 ? 0 : 1).First();
        // The dialog writes the name of its first folder here once it has read it.
        for (var i = 0; i < 5; i++)
        {
            if (Win.Text(edit) != path) Win.SetText(edit, path);
            Thread.Sleep(300);
        }
        Win.Shot(Path.Combine(Out, "folder-dialog.png"));
        Win.Click(Win.Children(dialog).First(window => Win.Class(window) == "Button" && Win.GetDlgCtrlID(window) == 1));
        return dialog;
    }

    static void Import()
    {
        var folder = Folder("import");
        var file = Path.Combine(folder, "planes.txt");
        using var app = new App(folder);
        app.Set("WingA/Name", "F-15C Eagle");
        app.Click("Save");
        app.Set("WingA/Name", "");
        var idle = app.Status;
        Win.Click(app.Find("Import"));
        Win.Wait(() => app.Dialog() != 0, 20000);
        Thread.Sleep(1500);
        Win.Press(Keys.Escape);
        Win.Wait(() => app.Dialog() == 0);
        Check("cancelling the folder dialog changes nothing", $"{app.Status == idle} {app.Designs("WingA").Length}", "True 2");
        ChooseFolder(app, mod);
        var watch = Stopwatch.StartNew();
        Win.Wait(() => app.Status != idle, 60000);
        Check("import (#21, #24, #25)", app.Status,
            "Added 437 of 443 planes from the mod. Designer variants are estimates. Left out 5 with an estimated speed, agility or defense of zero or less: AC-130H Spectre, AC-130U Spooky, C-26 Metroliner, Il-22, S-100B Argus.",
            "Added 379 of 380 planes from the mod. Designer variants are estimates.");
        Console.WriteLine($"      took {watch.ElapsedMilliseconds} ms after the dialog");
        app.Shot("import");
        Check("rows in both lists", $"{app.Designs("WingA").Length} {app.Designs("WingB").Length}", "439 439", "381 381");
        app.Load("WingB", "F-15C Eagle");
        Check("a design saved before keeps its stats", app.Stats("WingB"), "F-15C Eagle 10 4 500 100");

        // The same import without that design, to compare every plane with the list made on Linux.
        app.Click("Delete");
        app.Click("Save");
        idle = app.Status;
        app.Set("WingB/Attack", "10");
        ChooseFolder(app, mod);
        Win.Wait(() => app.Status.StartsWith("Added", StringComparison.Ordinal), 60000);
        Check("second import adds the missing one", app.Status.Split('.')[0], "Added 1 of 443 planes from the mod", "Added 1 of 380 planes from the mod");
        var lines = JsonDocument.Parse(File.ReadAllText(file)).RootElement.EnumerateArray()
            .Select(p => string.Create(CultureInfo.InvariantCulture, $"{p.GetProperty("Name").GetString()}|{p.GetProperty("Attack").GetDouble()}|{p.GetProperty("Defense").GetDouble()}|{p.GetProperty("Agility").GetDouble()}|{p.GetProperty("Speed").GetDouble()}"))
            .Order(StringComparer.Ordinal).ToList();
        File.WriteAllLines(Path.Combine(Out, isNew ? "planes-new.txt" : "planes-old.txt"), lines);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', lines))))[..16];
        Check("every plane as on Linux", $"{lines.Count} planes, {hash}", Expected.New, Expected.Old);
        app.Load("WingA", "F-15C Eagle");
        Check("F-15C Eagle", app.Stats("WingA"), "F-15C Eagle 111.72 123.44 1866.24 83.6");
        app.Load("WingB", "MiG-29");
        Win.Click(app.Find("WingA/Name"));
        Check("against a MiG-29", app.Run(), Expected.FightNew, Expected.FightOld);
        app.Shot("fight");
        app.Set("WingA/Name", "");
        app.Set("WingB/Name", "");
        idle = app.Status;
        ChooseFolder(app, folder);
        Win.Wait(() => app.Status != idle, 20000);
        Check("a folder without a mod", app.Status.StartsWith("Could not import planes. ", StringComparison.Ordinal), app.Status.Replace(folder, "…"));
    }

    // What a click, the arrow keys, Escape and leaving the list do to the stats typed before.
    static void Choosing()
    {
        var folder = Folder("choosing");
        File.WriteAllText(Path.Combine(folder, "planes.txt"), JsonSerializer.Serialize(Enumerable.Range(1, 40).Select(i => new { Name = $"Design {i:00}", Attack = i, Defense = i, Agility = i, Speed = i })));
        using var app = new App(folder);
        var list = app.Find("WingA/SavedDesigns");
        string Now() => $"{app.Stats("WingA")}, open {Win.Send(list, 0x0157, 0, 0)}, row {Win.Send(list, 0x0147, 0, 0)}";
        void Mine()
        {
            app.Load("WingA", "Design 02");
            app.Set("WingA/Name", "Mine");
            app.Set("WingA/Attack", "99");
            Thread.Sleep(600);
        }
        void Say(string step) { Thread.Sleep(150); Console.WriteLine($"      {step,-34} {Now()}"); }

        Mine(); Say("typed");
        Win.Click(list); Say("list opened");
        for (var i = 0; i < 3; i++) Win.Press(Keys.Down);
        Say("three times Down");
        Win.Press(Keys.Escape); Say("Escape");

        Mine();
        Win.Click(list);
        for (var i = 0; i < 3; i++) Win.Press(Keys.Down);
        Win.Press(Keys.Tab); Say("Down x 3, Tab");

        Mine();
        Win.Click(list);
        for (var i = 0; i < 3; i++) Win.Press(Keys.Down);
        Win.Click(app.Find("WingB/Name")); Say("Down x 3, click elsewhere");

        Mine();
        Win.Click(list);
        for (var i = 0; i < 3; i++) Win.Press(Keys.Down);
        Win.Press(Keys.Enter); Say("Down x 3, Enter");

        Mine();
        Win.Click(list); Win.Press(Keys.Enter); Say("the same design with Enter");
        Mine();
        Win.Click(list); Win.Press(Keys.Escape); Say("open, Escape");
        Mine();
        Win.Click(list); Win.Click(list); Say("open, close with the mouse");

        Mine();
        Win.Click(list);
        var rows = new Win.ComboInfo { Size = Marshal.SizeOf<Win.ComboInfo>() };
        Win.GetComboBoxInfo(list, ref rows);
        var box = Win.Bounds(rows.List);
        var height = (int)Win.Send(list, 0x0154, 0, 0);
        var first = (int)Win.Send(list, 0x015B, 0, 0);
        Win.Click(box.Left + 40, box.Top + 1 + (5 - first) * height + height / 2); Say("click on Design 05");
        Mine();
        Win.Click(list);
        first = (int)Win.Send(list, 0x015B, 0, 0);
        Win.Click(box.Left + 40, box.Top + 1 + (2 - first) * height + height / 2); Say("click on the same design");

        Mine();
        Win.Click(app.Find("WingA/Name")); Win.Press(Keys.Tab, Keys.ShiftKey);
        Say("the list has the focus");
        Win.Press(Keys.Down); Say("closed list, Down");
        Win.Type("d"); Say("closed list, d");
        Win.Press(Keys.End); Say("closed list, End");

        // After a comparison.
        Mine();
        app.Set("WingB/Name", "Other");
        foreach (var field in new[] { "Attack", "Defense", "Speed", "Agility" }) app.Set($"WingB/{field}", "5");
        Console.WriteLine($"      {app.Run()}");
        Win.Click(list); Say("compared, list opened");
        Win.Press(Keys.Down); Say("Down");
        Win.Press(Keys.Down); Say("Down");
        Win.Press(Keys.Escape); Say("Escape");
        Console.WriteLine($"      {app.Damage} | {app.Status}");
        app.Shot("choosing");
    }

    // Follows both lists step by step.
    // Looks through the open list with the keys, before and after a comparison (#46).
    static void Lists()
    {
        var folder = Folder("lists");
        using var app = new App(folder);
        ChooseFolder(app, mod);
        Win.Wait(() => app.Status.StartsWith("Added", StringComparison.Ordinal), 60000);
        // In the app from main the list stays open as long as no results are cleared.
        Walk(app, "WingA", "F-15C Eagle", compare: false, closesBefore: false);
        Walk(app, "WingB", "MiG-29", compare: false, closesBefore: false);
        for (var round = 1; round < 4; round++)
        {
            Walk(app, "WingA", "F-15C Eagle", compare: true, closesBefore: true);
            Walk(app, "WingB", "MiG-29", compare: true, closesBefore: true);
        }
        Walk(app, "WingA", "", compare: true, closesBefore: true);
        Walk(app, "WingA", "", compare: false, closesBefore: false);
    }

    static void Walk(App app, string wing, string design, bool compare, bool closesBefore)
    {
        var list = app.Find($"{wing}/SavedDesigns");
        var designs = app.Designs(wing);
        var letter = design.Length == 0;
        var what = $"{(compare ? "after a comparison" : "no comparison")}, {wing}: {(letter ? "the key M" : $"the arrow key to {design}")}";
        for (var attempt = 1; attempt < 5; attempt++)
        {
            // Under Wine a list that a layout closed keeps the pointer, so the first click after it is lost.
            for (var click = 0; compare && click < 3 && app.Damage.Contains('–'); click++)
            {
                Win.Click(app.Find("WingA/Name"));
                app.Run();
            }
            Win.Click(list);
            Win.Wait(() => Win.Send(list, 0x0157, 0, 0) == 1, 3000);
            Win.Press(Keys.Home);
            Win.Wait(() => Win.Send(list, 0x0147, 0, 0) == 0, 3000);
            var index = letter ? Array.FindIndex(designs, 1, name => name.StartsWith("M", StringComparison.OrdinalIgnoreCase)) : Array.IndexOf(designs, design);
            if (letter) Win.Type("m");
            else for (var i = 0; i < index; i++) Win.Press(Keys.Down);
            Win.Wait(() => Win.Send(list, 0x0147, 0, 0) == index, 5000);
            Thread.Sleep(200);
            if (Win.Focus(app.Window) == 0)
            {
                Console.WriteLine($"      attempt {attempt}: another program took the focus: {Win.Who(Win.GetForegroundWindow())}");
                app.Activate();
                continue;
            }
            var open = Win.Send(list, 0x0157, 0, 0) == 1;
            var row = (int)Win.Send(list, 0x0147, 0, 0);
            var parts = new Win.ComboInfo { Size = Marshal.SizeOf<Win.ComboInfo>() };
            Win.GetComboBoxInfo(list, ref parts);
            var top = (int)Win.Send(list, 0x015B, 0, 0);
            var rows = Win.Bounds(parts.List).Height / (int)Win.Send(list, 0x0154, 0, 0);
            var name = app[$"{wing}/Name"];
            Check(what, $"list {(open ? $"open, row in view {row >= top && row < top + rows}" : "closed")}, loaded {name == designs[index]}",
                "list open, row in view True, loaded True", closesBefore ? "list closed, loaded True" : null);
            if (open) Win.Press(Keys.Enter);
            Check(what + ", then Enter", $"list {(Win.Send(list, 0x0157, 0, 0) == 1 ? "open" : "closed")}, {app[$"{wing}/Name"] == designs[index]}", "list closed, True");
            return;
        }
        Check(what, false, "the test never kept the focus");
    }

    // Only the part of the import that a machine with other windows on top disturbed.
    static void Loading()
    {
        var folder = Folder("loading");
        using var app = new App(folder);
        ChooseFolder(app, mod);
        Win.Wait(() => app.Status.StartsWith("Added", StringComparison.Ordinal), 60000);
        for (var round = 0; round < 3; round++)
        {
            app.Load("WingA", "F-15C Eagle");
            Check("F-15C Eagle", app.Stats("WingA"), "F-15C Eagle 111.72 123.44 1866.24 83.6");
            app.Load("WingB", "MiG-29");
            Win.Click(app.Find("WingA/Name"));
            Check("against a MiG-29", app.Run(), Expected.FightNew, Expected.FightOld);
        }
    }

    static void German()
    {
        using var app = new App(Folder("german"));
        Check("German number format", CultureInfo.CurrentCulture.Name, "de-DE");
        Check("Enter compares", app.Run(), "0,75 | 0,75 | Total damage over 1 sortie.");
        app.Set("WingA/Radar", "0.5");
        Check("a point in a German Windows (#30)", app.Run(), "– | – | Wing A Radar: enter a number like 0,5.", "– | – | Wing A Radar: enter a finite number.");
        app.Shot("german");
        Win.Type("0,5");
        app.Run();
        Check("typing 0,5 over it works", app.Status, "Total damage over 1 sortie.");
        app.Set("WingB/Defense", "0,000004");
        app.Set("Sorties", "1000");
        app.Run();
        Check("large number", $"{app["WingB/Damage"]} | {app.Status}", "750.000.000 | Total damage over 1.000 sorties.", "750000000 | Total damage over 1.000 sorties.");
    }

    // SMALL_DISK names a folder on a disk of about 100 MB.
    static void SmallDisk()
    {
        var root = Environment.GetEnvironmentVariable("SMALL_DISK") ?? throw new InvalidOperationException("SMALL_DISK is not set.");
        var disk = new DriveInfo(root);
        var folder = Path.Combine(root, "acs");
        Directory.CreateDirectory(folder);
        foreach (var old in Directory.GetFiles(folder)) File.Delete(old);
        File.Copy(exe, Path.Combine(folder, "AirCombatUI.exe"));
        var file = Path.Combine(folder, "planes.txt");
        // Leaves less than the planes need.
        void Fill()
        {
            using var filler = new FileStream(Path.Combine(folder, "filler"), FileMode.Create);
            var block = new byte[1 << 20];
            for (var size = block.Length; size >= 4096; size /= 2)
            {
                try { while (true) { filler.Write(block, 0, size); filler.Flush(true); } } catch (IOException) { }
            }
            filler.SetLength(Math.Max(0, filler.Length - 8192));
        }
        using (var app = new App(folder))
        {
            app.Set("WingA/Name", "Kept");
            app.Click("Save");
            Fill();
            Console.WriteLine($"      {disk.AvailableFreeSpace} bytes free");
            app.Set("WingA/Name", "");
            var idle = app.Status;
            ChooseFolder(app, mod);
            Win.Wait(() => app.Status != idle, 60000);
            Check("import on a full disk (#22)", app.Status.StartsWith("Could not import planes. ", StringComparison.Ordinal), app.Status.Replace(folder, "…"));
            if (isNew) Check("the saved design (#22)", $"{Saved(folder)} | {Files(folder)}", "Kept | defines.txt, filler, planes.txt");
            else Check("the saved design is lost (#22)", Saved(folder) != "Kept", Saved(folder));
            app.Shot("disk");
        }
        File.Delete(Path.Combine(folder, "filler"));
        using (var app = new App(folder, expectWindow: false))
        {
            var next = app.Window != 0 ? string.Join("; ", app.Designs("WingA")) : $"error box '{Win.Text(app.Dialog())}'";
            if (isNew) Check("next start (#22)", next, "Load a design…; Kept");
            else Console.WriteLine($"      next start: {next}");
            if (app.Window == 0) Win.Press(Keys.Enter);
        }
        File.Delete(file);
        File.Delete(Path.Combine(folder, "defines.txt"));
        Fill();
        using (var filler = new FileStream(Path.Combine(folder, "filler2"), FileMode.Create))
        {
            try { while (true) { filler.Write(new byte[4096]); filler.Flush(true); } } catch (IOException) { }
        }
        Console.WriteLine($"      {disk.AvailableFreeSpace} bytes free");
        using (var app = new App(folder, expectWindow: false))
        {
            Console.WriteLine($"      first start on a full disk: {(app.Window != 0 ? app.Status.Replace(folder, "…") : $"error box '{Win.Text(app.Dialog())}'")} | {Files(folder)}");
            if (isNew) Check("first start on a full disk opens (#28)", app.Window != 0, app.Window != 0 ? "window" : "error box");
            if (app.Window == 0) Win.Press(Keys.Enter);
        }
    }

    // Ends the app in the middle of a save, as a power cut would.
    static void Killed()
    {
        var folder = Folder("killed");
        var file = Path.Combine(folder, "planes.txt");
        var designs = JsonSerializer.Serialize(Enumerable.Range(1, 4000).Select(i => new { Name = $"Design {i:0000}", Attack = i, Defense = i, Agility = i, Speed = i }));
        int broken = 0, middle = 0, locks = 0, rounds = 12;
        var left = new List<string>();
        for (var round = 0; round < rounds; round++)
        {
            foreach (var old in Directory.GetFiles(folder).Where(name => Path.GetFileName(name).StartsWith("planes.txt.", StringComparison.Ordinal))) File.Delete(old);
            File.WriteAllText(file, designs);
            using var app = new App(folder);
            if (app.Window == 0) { Console.WriteLine($"      round {round}: error box '{Win.Text(app.Dialog())}'"); break; }
            app.Set("WingA/Name", $"Round {round}");
            var save = Win.Bounds(app.Find("Save"));
            var temporary = file + ".tmp";
            var length = new FileInfo(file).Length;
            // Main empties the file and fills it again. The fix writes a second file first.
            var caught = false;
            var watcher = new Thread(() =>
            {
                var watch = Stopwatch.StartNew();
                while (watch.ElapsedMilliseconds < 5000)
                {
                    if (File.Exists(temporary) || (new FileInfo(file) is { Exists: true } now && now.Length != length)) { caught = true; app.Kill(); return; }
                }
            });
            watcher.Start();
            Win.Click(save.Left + save.Width / 2, save.Top + save.Height / 2);
            watcher.Join();
            app.Kill();
            if (caught) middle++;
            left = [.. Directory.GetFiles(folder).Select(name => Path.GetFileName(name)!).Where(name => name.StartsWith("planes.txt.", StringComparison.Ordinal))];
            if (round == 0 || round == rounds - 1) Console.WriteLine($"      round {round}: {string.Join(", ", Directory.GetFiles(folder).Select(Path.GetFileName))}, .tmp there: {File.Exists(temporary)}");
            if (left.Contains("planes.txt.lock")) locks++;
            var saved = Saved(folder);
            var count = saved.Split("; ").Length;
            if (saved.StartsWith("broken", StringComparison.Ordinal) || count < 4000) broken++;
        }
        Console.WriteLine($"      {middle} of {rounds} caught during the save");
        if (isNew) Check("planes.txt after ending the app during a save (#22)", broken == 0 && middle > 0, $"broken {broken} times");
        else Console.WriteLine($"      planes.txt broken {broken} times");
        Console.WriteLine($"      left behind for the next start: {(left.Count == 0 ? "nothing" : string.Join(", ", left))}");
        if (isNew) Check("no lock file stays behind", locks == 0, $"{locks} of {rounds} times");
        using var last = new App(folder, expectWindow: false);
        if (isNew)
        {
            last.Set("WingA/Name", "After");
            Check("the next start and save work", last.Click("Save", 1500), "Designs saved. Load them from either wing.");
            Console.WriteLine($"      files after that: {Files(folder)}");
        }
        else if (last.Window == 0) Win.Press(Keys.Enter);
    }

    // OLD_EXE is the app from the latest release.
    // Windows on Arm keeps an x64 exe open for a moment after it has ended.
    static void Replace(string source, string target)
    {
        var watch = Stopwatch.StartNew();
        while (true)
        {
            try { File.Copy(source, target, overwrite: true); return; }
            catch (IOException e) when (watch.ElapsedMilliseconds < 60000)
            {
                Console.WriteLine($"      {watch.ElapsedMilliseconds} ms after the app ended: {e.Message.Replace(Path.GetDirectoryName(target)!, "…")}");
                Thread.Sleep(500);
            }
        }
    }

    static void Upgrade()
    {
        var release = Environment.GetEnvironmentVariable("OLD_EXE") ?? throw new InvalidOperationException("OLD_EXE is not set.");
        var folder = Folder("upgrade");
        var target = Path.Combine(folder, "AirCombatUI.exe");
        Replace(release, target);
        using (var app = new App(folder))
        {
            app.Set("WingA/Name", "Größe Ж 飛");
            app.Set("WingA/Speed", "1234.5");
            app.Set("WingB/Name", "Second");
            Check("the released version saves", app.Click("Save"), "Designs saved. Load them from either wing.");
        }
        var settings = File.ReadAllText(Path.Combine(folder, "defines.txt"));
        Replace(exe, target);
        using (var app = new App(folder))
        {
            Check("no notice after the update", app.Status, "Press Enter to compare the two wings.");
            Check("designs after the update", string.Join("; ", app.Designs("WingA")), "Load a design…; Größe Ж 飛; Second");
            app.Load("WingB", "Größe Ж 飛");
            Check("their stats", app.Stats("WingB"), "Größe Ж 飛 10 4 1234.5 100");
            app.Set("WingB/Name", "Third");
            Check("saving", app.Click("Save"), "Designs saved. Load them from either wing.");
        }
        Check("settings are the same file", File.ReadAllText(Path.Combine(folder, "defines.txt")) == settings, "unchanged");
        Replace(release, target);
        using (var app = new App(folder))
        {
            Check("the released version still reads the file", string.Join("; ", app.Designs("WingA")), "Load a design…; Größe Ж 飛; Second; Third");
        }
    }

    // What a screen reader gets for the damage, from Windows' own accessibility interface.
    static void Reader()
    {
        using var app = new App(Folder("reader"));
        app.Set("WingB/Defense", "123.44");
        app.Run();
        string Ask(string path) => Tool("powershell", "-NoProfile", "-Command", $"Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes; $e = [System.Windows.Automation.AutomationElement]::FromHandle([IntPtr]{app.Find(path)}); $e.Current.Name + ' (' + $e.Current.ControlType.ProgrammaticName + ')'");
        Check("damage for a screen reader (#31)", Ask("WingB/Damage"), "0 Damage to Wing B: 0.02430330525 (ControlType.Text)", "0 Damage to Wing B (ControlType.Text)");
        Check("a field for a screen reader", Ask("WingA/Radar"), "0 Wing A Radar (ControlType.Edit)");
        Check("a list for a screen reader", Ask("WingA/SavedDesigns"), "0 Wing A saved designs (ControlType.ComboBox)");
    }
}
