using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace CapDeck;

/// <summary>
/// Which app is in front, reported by Windows as it changes (a WinEvent hook on the tray thread: no polling).
/// Pages can follow apps, so the phone switches to the Code page when VS Code comes to the front.
/// </summary>
static class Focus
{
    /// <summary>Process name of the app in front, e.g. "Code" or "chrome". Empty until the first change.</summary>
    public static string Current { get; private set; } = "";
    public static event Action<string>? Changed;

    // Pop-ups that come and go in front of the real app: Start, search, Alt+Tab, the lock screen, us.
    static readonly HashSet<string> Passing = new(StringComparer.OrdinalIgnoreCase)
    {
        "SearchHost", "StartMenuExperienceHost", "ShellExperienceHost", "LockApp", "CapDeck", "ShellHost", "TextInputHost",
    };

    static WinEventProc? _proc; // kept alive: Windows holds a pointer to it
    static IntPtr _hook;
    static uint _lastPid;
    static string _lastName = "";

    /// <summary>Starts listening. Must run on a thread with a message loop (the tray's).</summary>
    public static void Watch()
    {
        _proc = OnEvent;
        _hook = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, IntPtr.Zero, _proc, 0, 0,
            WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);
        if (_hook == IntPtr.Zero) Log.Write("Focus: couldn't watch the foreground window");
        Update(GetForegroundWindow());
    }

    static void OnEvent(IntPtr hook, uint ev, IntPtr hwnd, int idObject, int idChild, uint thread, uint time) => Update(hwnd);

    static void Update(IntPtr hwnd)
    {
        try
        {
            var name = AppOf(hwnd);
            if (string.IsNullOrEmpty(name) || Passing.Contains(name) || name == Current) return;
            Current = name;
            Changed?.Invoke(name);
        }
        catch (Exception ex) { Log.Write("Focus: " + ex.Message); }
    }

    /// <summary>The process behind a window. Store apps live inside ApplicationFrameHost; look at the hosted window.</summary>
    static string? AppOf(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return null;
        GetWindowThreadProcessId(hwnd, out uint pid);
        var name = NameOf(pid);
        if (name != "ApplicationFrameHost") return name;
        string? inner = null;
        EnumChildWindows(hwnd, (child, _) =>
        {
            GetWindowThreadProcessId(child, out uint cpid);
            if (cpid == pid) return true;
            inner = NameOf(cpid);
            return false;
        }, IntPtr.Zero);
        return inner ?? name;
    }

    static readonly object NameLock = new();

    static string? NameOf(uint pid)
    {
        lock (NameLock)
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
    }

    /// <summary>Apps with a window open right now, for the editor's "show this page when…" picker.</summary>
    public static string WindowsJson()
    {
        var seen = new Dictionary<string, (string name, string? path)>(StringComparer.OrdinalIgnoreCase);
        EnumWindows((h, _) =>
        {
            if (!IsWindowVisible(h) || GetWindow(h, GW_OWNER) != IntPtr.Zero || GetWindowTextLength(h) == 0) return true;
            if ((GetWindowLong(h, GWL_EXSTYLE) & WS_EX_TOOLWINDOW) != 0) return true;
            var proc = AppOf(h);
            if (proc == null || seen.ContainsKey(proc) || Passing.Contains(proc) || proc is "explorer" or "TextInputHost") return true;
            string name = proc;
            string? path = null;
            try
            {
                GetWindowThreadProcessId(h, out uint pid);
                using var p = Process.GetProcessById((int)pid);
                path = p.MainModule?.FileName;
                if (path != null)
                {
                    var desc = FileVersionInfo.GetVersionInfo(path).FileDescription;
                    if (!string.IsNullOrWhiteSpace(desc)) name = desc.Trim();
                }
            }
            catch { } // elevated or protected processes can't be inspected: keep the process name
            seen[proc] = (name, proc.Equals(NameOfPath(path), StringComparison.OrdinalIgnoreCase) ? path : null);
            return true;
        }, IntPtr.Zero);

        using var ms = new MemoryStream();
        using (var j = new Utf8JsonWriter(ms))
        {
            j.WriteStartArray();
            foreach (var (proc, (name, path)) in seen.OrderBy(x => x.Value.name, StringComparer.OrdinalIgnoreCase))
            {
                j.WriteStartObject();
                j.WriteString("process", proc);
                j.WriteString("name", name);
                if (path != null) j.WriteString("path", path);
                j.WriteEndObject();
            }
            j.WriteEndArray();
        }
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    static string? NameOfPath(string? path) => path == null ? null : Path.GetFileNameWithoutExtension(path);

    const uint EVENT_SYSTEM_FOREGROUND = 3, WINEVENT_OUTOFCONTEXT = 0, WINEVENT_SKIPOWNPROCESS = 2, GW_OWNER = 4;
    const int GWL_EXSTYLE = -20, WS_EX_TOOLWINDOW = 0x80;

    delegate void WinEventProc(IntPtr hook, uint ev, IntPtr hwnd, int idObject, int idChild, uint thread, uint time);
    delegate bool EnumProc(IntPtr hwnd, IntPtr lParam);

    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr hmod, WinEventProc proc, uint pid, uint tid, uint flags);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr parent, EnumProc proc, IntPtr lParam);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc proc, IntPtr lParam);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd, uint cmd);
    [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr hwnd);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd, int index);
}
