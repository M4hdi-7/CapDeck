using System.Diagnostics;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Text;

namespace CapDeck;

/// <summary>
/// Spots a game in front: Windows' own "full-screen Direct3D" signal, a process on your game list,
/// or any other window covering its whole monitor (borderless fullscreen). Checked every 5 s while a phone is connected.
/// A maximized app isn't a game, even when it covers the whole monitor (a monitor without a taskbar, or an auto-hiding taskbar).
/// </summary>
static class Game
{
    // Full-screen windows that aren't games.
    static readonly HashSet<string> NotGames = new(StringComparer.OrdinalIgnoreCase)
    {
        "explorer", "brave", "chrome", "msedge", "firefox", "Code", "ms-teams", "Teams", "Spotify", "vlc",
        "ApplicationFrameHost", "SearchHost", "StartMenuExperienceHost", "ShellExperienceHost", "LockApp", "TextInputHost", "CapDeck",
    };

    static uint _lastPid;
    static string _lastName = "";

    public static bool InFront(IReadOnlyCollection<string> gameProcesses)
    {
        try
        {
            if (SHQueryUserNotificationState(out int state) == 0 && state == 3 /* QUNS_RUNNING_D3D_FULL_SCREEN */) return true;

            var h = Native.GetForegroundWindow();
            if (h == IntPtr.Zero) return false;
            Native.GetWindowThreadProcessId(h, out uint pid);
            var name = ProcessName(pid);
            if (name == null) return false;
            if (gameProcesses.Contains(name, StringComparer.OrdinalIgnoreCase)) return true;
            if (NotGames.Contains(name)) return false;
            return CoversMonitor(h);
        }
        catch { return false; }
    }

    static string? ProcessName(uint pid)
    {
        if (pid == _lastPid) return _lastName;
        try
        {
            using var p = Process.GetProcessById((int)pid);
            _lastPid = pid;
            _lastName = p.ProcessName;
            return _lastName;
        }
        catch { return null; }
    }

    static bool CoversMonitor(IntPtr h)
    {
        var cls = new StringBuilder(64);
        GetClassName(h, cls, cls.Capacity);
        if (cls.ToString() is "Progman" or "WorkerW") return false; // the desktop
        // A maximized window reaches past every edge of a monitor with no taskbar on it, but it's an ordinary app.
        // Borderless fullscreen games are neither maximized nor have a title bar.
        if (IsZoomed(h) || (GetWindowLong(h, -16 /* GWL_STYLE */) & WS_CAPTION) == WS_CAPTION) return false;
        if (!GetWindowRect(h, out var r)) return false;
        var mon = MonitorFromWindow(h, 2 /* nearest */);
        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (!GetMonitorInfo(mon, ref info)) return false;
        var m = info.rcMonitor;
        return r.Left <= m.Left && r.Top <= m.Top && r.Right >= m.Right && r.Bottom >= m.Bottom;
    }

    const int WS_CAPTION = 0x00C00000;

    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public uint dwFlags; }
    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);
    [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr mon, ref MONITORINFO info);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder name, int max);
}

static class Memory
{
    [DllImport("psapi.dll")] static extern bool EmptyWorkingSet(IntPtr process);

    /// <summary>Hands unused memory back to Windows: a compacting GC, then the working set is trimmed.</summary>
    public static void Trim(string why)
    {
        try
        {
            long before;
            using (var p = Process.GetCurrentProcess()) before = p.WorkingSet64;
            GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(2, GCCollectionMode.Aggressive, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
            EmptyWorkingSet(Native.GetCurrentProcess());
            using (var p = Process.GetCurrentProcess())
                Log.Write($"Memory trimmed ({why}): working set {before / 1048576} MB -> {p.WorkingSet64 / 1048576} MB, private {p.PrivateMemorySize64 / 1048576} MB");
        }
        catch (Exception ex) { Log.Write("Trim failed: " + ex.Message); }
    }
}
