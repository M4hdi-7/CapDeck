using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CapDeck;

static class Paths
{
    public static readonly string AppDir = AppContext.BaseDirectory;
    public static readonly string Data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CapDeck");
    public static string Deck => Path.Combine(Data, "deck.json");
    public static string DefaultDeck => Path.Combine(AppDir, "deck.default.json");
    public static string Settings => Path.Combine(Data, "settings.json");
    public static string IconCache => Path.Combine(Data, "icons");
    public static string CoverCache => Path.Combine(Data, "spotify-covers");
    public static string Web => Path.Combine(AppDir, "web");
    public static string Log => Path.Combine(Data, "capdeck.log");

    /// <summary>
    /// CapDeck used to be called PhoneDeck. On the first start after the rename, its folder (settings with the pairing
    /// key, buttons, Spotify login, caches) moves to the new name, so a paired phone keeps working.
    /// </summary>
    public static void MoveFromOldName()
    {
        var old = Path.Combine(Path.GetDirectoryName(Data)!, "PhoneDeck");
        if (Directory.Exists(Data) || !Directory.Exists(old)) return;
        try { Directory.Move(old, Data); }
        catch
        {
            // Something still holds a file open (an old copy running): copy instead and leave the old folder.
            foreach (var file in Directory.EnumerateFiles(old, "*", SearchOption.AllDirectories))
            {
                var to = Path.Combine(Data, Path.GetRelativePath(old, file));
                try { Directory.CreateDirectory(Path.GetDirectoryName(to)!); File.Copy(file, to, overwrite: false); } catch { }
            }
        }
        var oldLog = Path.Combine(Data, "phonedeck.log");
        try { if (File.Exists(oldLog)) File.Move(oldLog, Log); } catch { }
    }
}

static class Log
{
    static readonly object Lock = new();

    public static void Init()
    {
        try
        {
            var f = new FileInfo(Paths.Log);
            if (f.Exists && f.Length > 256 * 1024) f.Delete();
        }
        catch { }
        Write($"CapDeck {typeof(Log).Assembly.GetName().Version} starting");
    }

    public static void Write(string line)
    {
        try
        {
            lock (Lock) File.AppendAllText(Paths.Log, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {line}{Environment.NewLine}");
        }
        catch { }
    }
}

/// <summary>Pairing key and port, kept in %APPDATA%\CapDeck\settings.json.</summary>
sealed class Settings
{
    public string Key { get; private set; } = "";
    public int Port { get; private set; } = 8787;

    /// <summary>The tray's "Show Claude panel on phone" tick; null until it's first changed.</summary>
    bool? _claudePanel;

    /// <summary>Show the Claude card on the phone. Until the tray tick is changed: only if Claude Code is on this PC.</summary>
    public bool ClaudePanel => _claudePanel ?? Directory.Exists(ClaudeSetup.Dir);

    public void SetClaudePanel(bool on)
    {
        _claudePanel = on;
        Save();
    }

    /// <summary>The tray's "Show Codex panel on phone" tick; null until it's first changed.</summary>
    bool? _codexPanel;

    /// <summary>Show the Codex card on the phone. Until the tray tick is changed: only if Codex is on this PC.</summary>
    public bool CodexPanel => _codexPanel ?? Directory.Exists(Codex.Dir);

    public void SetCodexPanel(bool on)
    {
        _codexPanel = on;
        Save();
    }

    /// <summary>Game mode: "auto" (follows the game detector), "on" (always) or "off" (never). Set from the phone key or the tray.</summary>
    public string GameMode { get; private set; } = "auto";

    public static bool IsGameMode(string? mode) => mode is "auto" or "on" or "off";

    public void SetGameMode(string mode)
    {
        if (!IsGameMode(mode) || mode == GameMode) return;
        GameMode = mode;
        Save();
    }

    public static Settings Load()
    {
        var s = new Settings();
        try
        {
            if (File.Exists(Paths.Settings))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(Paths.Settings));
                var r = doc.RootElement;
                if (r.TryGetProperty("key", out var k)) s.Key = k.GetString() ?? "";
                if (r.TryGetProperty("port", out var p) && p.TryGetInt32(out var port) && port is > 0 and < 65536) s.Port = port;
                if (r.TryGetProperty("claudePanel", out var cp) && cp.ValueKind is JsonValueKind.True or JsonValueKind.False) s._claudePanel = cp.GetBoolean();
                if (r.TryGetProperty("codexPanel", out var xp) && xp.ValueKind is JsonValueKind.True or JsonValueKind.False) s._codexPanel = xp.GetBoolean();
                if (r.TryGetProperty("gameMode", out var gm) && gm.ValueKind == JsonValueKind.String && IsGameMode(gm.GetString())) s.GameMode = gm.GetString()!;
            }
        }
        catch (Exception ex) { Log.Write("settings.json unreadable, recreating: " + ex.Message); }

        if (s.Key.Length < 12)
        {
            s.Key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(12)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            s.Save();
        }
        return s;
    }

    void Save() => File.WriteAllText(Paths.Settings, $"{{\n  \"key\": \"{Key}\",\n  \"port\": {Port}" +
        (_claudePanel is bool cp ? $",\n  \"claudePanel\": {(cp ? "true" : "false")}" : "") +
        (_codexPanel is bool xp ? $",\n  \"codexPanel\": {(xp ? "true" : "false")}" : "") +
        (GameMode != "auto" ? $",\n  \"gameMode\": \"{GameMode}\"" : "") + "\n}\n");

    public bool KeyMatches(string? candidate)
    {
        if (string.IsNullOrEmpty(candidate)) return false;
        var a = Encoding.UTF8.GetBytes(candidate);
        var b = Encoding.UTF8.GetBytes(Key);
        return a.Length == b.Length && CryptographicOperations.FixedTimeEquals(a, b);
    }

    /// <summary>The link for the phone, by IP address: every phone can open it. Phones that can find the laptop by
    /// name (iPhones) then move themselves to the name.local link, which survives a new IP from the router.</summary>
    public string PhoneUrl => $"http://{Net.LanAddress()}:{Port}/?k={Key}";
    public string LocalUrl => $"http://localhost:{Port}/?k={Key}";
}

/// <summary>"Start with Windows": a value under the current user's Run key pointing at this exe.</summary>
static class Autostart
{
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Name = "CapDeck";
    static string Command => $"\"{Environment.ProcessPath}\"";

    public static bool IsEnabled
    {
        get
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Key);
            return string.Equals(k?.GetValue(Name) as string, Command, StringComparison.OrdinalIgnoreCase);
        }
    }

    public static void Set(bool on)
    {
        using var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Key);
        if (on) k.SetValue(Name, Command);
        else k.DeleteValue(Name, throwOnMissingValue: false);
        Log.Write(on ? $"Start with Windows on ({Command})" : "Start with Windows off");
    }
}

static class Net
{
    /// <summary>This laptop's name as a phone can look it up on the Wi-Fi (Windows answers mDNS for "name.local"),
    /// or "" when the name isn't a valid network name (e.g. has an underscore).</summary>
    public static string LocalName()
    {
        var name = MachineName();
        return ValidLabel(name) ? name + ".local" : "";
    }

    public static string MachineName()
    {
        try { return Dns.GetHostName().TrimEnd('.').ToLowerInvariant(); } catch { return ""; }
    }

    static bool ValidLabel(string n) =>
        n.Length is > 0 and <= 63 && n[0] != '-' && n[^1] != '-' && n.All(c => char.IsAsciiLetterOrDigit(c) || c == '-');

    /// <summary>
    /// Whether a request's Host header names this laptop. Blocks DNS rebinding: a web page on some other name that
    /// points itself at this PC would otherwise count as "from the laptop". IP literals can't be rebound, so any is fine.
    /// </summary>
    public static bool HostAllowed(string? host)
    {
        if (string.IsNullOrEmpty(host)) return true; // not a browser: browsers always send Host
        host = host.Trim();
        if (host.StartsWith('['))
        {
            int close = host.IndexOf(']');
            return close > 0 && IPAddress.TryParse(host[1..close], out _);
        }
        int colon = host.LastIndexOf(':');
        if (colon >= 0) host = host[..colon];
        host = host.TrimEnd('.').ToLowerInvariant();
        if (host == "localhost" || IPAddress.TryParse(host, out _)) return true;
        var me = MachineName();
        return me.Length > 0 && (host == me || host == me + ".local");
    }

    /// <summary>The IPv4 address of the adapter that has a default gateway (the Wi-Fi or Ethernet the phone shares).</summary>
    public static string LanAddress()
    {
        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
                var props = ni.GetIPProperties();
                bool hasGateway = props.GatewayAddresses.Any(g =>
                    g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any));
                if (!hasGateway) continue;
                foreach (var ua in props.UnicastAddresses)
                    if (ua.Address.AddressFamily == AddressFamily.InterNetwork) return ua.Address.ToString();
            }
        }
        catch { }
        return "localhost";
    }
}

/// <summary>
/// Keeps CapDeck out of the way of games: below-normal priority and Windows Efficiency Mode (EcoQoS).
/// Apps we launch are started with normal priority so they don't inherit ours.
/// </summary>
static class Power
{
    static readonly object Lock = new();

    public static void Init()
    {
        try
        {
            using (var me = Process.GetCurrentProcess()) me.PriorityClass = ProcessPriorityClass.BelowNormal;
            var state = new Native.PROCESS_POWER_THROTTLING_STATE { Version = 1, ControlMask = 1, StateMask = 1 };
            Native.SetProcessInformation(Native.GetCurrentProcess(), Native.ProcessPowerThrottling, ref state,
                (uint)Marshal.SizeOf<Native.PROCESS_POWER_THROTTLING_STATE>());
        }
        catch (Exception ex) { Log.Write("Power.Init: " + ex.Message); }
    }

    /// <summary>Starts a process at normal priority. Child processes inherit a below-normal parent's class otherwise.</summary>
    public static void Launch(ProcessStartInfo psi)
    {
        lock (Lock)
        {
            using var me = Process.GetCurrentProcess();
            me.PriorityClass = ProcessPriorityClass.Normal;
            try { Process.Start(psi)?.Dispose(); }
            finally { me.PriorityClass = ProcessPriorityClass.BelowNormal; }
        }
    }
}
