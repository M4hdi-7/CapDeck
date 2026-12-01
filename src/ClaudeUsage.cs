using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace CapDeck;

/// <summary>
/// Plan usage straight from Anthropic, for when Claude Code runs in VS Code (where no status line runs).
/// Uses the access token Claude Code keeps in ~/.claude/.credentials.json and the same endpoint as /usage.
/// The token is only read, never refreshed (that stays Claude Code's job), and only sent to api.anthropic.com.
/// The endpoint isn't documented; if it changes, this quietly returns nothing.
/// </summary>
static class ClaudeUsage
{
    static readonly HttpClient Http = CreateClient();
    static string? _lastProblem;

    static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("CapDeck/0.1");
        return c;
    }

    static string CredentialsFile =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", ".credentials.json");

    public static async Task<(Claude.Limit? FiveHour, Claude.Limit? Week)?> Fetch()
    {
        var token = ReadToken();
        if (token == null) return null;
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, "https://api.anthropic.com/api/oauth/usage");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            req.Headers.Add("anthropic-beta", "oauth-2025-04-20");
            using var res = await Http.SendAsync(req);
            if (res.StatusCode == HttpStatusCode.Unauthorized) return Problem("Claude usage: sign-in token expired; waiting for Claude Code to renew it");
            if (!res.IsSuccessStatusCode) return Problem($"Claude usage: Anthropic answered {(int)res.StatusCode}");

            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
            var five = Limit(doc.RootElement, "five_hour");
            var week = Limit(doc.RootElement, "seven_day");
            if (five == null && week == null) return Problem("Claude usage: unexpected answer format");
            if (_lastProblem != null) { _lastProblem = null; Log.Write("Claude usage: working again"); }
            return (five, week);
        }
        catch (Exception ex)
        {
            return Problem("Claude usage request failed: " + ex.Message);
        }
    }

    /// <summary>The current access token, or null if missing or expired. Never logged.</summary>
    static string? ReadToken()
    {
        try
        {
            if (!File.Exists(CredentialsFile)) { Problem("Claude usage: no Claude Code sign-in found"); return null; }
            using var doc = JsonDocument.Parse(File.ReadAllText(CredentialsFile));
            if (!doc.RootElement.TryGetProperty("claudeAiOauth", out var oauth) || oauth.ValueKind != JsonValueKind.Object)
            {
                Problem("Claude usage: sign-in file has an unexpected format");
                return null;
            }
            if (oauth.TryGetProperty("expiresAt", out var exp) && exp.TryGetInt64(out var ms) &&
                DateTimeOffset.FromUnixTimeMilliseconds(ms) < DateTimeOffset.UtcNow)
            {
                Problem("Claude usage: sign-in token expired; waiting for Claude Code to renew it");
                return null;
            }
            return oauth.TryGetProperty("accessToken", out var t) ? t.GetString() : null;
        }
        catch (Exception ex)
        {
            Problem("Claude usage: can't read the sign-in file: " + ex.Message);
            return null;
        }
    }

    static Claude.Limit? Limit(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var l) || l.ValueKind != JsonValueKind.Object) return null;
        if (!l.TryGetProperty("utilization", out var u) || !u.TryGetDouble(out var pct)) return null;
        DateTimeOffset? reset = null;
        if (l.TryGetProperty("resets_at", out var r))
        {
            if (r.ValueKind == JsonValueKind.String && DateTimeOffset.TryParse(r.GetString(), out var d)) reset = d;
            else if (r.ValueKind == JsonValueKind.Number && r.TryGetInt64(out var s)) reset = DateTimeOffset.FromUnixTimeSeconds(s);
        }
        return new Claude.Limit(pct, reset);
    }

    /// <summary>Logs a problem once (not on every attempt) and returns null.</summary>
    static (Claude.Limit?, Claude.Limit?)? Problem(string message)
    {
        if (message != _lastProblem) { _lastProblem = message; Log.Write(message); }
        return null;
    }
}
