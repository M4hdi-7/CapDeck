using System.Text;
using System.Text.Json;

namespace CapDeck;

/// <summary>
/// What Claude Code is doing, from its hooks (POSTed to /claude/hook) and its status line (POSTed to /claude/status).
/// Everything is pushed by Claude Code; nothing here polls.
/// </summary>
sealed class Claude
{
    public sealed class Session
    {
        public string Id = "", Project = "", State = "idle", Detail = "";
        public DateTimeOffset Since = DateTimeOffset.Now, LastEvent = DateTimeOffset.Now;
        public long LastRunMs;
    }

    public sealed record Limit(double Percent, DateTimeOffset? ResetsAt);

    readonly Dictionary<string, Session> _sessions = new();
    readonly object _lock = new();
    public Limit? FiveHour { get; private set; }
    public Limit? Week { get; private set; }
    public DateTimeOffset? UsageAt { get; private set; }
    public bool HooksSeen { get; private set; }
    public event Action? Changed;

    /// <summary>Sends the card again, e.g. after the tray connected or disconnected Claude Code.</summary>
    public void Refresh() => Changed?.Invoke();

    /// <summary>Handles one hook event. Hooks wait for our reply, so this stays quick.</summary>
    public void OnHook(byte[] body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var r = doc.RootElement;
            var ev = Str(r, "hook_event_name") ?? "";
            var id = Str(r, "session_id") ?? "default";
            var now = DateTimeOffset.Now;
            lock (_lock)
            {
                HooksSeen = true;
                if (ev == "SessionEnd") { _sessions.Remove(id); }
                else
                {
                    if (!_sessions.TryGetValue(id, out var s))
                    {
                        s = new Session { Id = id };
                        _sessions[id] = s;
                    }
                    var cwd = Str(r, "cwd");
                    if (cwd != null) s.Project = ProjectName(cwd);
                    s.LastEvent = now;

                    switch (ev)
                    {
                        case "SessionStart":
                            if (s.State != "working") Set(s, "idle", "Ready");
                            break;
                        case "UserPromptSubmit":
                            Set(s, "working", "Thinking", restart: true);
                            break;
                        case "PreToolUse":
                            Set(s, "working", ToolSummary(r));
                            break;
                        case "PostToolUse":
                        case "PostToolUseFailure":
                        case "SubagentStart":
                            if (s.State != "working") Set(s, "working", s.Detail.Length > 0 ? s.Detail : "Working");
                            break;
                        case "PermissionRequest":
                            Set(s, "waiting", "Permission: " + ToolSummary(r));
                            break;
                        case "Notification":
                            var type = Str(r, "notification_type") ?? "";
                            if (type is "permission_prompt" or "elicitation_dialog" or "agent_needs_input")
                                Set(s, "waiting", Str(r, "message") ?? "Needs your input");
                            break;
                        case "Stop":
                            if (s.State is "working" or "waiting") s.LastRunMs = (long)(now - s.Since).TotalMilliseconds;
                            Set(s, "done", "Finished", restart: true);
                            _ = RefreshUsage(); // a finished run is when usage moves
                            break;
                        case "StopFailure":
                            Set(s, "done", "Stopped with an error", restart: true);
                            break;
                    }
                }
                Prune(now);
            }
            Changed?.Invoke();
        }
        catch (Exception ex) { Log.Write("Claude hook unreadable: " + ex.Message); }
    }

    DateTimeOffset _lastUsageFetch = DateTimeOffset.MinValue;
    int _fetching;

    /// <summary>
    /// Fetches plan usage from Anthropic (see ClaudeUsage). Called when Claude finishes and every few minutes
    /// while a phone is connected; never more than once a minute.
    /// </summary>
    public async Task RefreshUsage()
    {
        if (DateTimeOffset.Now - _lastUsageFetch < TimeSpan.FromMinutes(1)) return;
        if (Interlocked.Exchange(ref _fetching, 1) == 1) return;
        try
        {
            _lastUsageFetch = DateTimeOffset.Now;
            var usage = await ClaudeUsage.Fetch();
            if (usage == null) return;
            lock (_lock)
            {
                FiveHour = usage.Value.FiveHour ?? FiveHour;
                Week = usage.Value.Week ?? Week;
                UsageAt = DateTimeOffset.Now;
            }
            Changed?.Invoke();
        }
        finally { Interlocked.Exchange(ref _fetching, 0); }
    }

    /// <summary>Handles the status line JSON and returns the text Claude Code shows in its status line.</summary>
    public string OnStatus(byte[] body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var r = doc.RootElement;
            bool changed = false;
            if (r.TryGetProperty("rate_limits", out var rl) && rl.ValueKind == JsonValueKind.Object)
            {
                var five = ReadLimit(rl, "five_hour");
                var week = ReadLimit(rl, "seven_day");
                lock (_lock)
                {
                    changed = five != FiveHour || week != Week || UsageAt == null;
                    FiveHour = five;
                    Week = week;
                    UsageAt = DateTimeOffset.Now;
                }
            }
            if (changed) Changed?.Invoke();

            var sb = new StringBuilder();
            if (r.TryGetProperty("model", out var m) && Str(m, "display_name") is { } model) sb.Append(model);
            if (r.TryGetProperty("workspace", out var w) && Str(w, "current_dir") is { } dir) Append(sb, Path.GetFileName(dir.TrimEnd('\\', '/')));
            if (FiveHour != null) Append(sb, $"5h {FiveHour.Percent:0}%");
            if (Week != null) Append(sb, $"week {Week.Percent:0}%");
            return sb.ToString();
        }
        catch (Exception ex)
        {
            Log.Write("Claude status unreadable: " + ex.Message);
            return "";
        }
    }

    public void WriteJson(Utf8JsonWriter j)
    {
        lock (_lock)
        {
            var now = DateTimeOffset.Now;
            // The session the card shows: one that needs you, else one working, else the most recent.
            var s = _sessions.Values
                .OrderByDescending(x => x.State switch { "waiting" => 3, "working" => 2, "done" => 1, _ => 0 })
                .ThenByDescending(x => x.LastEvent)
                .FirstOrDefault();

            j.WriteString("t", "claude");
            j.WriteBoolean("linked", HooksSeen || UsageAt != null);
            j.WriteBoolean("hooks", HooksSeen || ClaudeSetup.IsConnected()); // false: the card points to "Connect Claude Code"
            j.WriteNumber("sessions", _sessions.Count);
            j.WriteNumber("working", _sessions.Values.Count(x => x.State == "working"));
            if (s != null)
            {
                j.WriteString("state", s.State);
                j.WriteString("project", s.Project);
                j.WriteString("detail", s.Detail);
                j.WriteNumber("ago", (long)(now - s.Since).TotalMilliseconds);
                j.WriteNumber("lastRun", s.LastRunMs);
            }
            WriteLimit(j, "h5", FiveHour);
            WriteLimit(j, "wk", Week);
            if (UsageAt != null) j.WriteNumber("usageAge", (long)(now - UsageAt.Value).TotalMilliseconds);
        }
    }

    static void Set(Session s, string state, string detail, bool restart = false)
    {
        if (restart || s.State != state) s.Since = DateTimeOffset.Now;
        s.State = state;
        s.Detail = detail;
    }

    void Prune(DateTimeOffset now)
    {
        foreach (var s in _sessions.Values.ToList())
        {
            // A session that went quiet mid-task probably crashed or was closed without SessionEnd.
            if (s.State is "working" or "waiting" && now - s.LastEvent > TimeSpan.FromMinutes(30)) Set(s, "idle", "No activity");
            if (now - s.LastEvent > TimeSpan.FromHours(8)) _sessions.Remove(s.Id);
        }
    }

    readonly Dictionary<string, string> _projects = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The repository folder name for a working directory (Claude may be in a subfolder), else the folder itself.</summary>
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

    /// <summary>"Bash: npm install", "Edit app.js", "Read README.md"...</summary>
    static string ToolSummary(JsonElement r)
    {
        var tool = Str(r, "tool_name") ?? "a tool";
        if (!r.TryGetProperty("tool_input", out var input) || input.ValueKind != JsonValueKind.Object) return tool;
        string? Short(string? s, int max = 40)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            s = s.ReplaceLineEndings(" ").Trim();
            return s.Length > max ? s[..max] + "…" : s;
        }
        var file = Str(input, "file_path") ?? Str(input, "notebook_path");
        if (file != null) return $"{tool} {Path.GetFileName(file)}";
        // Shell tools carry a short human description; it reads better than the raw command.
        var cmd = Short(Str(input, "description")) ?? Short(Str(input, "command"));
        if (cmd != null) return $"{tool}: {cmd}";
        var pattern = Short(Str(input, "pattern") ?? Str(input, "query") ?? Str(input, "url") ?? Str(input, "description"));
        return pattern != null ? $"{tool}: {pattern}" : tool;
    }

    static Limit? ReadLimit(JsonElement rl, string name)
    {
        if (!rl.TryGetProperty(name, out var l) || l.ValueKind != JsonValueKind.Object) return null;
        if (!l.TryGetProperty("used_percentage", out var p) || !p.TryGetDouble(out var pct)) return null;
        DateTimeOffset? reset = l.TryGetProperty("resets_at", out var ra) && ra.TryGetInt64(out var secs) ? DateTimeOffset.FromUnixTimeSeconds(secs) : null;
        return new Limit(pct, reset);
    }

    static void WriteLimit(Utf8JsonWriter j, string name, Limit? l)
    {
        if (l == null) return;
        j.WriteStartObject(name);
        j.WriteNumber("pct", Math.Round(l.Percent, 1));
        if (l.ResetsAt != null) j.WriteNumber("reset", l.ResetsAt.Value.ToUnixTimeMilliseconds());
        j.WriteEndObject();
    }

    static void Append(StringBuilder sb, string part)
    {
        if (sb.Length > 0) sb.Append(" · ");
        sb.Append(part);
    }

    static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
