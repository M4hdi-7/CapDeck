using System.Text;
using System.Text.Json;

namespace CapDeck;

/// <summary>
/// What Codex (the CLI or the VS Code extension) is doing, and how much of its limits are used, read from the session
/// logs Codex writes on this PC (~/.codex/sessions/YYYY/MM/DD/rollout-*.jsonl). Only read, never written; no sign-in
/// token is touched and nothing is sent anywhere. The log format isn't documented: lines CapDeck doesn't know are skipped.
/// </summary>
sealed class Codex : IDisposable
{
    sealed class Session
    {
        public string File = "", Project = "", State = "idle", Detail = "";
        public DateTimeOffset Since = DateTimeOffset.Now, LastEvent = DateTimeOffset.Now;
        public long LastRunMs, Offset;
    }

    readonly Dictionary<string, Session> _sessions = new(StringComparer.OrdinalIgnoreCase);
    readonly object _lock = new();
    FileSystemWatcher? _watcher;
    Timer? _debounce, _poll;
    Claude.Limit? _short, _week;
    DateTimeOffset? _usageAt;
    public event Action? Changed;

    public static string Dir
    {
        get
        {
            var custom = Environment.GetEnvironmentVariable("CODEX_HOME");
            return !string.IsNullOrWhiteSpace(custom) ? custom
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex");
        }
    }
    static string SessionsDir => Path.Combine(Dir, "sessions");

    /// <summary>Reads the recent logs once, then follows them as Codex writes.</summary>
    public void Start()
    {
        _debounce = new Timer(_ => Scan());
        // A slow safety net: the watcher can miss events (sleep, a folder made after start). Cheap: only recent files.
        _poll = new Timer(_ => Scan(), null, 20000, 20000);
        Scan();
        TryWatch();
    }

    void TryWatch()
    {
        if (_watcher != null || !Directory.Exists(SessionsDir)) return;
        try
        {
            _watcher = new FileSystemWatcher(SessionsDir, "*.jsonl")
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size,
            };
            _watcher.Changed += (_, _) => Kick();
            _watcher.Created += (_, _) => Kick();
            _watcher.EnableRaisingEvents = true;
        }
        catch (Exception ex) { Log.Write("Codex: can't watch the session logs: " + ex.Message); _watcher = null; }
    }

    void Kick() => _debounce?.Change(250, Timeout.Infinite);

    int _scanning;

    /// <summary>Reads what's new in the logs written in the last 8 hours (the last 7 days on the first pass, for the limits).</summary>
    void Scan()
    {
        if (Interlocked.Exchange(ref _scanning, 1) == 1) return;
        bool changed = false;
        try
        {
            if (!Directory.Exists(SessionsDir)) return;
            TryWatch();
            bool first;
            lock (_lock) first = _usageAt == null && _sessions.Count == 0;
            var since = DateTime.UtcNow - (first ? TimeSpan.FromDays(7) : TimeSpan.FromHours(8));
            var files = RecentFiles(since);
            foreach (var f in files) changed |= Follow(f.FullName, f.LastWriteTimeUtc, first);
            lock (_lock) changed |= Prune(DateTimeOffset.Now);
        }
        catch (Exception ex) { Log.Write("Codex: reading the session logs failed: " + ex.Message); }
        finally { Interlocked.Exchange(ref _scanning, 0); }
        if (changed) Changed?.Invoke();
    }

    /// <summary>Session logs written since a time, newest last. Looks in the day folders that can hold them, not the whole tree.</summary>
    static List<FileInfo> RecentFiles(DateTime sinceUtc)
    {
        var list = new List<FileInfo>();
        for (var day = DateTime.Now.Date; day >= sinceUtc.ToLocalTime().Date.AddDays(-1); day = day.AddDays(-1))
        {
            var dir = Path.Combine(SessionsDir, day.ToString("yyyy"), day.ToString("MM"), day.ToString("dd"));
            if (!Directory.Exists(dir)) continue;
            foreach (var f in new DirectoryInfo(dir).EnumerateFiles("*.jsonl"))
                if (f.LastWriteTimeUtc >= sinceUtc) list.Add(f);
        }
        // A session that runs past midnight keeps writing to the folder of the day it started.
        list.Sort((a, b) => a.LastWriteTimeUtc.CompareTo(b.LastWriteTimeUtc));
        return list;
    }

    /// <summary>Reads the new lines of one log. True when something the phone shows changed.</summary>
    bool Follow(string file, DateTime writtenUtc, bool first)
    {
        Session s;
        lock (_lock)
        {
            if (!_sessions.TryGetValue(file, out s!))
            {
                s = new Session { File = file, Project = "", LastEvent = new DateTimeOffset(writtenUtc) };
                _sessions[file] = s;
            }
        }
        using var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        long len = fs.Length;
        if (len < s.Offset) s.Offset = 0; // rewritten
        if (len == s.Offset) return false;
        // A long log read for the first time: the session start (for the project) and the last 1 MB (for state and limits).
        bool jumped = false;
        if (s.Offset == 0 && len > 1024 * 1024)
        {
            ReadLines(fs, 0, Math.Min(len, 256 * 1024), s, replay: true, onlyMeta: true, skipFirst: false);
            s.Offset = len - 1024 * 1024;
            jumped = true;
        }
        return ReadLines(fs, s.Offset, len, s, replay: first, onlyMeta: false, skipFirst: jumped);
    }

    bool ReadLines(FileStream fs, long from, long to, Session s, bool replay, bool onlyMeta, bool skipFirst)
    {
        fs.Position = from;
        var buf = new byte[to - from];
        int n = 0;
        while (n < buf.Length) { int r = fs.Read(buf, n, buf.Length - n); if (r == 0) break; n += r; }
        bool changed = false;
        int start = 0;
        // A partial first line (after a jump into the middle) is skipped; a partial last line waits for the next read.
        if (skipFirst) { int nl = Array.IndexOf(buf, (byte)'\n', 0, n); start = nl < 0 ? n : nl + 1; }
        while (start < n)
        {
            int nl = Array.IndexOf(buf, (byte)'\n', start, n - start);
            if (nl < 0) break;
            changed |= OnLine(buf.AsSpan(start, nl - start), s, replay);
            start = nl + 1;
        }
        if (!onlyMeta) s.Offset = from + start;
        return changed;
    }

    /// <summary>One log line. Hooks into the few events the phone shows; the rest (messages, reasoning) is skipped unparsed.</summary>
    bool OnLine(ReadOnlySpan<byte> line, Session s, bool replay)
    {
        if (line.Length < 10) return false;
        // Cheap filter before parsing: only these lines matter.
        if (line.IndexOf("\"session_meta\""u8) < 0 && line.IndexOf("\"event_msg\""u8) < 0 &&
            line.IndexOf("\"function_call\""u8) < 0 && line.IndexOf("\"custom_tool_call\""u8) < 0 && line.IndexOf("\"local_shell_call\""u8) < 0)
            return false;
        try
        {
            using var doc = JsonDocument.Parse(line.ToArray());
            var r = doc.RootElement;
            var type = Str(r, "type");
            if (!r.TryGetProperty("payload", out var p) || p.ValueKind != JsonValueKind.Object) return false;
            var at = Str(r, "timestamp") is { } ts && DateTimeOffset.TryParse(ts, out var d) ? d : DateTimeOffset.Now;
            lock (_lock)
            {
                if (type == "session_meta")
                {
                    if (Str(p, "cwd") is { } cwd) s.Project = ProjectName(cwd);
                    return false;
                }
                var pt = Str(p, "type");
                if (type == "response_item")
                {
                    if (s.State != "working") return false;
                    s.LastEvent = at;
                    var detail = ToolSummary(p);
                    if (detail == s.Detail) return false;
                    s.Detail = detail;
                    return !replay;
                }
                if (type != "event_msg") return false;
                switch (pt)
                {
                    case "token_count":
                        if (p.TryGetProperty("rate_limits", out var rl) && rl.ValueKind == JsonValueKind.Object) return ReadLimits(rl, at);
                        return false;
                    case "task_started":
                        Set(s, "working", "Thinking", at, restart: true);
                        return true;
                    case "exec_command_begin":
                        if (s.State == "working" && Command(p) is { } c) { s.Detail = "Shell: " + c; s.LastEvent = at; return true; }
                        return false;
                    case "exec_approval_request":
                    case "apply_patch_approval_request":
                    case "request_user_input":
                    case "elicitation_request":
                        Set(s, "waiting", pt == "apply_patch_approval_request" ? "Approve the edit" : Command(p) is { } cmd ? "Approve: " + cmd : "Needs your input", at);
                        return true;
                    case "exec_command_end":
                    case "patch_apply_end":
                        if (s.State == "waiting") { Set(s, "working", "Working", at); return true; }
                        return false;
                    case "task_complete":
                        s.LastRunMs = p.TryGetProperty("duration_ms", out var ms) && ms.TryGetInt64(out var dms) ? dms
                            : s.State is "working" or "waiting" ? (long)(at - s.Since).TotalMilliseconds : 0;
                        Set(s, "done", "Finished", at, restart: true);
                        return true;
                    case "turn_aborted":
                        Set(s, "idle", "Stopped", at, restart: true);
                        return true;
                }
                return false;
            }
        }
        catch (JsonException) { return false; }
    }

    /// <summary>Codex's limits: "primary" and "secondary", each with its window in minutes. Short ones (hours) are the
    /// 5-hour ring, a day or longer the week ring. Some plans only have one.</summary>
    bool ReadLimits(JsonElement rl, DateTimeOffset at)
    {
        Claude.Limit? shortL = null, weekL = null;
        foreach (var name in new[] { "primary", "secondary" })
        {
            if (!rl.TryGetProperty(name, out var l) || l.ValueKind != JsonValueKind.Object) continue;
            if (!l.TryGetProperty("used_percent", out var u) || !u.TryGetDouble(out var pct)) continue;
            DateTimeOffset? reset = null;
            if (l.TryGetProperty("resets_at", out var ra) && ra.TryGetInt64(out var secs)) reset = DateTimeOffset.FromUnixTimeSeconds(secs);
            else if (l.TryGetProperty("resets_in_seconds", out var ri) && ri.TryGetInt64(out var inSecs)) reset = at.AddSeconds(inSecs);
            int window = l.TryGetProperty("window_minutes", out var w) && w.TryGetInt32(out var wm) ? wm : name == "primary" ? 300 : 10080;
            var limit = new Claude.Limit(pct, reset);
            if (window < 24 * 60) shortL = limit; else weekL = limit;
        }
        if (shortL == null && weekL == null) return false;
        // An older line (another session's log read after a newer one) mustn't overwrite newer numbers.
        if (_usageAt != null && at < _usageAt) return false;
        bool changed = shortL != _short || weekL != _week;
        _short = shortL; _week = weekL; _usageAt = at;
        return changed;
    }

    static void Set(Session s, string state, string detail, DateTimeOffset at, bool restart = false)
    {
        if (restart || s.State != state) s.Since = at;
        s.State = state;
        s.Detail = detail;
        s.LastEvent = at;
    }

    bool Prune(DateTimeOffset now)
    {
        bool changed = false;
        foreach (var s in _sessions.Values.ToList())
        {
            // Codex was closed mid-task (no task_complete): after 30 quiet minutes it isn't working any more.
            if (s.State is "working" or "waiting" && now - s.LastEvent > TimeSpan.FromMinutes(30)) { Set(s, "idle", "No activity", now); changed = true; }
            if (now - s.LastEvent > TimeSpan.FromHours(8) && s.State != "idle") { s.State = "idle"; changed = true; }
            // Kept a day so a quiet log isn't read again from the start; then forgotten.
            if (now - s.LastEvent > TimeSpan.FromHours(24)) _sessions.Remove(s.File);
        }
        return changed;
    }

    public void WriteJson(Utf8JsonWriter j)
    {
        lock (_lock)
        {
            var now = DateTimeOffset.Now;
            var live = _sessions.Values.Where(x => now - x.LastEvent < TimeSpan.FromHours(8)).ToList();
            var s = live
                .OrderByDescending(x => x.State switch { "waiting" => 3, "working" => 2, "done" => 1, _ => 0 })
                .ThenByDescending(x => x.LastEvent)
                .FirstOrDefault();
            j.WriteString("t", "codex");
            j.WriteBoolean("linked", _usageAt != null || _sessions.Count > 0);
            j.WriteNumber("sessions", live.Count);
            j.WriteNumber("working", live.Count(x => x.State == "working"));
            if (s != null)
            {
                j.WriteString("state", s.State);
                j.WriteString("project", s.Project);
                j.WriteString("detail", s.Detail);
                j.WriteNumber("ago", Math.Max(0, (long)(now - s.Since).TotalMilliseconds));
                j.WriteNumber("lastRun", s.LastRunMs);
            }
            WriteLimit(j, "h5", _short, now);
            WriteLimit(j, "wk", _week, now);
        }
    }

    /// <summary>A window that has reset since Codex last reported counts as unused.</summary>
    static void WriteLimit(Utf8JsonWriter j, string name, Claude.Limit? l, DateTimeOffset now)
    {
        if (l == null) return;
        bool reset = l.ResetsAt != null && l.ResetsAt < now;
        j.WriteStartObject(name);
        j.WriteNumber("pct", reset ? 0 : Math.Round(l.Percent, 1));
        if (l.ResetsAt != null && !reset) j.WriteNumber("reset", l.ResetsAt.Value.ToUnixTimeMilliseconds());
        j.WriteEndObject();
    }

    readonly Dictionary<string, string> _projects = new(StringComparer.OrdinalIgnoreCase);

    string ProjectName(string cwd)
    {
        if (_projects.TryGetValue(cwd, out var name)) return name;
        name = Path.GetFileName(cwd.TrimEnd('\\', '/'));
        try
        {
            var dir = new DirectoryInfo(cwd);
            for (int i = 0; dir != null && i < 8; i++, dir = dir.Parent)
                if (Directory.Exists(Path.Combine(dir.FullName, ".git"))) { name = dir.Name; break; }
        }
        catch { }
        _projects[cwd] = name;
        return name;
    }

    /// <summary>"Shell: npm test", "Edit", "Search"... from a tool call.</summary>
    static string ToolSummary(JsonElement p)
    {
        var name = Str(p, "name") ?? (Str(p, "type") == "local_shell_call" ? "shell" : "tool");
        string? cmd = null;
        if (Str(p, "arguments") is { } args && args.Length < 20000)
        {
            try
            {
                using var a = JsonDocument.Parse(args);
                cmd = Command(a.RootElement);
            }
            catch (JsonException) { }
        }
        else if (p.TryGetProperty("action", out var action) && action.ValueKind == JsonValueKind.Object) cmd = Command(action);
        var label = name switch
        {
            "shell" or "shell_command" or "exec_command" or "local_shell" => "Shell",
            "apply_patch" => "Editing files",
            "update_plan" => "Planning",
            "view_image" => "Looking at an image",
            "web_search" => "Searching the web",
            _ => char.ToUpperInvariant(name[0]) + name[1..].Replace('_', ' '),
        };
        return cmd != null && label == "Shell" ? "Shell: " + cmd : label;
    }

    /// <summary>The command of a shell call, shortened: ["bash","-lc","npm test"] → "npm test".</summary>
    static string? Command(JsonElement e)
    {
        if (e.ValueKind != JsonValueKind.Object) return null;
        string? s = null;
        if (e.TryGetProperty("command", out var c))
        {
            if (c.ValueKind == JsonValueKind.String) s = c.GetString();
            else if (c.ValueKind == JsonValueKind.Array)
            {
                var parts = c.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!).ToList();
                // Wrapped in a shell: the last part is the real command.
                if (parts.Count >= 3 && parts[^2] is "-lc" or "-c" or "-Command" or "/c") s = parts[^1];
                else s = string.Join(' ', parts);
            }
        }
        else if (Str(e, "cmd") is { } cmd) s = cmd;
        if (string.IsNullOrWhiteSpace(s)) return null;
        s = s.ReplaceLineEndings(" ").Trim();
        return s.Length > 40 ? s[..40] + "…" : s;
    }

    static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    public void Dispose()
    {
        _watcher?.Dispose();
        _debounce?.Dispose();
        _poll?.Dispose();
    }
}
