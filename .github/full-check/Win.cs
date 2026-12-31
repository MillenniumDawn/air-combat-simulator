using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

// Windows calls for driving another program with the real mouse and keyboard.
static class Win
{
    internal delegate bool EnumProc(nint window, nint data);
    [StructLayout(LayoutKind.Sequential)] internal struct Rect { public int Left, Top, Right, Bottom; public readonly int Width => Right - Left; public readonly int Height => Bottom - Top; }
    [StructLayout(LayoutKind.Sequential)] struct MouseInput { public int X, Y; public int Data; public uint Flags, Time; public nint Extra; }
    [StructLayout(LayoutKind.Sequential)] struct KeyInput { public ushort Key, Scan; public uint Flags, Time; public nint Extra; }
    [StructLayout(LayoutKind.Explicit)] struct InputUnion { [FieldOffset(0)] public MouseInput Mouse; [FieldOffset(0)] public KeyInput Keyboard; }
    [StructLayout(LayoutKind.Sequential)] struct Input { public uint Type; public InputUnion Data; }

    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc callback, nint data);
    [DllImport("user32.dll")] static extern bool EnumChildWindows(nint parent, EnumProc callback, nint data);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll")] internal static extern bool IsWindow(nint window);
    [DllImport("user32.dll")] internal static extern bool IsWindowEnabled(nint window);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint window, out uint process);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(nint window, StringBuilder text, int size);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SendMessageW")] static extern nint SendText(nint window, uint message, nint w, StringBuilder text);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SendMessageW")] static extern nint SendString(nint window, uint message, nint w, string text);
    [DllImport("user32.dll", EntryPoint = "SendMessageW")] internal static extern nint Send(nint window, uint message, nint w, nint l);
    [DllImport("user32.dll", EntryPoint = "PostMessageW")] internal static extern bool Post(nint window, uint message, nint w, nint l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessageW(string name);
    [DllImport("user32.dll")] internal static extern bool GetWindowRect(nint window, out Rect rect);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint count, Input[] inputs, int size);
    [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(nint window);
    [DllImport("user32.dll")] internal static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] internal static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] internal static extern int GetDlgCtrlID(nint window);
    [DllImport("user32.dll")] internal static extern uint GetDpiForWindow(nint window);
    [DllImport("user32.dll")] internal static extern bool SetProcessDpiAwarenessContext(nint context);
    [DllImport("user32.dll")] internal static extern nint WindowFromPoint(System.Drawing.Point point);
    [DllImport("user32.dll")] internal static extern nint GetAncestor(nint window, uint kind);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out System.Drawing.Point point);
    [DllImport("user32.dll", SetLastError = true)] static extern nint OpenInputDesktop(uint flags, bool inherit, uint access);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetUserObjectInformationW(nint handle, int index, StringBuilder text, int size, out int needed);

    // Why real input may not arrive: the desktop that has the input, and what lies in front of a point.
    internal static string Describe(int x, int y)
    {
        var desktop = OpenInputDesktop(0, false, 0x0101);
        var error = Marshal.GetLastWin32Error();
        var name = new StringBuilder(256);
        if (desktop != 0) GetUserObjectInformationW(desktop, 2, name, 512, out _);
        SetCursorPos(x, y);
        Thread.Sleep(50);
        GetCursorPos(out var pointer);
        var input = new Input { Type = 0 };
        input.Data.Mouse.Flags = 1;
        var sent = SendInput(1, [input], Marshal.SizeOf<Input>());
        var sendError = Marshal.GetLastWin32Error();
        var front = GetAncestor(WindowFromPoint(new System.Drawing.Point(x, y)), 2);
        return $"input desktop '{name}' (error {(desktop == 0 ? error : 0)}), pointer set to {x},{y} and is at {pointer.X},{pointer.Y}, sent {sent} (error {(sent == 0 ? sendError : 0)}), in front there: {Who(front)}, foreground: {Who(GetForegroundWindow())}";
    }

    internal static string Who(nint window)
    {
        if (window == 0) return "nothing";
        GetWindowThreadProcessId(window, out var id);
        string program;
        try { program = Process.GetProcessById((int)id).ProcessName; } catch (ArgumentException) { program = "?"; }
        var box = Bounds(window);
        return $"{program} {Class(window)} '{Text(window)}' {box.Width}x{box.Height} at {box.Left},{box.Top}";
    }

    internal static List<nint> AllVisible()
    {
        var found = new List<nint>();
        EnumWindows((window, _) => { if (IsWindowVisible(window) && Bounds(window).Width > 0) found.Add(window); return true; }, 0);
        return found;
    }
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] internal static extern bool SystemParameters(uint action, int value, ref int result, uint flags);
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] internal static extern bool SystemParametersSet(uint action, int value, nint result, uint flags);
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint thread, ref GuiThread info);
    [StructLayout(LayoutKind.Sequential)] struct GuiThread { public int Size, Flags; public nint Active, Focus, Capture, Menu, Move, Caret; public Rect CaretRect; }
    [DllImport("kernel32.dll", SetLastError = true)] static extern nint OpenProcess(uint access, bool inherit, uint process);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(nint handle);
    [DllImport("kernel32.dll")] static extern nint VirtualAllocEx(nint process, nint address, nint size, uint type, uint protect);
    [DllImport("kernel32.dll")] static extern bool VirtualFreeEx(nint process, nint address, nint size, uint type);
    [DllImport("kernel32.dll")] static extern bool ReadProcessMemory(nint process, nint address, byte[] buffer, nint size, out nint read);

    static readonly uint GetControlName = RegisterWindowMessageW("WM_GETCONTROLNAME");

    internal static List<nint> TopWindows(int process)
    {
        var found = new List<nint>();
        EnumWindows((window, _) =>
        {
            GetWindowThreadProcessId(window, out var owner);
            if (owner == process && IsWindowVisible(window)) found.Add(window);
            return true;
        }, 0);
        return found;
    }

    internal static List<nint> Children(nint parent)
    {
        var found = new List<nint>();
        EnumChildWindows(parent, (window, _) => { found.Add(window); return true; }, 0);
        return found;
    }

    internal static string Class(nint window)
    {
        var text = new StringBuilder(256);
        GetClassNameW(window, text, 256);
        return text.ToString();
    }

    internal static string Text(nint window)
    {
        var size = (int)Send(window, 0x000E, 0, 0) + 1;
        var text = new StringBuilder(Math.Max(size, 1024));
        SendText(window, 0x000D, text.Capacity, text);
        return text.ToString();
    }

    internal static void SetText(nint window, string text) => SendString(window, 0x000C, 0, text);

    // Windows Forms answers this message with the control's Name.
    internal static string Name(nint window)
    {
        GetWindowThreadProcessId(window, out var id);
        var process = OpenProcess(0x0438, false, id);
        if (process == 0) return "";
        var memory = VirtualAllocEx(process, 0, 1024, 0x3000, 4);
        try
        {
            if (Send(window, GetControlName, 512, memory) <= 0) return "";
            var bytes = new byte[1024];
            ReadProcessMemory(process, memory, bytes, 1024, out _);
            return Encoding.Unicode.GetString(bytes).Split('\0')[0];
        }
        finally
        {
            VirtualFreeEx(process, memory, 0, 0x8000);
            CloseHandle(process);
        }
    }

    internal static string Item(nint combo, int index)
    {
        var text = new StringBuilder((int)Send(combo, 0x0149, index, 0) + 1);
        SendText(combo, 0x0148, index, text);
        return text.ToString();
    }

    internal static nint Focus(nint window)
    {
        var info = new GuiThread { Size = Marshal.SizeOf<GuiThread>() };
        GetGUIThreadInfo(GetWindowThreadProcessId(window, out _), ref info);
        return info.Focus;
    }

    internal static Rect Bounds(nint window)
    {
        GetWindowRect(window, out var rect);
        return rect;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct ComboInfo { public int Size; public Rect Item, Button; public int State; public nint Combo, Edit, List; }
    [DllImport("user32.dll")] internal static extern bool GetComboBoxInfo(nint combo, ref ComboInfo info);

    internal static void Move(int x, int y)
    {
        SetCursorPos(x, y);
        // A real move as well, so the window under the pointer hears of it.
        Mouse(0x0001, 1); Mouse(0x0001, -1);
        Thread.Sleep(40);
    }

    static void Mouse(uint flags, int data)
    {
        var input = new Input { Type = 0 };
        input.Data.Mouse.Flags = flags;
        if (flags == 0x0001) input.Data.Mouse.X = data; else input.Data.Mouse.Data = data;
        SendInput(1, [input], Marshal.SizeOf<Input>());
    }

    internal static void Click(int x, int y)
    {
        Move(x, y);
        Mouse(0x0002, 0); Thread.Sleep(30); Mouse(0x0004, 0);
        Thread.Sleep(120);
    }

    internal static void Click(nint window)
    {
        var box = Bounds(window);
        Click(box.Left + box.Width / 2, box.Top + box.Height / 2);
    }

    internal static void Wheel(int notches)
    {
        for (var i = 0; i < Math.Abs(notches); i++) { Mouse(0x0800, 120 * Math.Sign(notches)); Thread.Sleep(60); }
        Thread.Sleep(150);
    }

    static void Key(ushort key, ushort scan, uint flags)
    {
        var input = new Input { Type = 1 };
        input.Data.Keyboard.Key = key;
        input.Data.Keyboard.Scan = scan;
        input.Data.Keyboard.Flags = flags;
        SendInput(1, [input], Marshal.SizeOf<Input>());
    }

    internal static void Press(Keys key, Keys modifier = Keys.None)
    {
        if (modifier != Keys.None) Key((ushort)modifier, 0, 0);
        // The arrow keys count as extended keys.
        var extended = key is Keys.Up or Keys.Down or Keys.Left or Keys.Right or Keys.Home or Keys.End ? 1u : 0u;
        Key((ushort)key, 0, extended);
        Key((ushort)key, 0, extended | 2);
        if (modifier != Keys.None) Key((ushort)modifier, 0, 2);
        Thread.Sleep(30);
    }

    internal static void Type(string text)
    {
        foreach (var letter in text) { Key(0, letter, 4); Key(0, letter, 6); Thread.Sleep(4); }
        Thread.Sleep(60);
    }

    internal static void Shot(string path, Rect? area = null)
    {
        var screen = Screen.PrimaryScreen!.Bounds;
        var box = area is Rect r ? Rectangle.Intersect(screen, new Rectangle(r.Left, r.Top, r.Width, r.Height)) : screen;
        if (box.Width <= 0 || box.Height <= 0) return;
        using var picture = new Bitmap(box.Width, box.Height);
        using (var graphics = Graphics.FromImage(picture)) graphics.CopyFromScreen(box.Location, Point.Empty, box.Size);
        picture.Save(path, ImageFormat.Png);
    }

    internal static bool Wait(Func<bool> condition, int milliseconds = 5000)
    {
        var watch = Stopwatch.StartNew();
        while (!condition())
        {
            if (watch.ElapsedMilliseconds > milliseconds) return false;
            Thread.Sleep(20);
        }
        return true;
    }
}
