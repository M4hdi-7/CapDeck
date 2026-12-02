using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace CapDeck;

/// <summary>
/// "Connect Claude Code" in the tray: adds CapDeck's HTTP hooks to Claude Code's settings.json, or removes them.
/// Only CapDeck's own entries are touched; everything else in the file stays as it is. The file is backed up first,
/// and a file that isn't valid JSON is never written.
/// </summary>
static partial class ClaudeSetup
{
    /// <summary>The events CapDeck listens to (same list as the manual's snippet).</summary>
    static readonly string[] Events =
        ["UserPromptSubmit", "PreToolUse", "PostToolUse", "PermissionRequest", "Notification", "Stop", "StopFailure", "SessionStart", "SessionEnd"];
    const string NotificationMatcher = "permission_prompt|elicitation_dialog|agent_needs_input";

    /// <summary>CapDeck's port, set at startup.</summary>
    public static int Port { get; set; } = 8787;

    /// <summary>A CapDeck hook URL on any port: http://127.0.0.1:PORT/claude/hook (or localhost).</summary>
    [GeneratedRegex(@"^http://(127\.0\.0\.1|localhost):(\d+)/claude/hook/?$", RegexOptions.IgnoreCase)]
    private static partial Regex OurUrl();

    public static string Dir
    {
        get
        {
            var custom = Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR");
            return !string.IsNullOrWhiteSpace(custom) ? custom
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude");
        }
    }
    public static string SettingsPath => Path.Combine(Dir, "settings.json");
    static string BackupPath => SettingsPath + ".capdeck-backup";

    static bool IsOurs(JsonNode? hook) =>
        hook is JsonObject o && o["url"] is JsonValue v && v.TryGetValue(out string? url) && url != null && OurUrl().IsMatch(url);

    static bool IsOursOnThisPort(JsonNode? hook)
    {
        if (hook is not JsonObject o || o["url"] is not JsonValue v || !v.TryGetValue(out string? url) || url == null) return false;
        var m = OurUrl().Match(url);
        return m.Success && m.Groups[2].Value == Port.ToString();
    }

    // Cached by the file's write time, so the phone's Claude card can ask often without reading the file each time.
    static DateTime _seenStamp = DateTime.MinValue;
    static bool _seenConnected;
    static readonly object Lock = new();

    /// <summary>True when settings.json has CapDeck's hook on CapDeck's current port (added by the tray or by hand).</summary>
    public static bool IsConnected()
    {
        lock (Lock)
        {
            try
            {
                var file = SettingsPath;
                var stamp = File.Exists(file) ? File.GetLastWriteTimeUtc(file) : DateTime.MinValue;
                if (stamp == _seenStamp) return _seenConnected;
                _seenStamp = stamp;
                _seenConnected = false;
                if (stamp == DateTime.MinValue) return false;
                if (JsonNode.Parse(File.ReadAllText(file)) is not JsonObject root || root["hooks"] is not JsonObject hooks) return false;
                foreach (var (_, arr) in hooks)
                    if (arr is JsonArray groups)
                        foreach (var g in groups)
                            if (g is JsonObject go && go["hooks"] is JsonArray hs && hs.Any(IsOursOnThisPort))
                                return _seenConnected = true;
                return false;
            }
            catch { return _seenConnected = false; }
        }
    }

    public static (bool Ok, string Message) Connect() => Change(connect: true);
    public static (bool Ok, string Message) Disconnect() => Change(connect: false);

    static (bool Ok, string Message) Change(bool connect)
    {
        lock (Lock)
        {
            try
            {
                if (!Directory.Exists(Dir))
                    return (false, $"Claude Code doesn't seem to be set up on this PC (no {Dir} folder). Use Claude Code once, then try again.");

                var file = SettingsPath;
                JsonObject root;
                if (File.Exists(file))
                {
                    var text = File.ReadAllText(file);
                    JsonNode? parsed;
                    try { parsed = string.IsNullOrWhiteSpace(text) ? new JsonObject() : JsonNode.Parse(text); }
                    catch (JsonException) { return (false, "Claude Code's settings.json isn't valid JSON, so CapDeck left it alone. Fix it, or add the hooks by hand (manual, section 5)."); }
                    if (parsed is not JsonObject obj) return (false, "Claude Code's settings.json has an unexpected shape, so CapDeck left it alone.");
                    root = obj;
                }
                else
                {
                    if (!connect) return (true, "Nothing to remove.");
                    root = new JsonObject();
                }

                if (root["hooks"] is { } h && h is not JsonObject)
                    return (false, "The \"hooks\" part of Claude Code's settings.json has an unexpected shape, so CapDeck left it alone.");
                var hooks = root["hooks"] as JsonObject ?? new JsonObject();
                foreach (var (name, arr) in hooks)
                    if (arr is not JsonArray)
                        return (false, $"The \"{name}\" hooks in Claude Code's settings.json have an unexpected shape, so CapDeck left them alone.");

                RemoveOurs(hooks);
                if (connect)
                {
                    if (hooks.Parent == null) root["hooks"] = hooks;
                    foreach (var ev in Events)
                    {
                        if (hooks[ev] is not JsonArray arr) hooks[ev] = arr = new JsonArray();
                        var group = new JsonObject();
                        if (ev == "Notification") group["matcher"] = NotificationMatcher;
                        group["hooks"] = new JsonArray(new JsonObject
                        {
                            ["type"] = "http",
                            ["url"] = $"http://127.0.0.1:{Port}/claude/hook",
                            ["timeout"] = 2,
                        });
                        arr.Add((JsonNode)group);
                    }
                }
                else if (hooks.Count == 0) root.Remove("hooks");

                if (File.Exists(file)) File.Copy(file, BackupPath, overwrite: true);
                var json = root.ToJsonString(new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // keep non-ASCII and symbols as they were typed
                });
                var tmp = file + ".capdeck-tmp";
                File.WriteAllText(tmp, json + Environment.NewLine);
                File.Move(tmp, file, overwrite: true);
                _seenStamp = DateTime.MinValue; // re-read next time
                Log.Write(connect ? $"Claude Code hooks added to {file}" : $"Claude Code hooks removed from {file}");
                return (true, connect
                    ? "Start a new Claude Code session and the phone shows what it's doing."
                    : "CapDeck's hooks were removed from Claude Code's settings. The usage bars keep working.");
            }
            catch (Exception ex)
            {
                Log.Write("ClaudeSetup: " + ex.Message);
                return (false, "Couldn't change Claude Code's settings: " + ex.Message);
            }
        }
    }

    /// <summary>Removes CapDeck's hook entries (any port) from every event, dropping groups and events left empty.</summary>
    static void RemoveOurs(JsonObject hooks)
    {
        foreach (var name in hooks.Select(kv => kv.Key).ToList())
        {
            if (hooks[name] is not JsonArray groups) continue;
            bool touched = false;
            for (int i = groups.Count - 1; i >= 0; i--)
            {
                if (groups[i] is not JsonObject g || g["hooks"] is not JsonArray hs) continue;
                bool had = false;
                for (int k = hs.Count - 1; k >= 0; k--)
                    if (IsOurs(hs[k])) { hs.RemoveAt(k); had = true; }
                if (had && hs.Count == 0) groups.RemoveAt(i);
                touched |= had;
            }
            if (touched && groups.Count == 0) hooks.Remove(name);
        }
    }
}
