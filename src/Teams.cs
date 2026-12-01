using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace CapDeck;

/// <summary>
/// Teams control without its local API (many organisations block it): Teams' own keyboard shortcuts,
/// sent to the Teams window, after which focus goes back to whatever you were using.
/// </summary>
static class Teams
{
    public static readonly string[] ProcessNames = { "ms-teams", "Teams" };

    static readonly Dictionary<string, (string keys, string done)> Commands = new(StringComparer.OrdinalIgnoreCase)
    {
        ["mute"] = ("Ctrl+Shift+M", "Teams mute toggled"),
        ["camera"] = ("Ctrl+Shift+O", "Camera toggled"),
        ["hand"] = ("Ctrl+Shift+K", "Hand raised or lowered"),
        ["leave"] = ("Ctrl+Shift+H", "Left the call"),
    };

    public static bool InCall() => Audio.IsUsingMic(ProcessNames);

    public static string Run(string cmd)
    {
        if (!Commands.TryGetValue(cmd, out var c)) return "Unknown Teams command";
        if (!InCall()) return "No Teams call right now";
        var window = FindWindow();
        if (window == IntPtr.Zero) return "Couldn't find the Teams window";

        var previous = Native.GetForegroundWindow();
        Windows.Foreground(window);
        Thread.Sleep(120); // let Teams take focus before the keys arrive
        Keyboard.Send(c.keys);
        Thread.Sleep(80);
        if (previous != IntPtr.Zero && previous != window) Windows.Foreground(previous);
        return c.done;
    }

    /// <summary>The top-most visible Teams window. During a call that's normally the meeting window.</summary>
    static IntPtr FindWindow()
    {
        var pids = new HashSet<uint>();
        foreach (var name in ProcessNames)
            foreach (var p in Process.GetProcessesByName(name))
                using (p) pids.Add((uint)p.Id);
        if (pids.Count == 0) return IntPtr.Zero;

        IntPtr found = IntPtr.Zero;
        EnumWindows((h, _) =>
        {
            if (!IsWindowVisible(h)) return true;
            GetWindowThreadProcessId(h, out uint pid);
            if (!pids.Contains(pid)) return true;
            if ((GetWindowLong(h, -20 /* GWL_EXSTYLE */) & 0x80 /* WS_EX_TOOLWINDOW */) != 0) return true;
            if (GetWindowTextLength(h) == 0) return true;
            GetWindowRect(h, out var r);
            if (r.Right - r.Left < 200 || r.Bottom - r.Top < 150) return true; // skip toasts and tiny helper windows
            found = h;
            return false; // EnumWindows goes top to bottom: the first match is the front-most
        }, IntPtr.Zero);
        return found;
    }

    delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc proc, IntPtr lParam);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hWnd, int index);
    [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr hWnd);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
}
