using System.Diagnostics;
using System.Runtime.InteropServices;

namespace CapDeck;

/// <summary>Runs a button's action and returns the short confirmation shown on the phone.</summary>
static class Actions
{
    public static string Run(Button b)
    {
        var a = b.Action;
        string name = b.Label.Length > 0 ? b.Label : "it";
        try
        {
            switch (a.Type)
            {
                case "app": return RunApp(b, name);
                case "open": Open(a.Target!, a.Args); return $"Opening {name}";
                case "keys": Keyboard.Send(a.Keys!); return name;
                case "system": return RunSystem(a.Cmd, name);
                case "audiooutput": return CycleOutput(a.Devices);
                case "type": return "Use the keyboard sheet on the phone";
                case "mic": return ToggleMic();
                case "teams": return Teams.Run(a.Cmd!);
                case "game": return "Game mode is handled by the server"; // never reached: Server intercepts it
                case "stat":
                    if (Stats.TapTarget(a.Stat) is not { } target) return name;
                    Open(target, null);
                    return $"Opening {(a.Stat is "cpu" or "ram" ? "Task Manager" : "Settings")}";
            }
            return "Unknown action";
        }
        catch (Exception ex)
        {
            Log.Write($"Action '{b.Label}' failed: {ex}");
            return $"Couldn't run {name}";
        }
    }

    static string RunApp(Button b, string name)
    {
        var a = b.Action;
        if (a.Focus && b.ProcessName != null && Windows.TryFocus(b.ProcessName)) return $"Switched to {name}";

        if (a.Aumid != null)
        {
            Power.Launch(new ProcessStartInfo("explorer.exe", @"shell:AppsFolder\" + a.Aumid) { UseShellExecute = false });
        }
        else
        {
            var path = Environment.ExpandEnvironmentVariables(a.Path!);
            if (!File.Exists(path)) return $"{name} not found";
            Power.Launch(new ProcessStartInfo(path)
            {
                UseShellExecute = true,
                Arguments = a.Args ?? "",
                WorkingDirectory = Path.GetDirectoryName(path) ?? "",
            });
        }
        return $"Opening {name}";
    }

    static void Open(string target, string? args)
    {
        target = Environment.ExpandEnvironmentVariables(target);
        // shell: folders (Downloads, Documents...) open through Explorer.
        if (target.StartsWith("shell:", StringComparison.OrdinalIgnoreCase))
            Power.Launch(new ProcessStartInfo("explorer.exe", target) { UseShellExecute = false });
        else
            Power.Launch(new ProcessStartInfo(target) { UseShellExecute = true, Arguments = args ?? "" });
    }

    /// <summary>Switches to the next output. With a device list, only those (in that order); otherwise every active output.</summary>
    public static string CycleOutput(string[]? filter)
    {
        var all = Audio.Outputs();
        if (all.Count == 0) return "No audio outputs found";
        var candidates = filter is { Length: > 0 }
            ? filter.Select(f => all.FirstOrDefault(o => o.Name.Contains(f, StringComparison.OrdinalIgnoreCase)))
                    .OfType<Audio.Output>().DistinctBy(o => o.Id).ToList()
            : all;
        if (candidates.Count == 0) return "None of the listed outputs is connected";

        int current = candidates.FindIndex(o => o.IsDefault);
        var next = candidates[(current + 1) % candidates.Count];
        if (next.IsDefault) return "Only one output available";
        return Audio.SetDefaultOutput(next.Id) ? "Output: " + Audio.ShortName(next, all) : "Couldn't switch output";
    }

    /// <summary>Mutes every microphone for all of Windows, or unmutes them. Teams keeps showing its own mic icon as on.</summary>
    static string ToggleMic()
    {
        var muted = Audio.MicMuted();
        if (muted == null) return "No microphone found";
        bool target = !muted.Value;
        if (!Audio.SetMicMuted(target)) return "Couldn't change the mic";
        return target ? "Mic muted" : "Mic on";
    }

    /// <summary>Types text into whatever has focus on the laptop.</summary>
    public static string TypeText(string text)
    {
        Keyboard.Type(text);
        return "Typed on laptop";
    }

    static string RunSystem(string? cmd, string name)
    {
        switch (cmd?.ToLowerInvariant())
        {
            case "lock":
                Native.LockWorkStation();
                return "Laptop locked";
            case "displayoff":
                // HWND_BROADCAST, WM_SYSCOMMAND, SC_MONITORPOWER, 2 = off. Moving the mouse turns it back on.
                Native.PostMessage(new IntPtr(0xFFFF), 0x0112, new IntPtr(0xF170), new IntPtr(2));
                return "Display off";
        }
        return $"Unknown system command \"{cmd}\"";
    }
}

static class Windows
{
    /// <summary>Brings an existing window of the process to the front. False if it has no visible main window.</summary>
    public static bool TryFocus(string processName)
    {
        foreach (var p in Process.GetProcessesByName(processName))
        {
            using (p)
            {
                IntPtr h;
                try { h = p.MainWindowHandle; } catch { continue; }
                if (h == IntPtr.Zero) continue;
                if (Native.IsIconic(h)) Native.ShowWindow(h, Native.SW_RESTORE);
                Foreground(h);
                return true;
            }
        }
        return false;
    }

    public static void Foreground(IntPtr h)
    {
        // Windows only lets the process that owns the foreground (or received the last input) change it.
        // Borrowing the foreground thread's input state is the standard workaround.
        var fg = Native.GetForegroundWindow();
        uint fgThread = Native.GetWindowThreadProcessId(fg, out _);
        uint me = Native.GetCurrentThreadId();
        bool attached = fgThread != 0 && fgThread != me && Native.AttachThreadInput(me, fgThread, true);
        try
        {
            Native.BringWindowToTop(h);
            Native.SetForegroundWindow(h);
        }
        finally
        {
            if (attached) Native.AttachThreadInput(me, fgThread, false);
        }
        if (Native.GetForegroundWindow() != h)
        {
            // Fallback: a synthetic Alt tap counts as our input, which unlocks SetForegroundWindow.
            Keyboard.Tap(0x12);
            Native.SetForegroundWindow(h);
        }
    }

    /// <summary>Names of all running processes, for the running LEDs.</summary>
    public static HashSet<string> RunningProcessNames()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in Process.GetProcesses())
        {
            using (p)
            {
                try { set.Add(p.ProcessName); } catch { }
            }
        }
        return set;
    }
}

static class Keyboard
{
    static readonly Dictionary<string, (ushort vk, bool ext)> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ctrl"] = (0x11, false), ["control"] = (0x11, false), ["shift"] = (0x10, false), ["alt"] = (0x12, false),
        ["win"] = (0x5B, true), ["windows"] = (0x5B, true),
        ["enter"] = (0x0D, false), ["return"] = (0x0D, false), ["esc"] = (0x1B, false), ["escape"] = (0x1B, false),
        ["tab"] = (0x09, false), ["space"] = (0x20, false), ["backspace"] = (0x08, false),
        ["delete"] = (0x2E, true), ["del"] = (0x2E, true), ["insert"] = (0x2D, true),
        ["home"] = (0x24, true), ["end"] = (0x23, true), ["pageup"] = (0x21, true), ["pagedown"] = (0x22, true),
        ["up"] = (0x26, true), ["down"] = (0x28, true), ["left"] = (0x25, true), ["right"] = (0x27, true),
        ["printscreen"] = (0x2C, true),
        ["volumeup"] = (0xAF, true), ["volumedown"] = (0xAE, true), ["volumemute"] = (0xAD, true),
        ["playpause"] = (0xB3, true), ["nexttrack"] = (0xB0, true), ["prevtrack"] = (0xB1, true),
    };

    /// <summary>Sends a combination like "Win+Shift+S": presses each key in order, releases in reverse.</summary>
    public static void Send(string combo)
    {
        var keys = combo.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Parse).ToList();
        var inputs = new List<Native.INPUT>();
        foreach (var k in keys) inputs.Add(Key(k.vk, k.ext, up: false));
        for (int i = keys.Count - 1; i >= 0; i--) inputs.Add(Key(keys[i].vk, keys[i].ext, up: true));
        Native.SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf<Native.INPUT>());
    }

    /// <summary>
    /// Types text as Unicode keystrokes, so any language works (Arabic included) regardless of the keyboard layout.
    /// Newlines become Enter, tabs become Tab. Sent in small batches so slow apps keep up.
    /// </summary>
    public static void Type(string text)
    {
        const uint KEYEVENTF_UNICODE = 0x4;
        var batch = new List<Native.INPUT>();
        int size = Marshal.SizeOf<Native.INPUT>();

        void Flush()
        {
            if (batch.Count == 0) return;
            Native.SendInput((uint)batch.Count, batch.ToArray(), size);
            batch.Clear();
            Thread.Sleep(8);
        }

        foreach (char c in text.Replace("\r\n", "\n"))
        {
            if (c == '\n') { batch.Add(Key(0x0D, false, false)); batch.Add(Key(0x0D, false, true)); }
            else if (c == '\t') { batch.Add(Key(0x09, false, false)); batch.Add(Key(0x09, false, true)); }
            else
            {
                foreach (bool up in new[] { false, true })
                {
                    batch.Add(new Native.INPUT
                    {
                        type = Native.INPUT_KEYBOARD,
                        U = new Native.InputUnion { ki = new Native.KEYBDINPUT { wScan = c, dwFlags = KEYEVENTF_UNICODE | (up ? Native.KEYEVENTF_KEYUP : 0) } },
                    });
                }
            }
            if (batch.Count >= 64) Flush();
        }
        Flush();
    }

    /// <summary>A numpad key as the real numpad sends it, so Excel and games see the numpad (whatever NumLock says).</summary>
    public static void Numpad(string key)
    {
        (ushort vk, bool ext) = key switch
        {
            "/" => ((ushort)0x6F, true),   // numpad divide is an extended key
            "*" => ((ushort)0x6A, false),
            "-" => ((ushort)0x6D, false),
            "+" => ((ushort)0x6B, false),
            "." => ((ushort)0x6E, false),
            "Enter" => ((ushort)0x0D, true), // numpad Enter = extended Enter
            "Back" => ((ushort)0x08, false),
            _ when key.Length == 1 && key[0] is >= '0' and <= '9' => ((ushort)(0x60 + key[0] - '0'), false),
            _ => throw new FormatException("Not a numpad key: " + key),
        };
        Native.SendInput(2, new[] { Key(vk, ext, false), Key(vk, ext, true) }, Marshal.SizeOf<Native.INPUT>());
    }

    public static void Tap(ushort vk)
    {
        var inputs = new[] { Key(vk, false, false), Key(vk, false, true) };
        Native.SendInput(2, inputs, Marshal.SizeOf<Native.INPUT>());
    }

    static (ushort vk, bool ext) Parse(string name)
    {
        if (Names.TryGetValue(name, out var k)) return k;
        if (name.Length == 1 && char.IsAsciiLetterOrDigit(name[0])) return (char.ToUpperInvariant(name[0]), false);
        if (name.Length is 2 or 3 && (name[0] is 'F' or 'f') && int.TryParse(name.AsSpan(1), out int n) && n is >= 1 and <= 24)
            return ((ushort)(0x70 + n - 1), false);
        throw new FormatException($"Unknown key \"{name}\"");
    }

    static Native.INPUT Key(ushort vk, bool ext, bool up) => new()
    {
        type = Native.INPUT_KEYBOARD,
        U = new Native.InputUnion
        {
            ki = new Native.KEYBDINPUT
            {
                wVk = vk,
                dwFlags = (ext ? Native.KEYEVENTF_EXTENDEDKEY : 0) | (up ? Native.KEYEVENTF_KEYUP : 0),
            }
        }
    };
}
