using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CapDeck;

/// <summary>
/// Optional Spotify Web API link, for the queue and exact covers. Uses your own Spotify developer app
/// (Client ID in deck.json) with PKCE, so there's no secret. Only called when the phone asks or the track changes.
/// </summary>
static class Spotify
{
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(8) };
    static readonly SemaphoreSlim TokenGate = new(1, 1);
    static string _redirect = "http://127.0.0.1:8787/spotify/callback";
    static string? _refresh, _access, _verifier, _state;
    /// <summary>Permissions Spotify granted (from the token response), to know whether the controls may be used.</summary>
    static string _granted = "";
    const string Scopes = "user-read-playback-state user-read-currently-playing user-modify-playback-state user-library-read user-library-modify";
    static DateTimeOffset _expires;

    public static Func<string?>? ClientId { get; set; }
    static string? Id => ClientId?.Invoke() is { Length: > 0 } id ? id.Trim() : null;
    public static bool IsConfigured => Id != null;
    public static bool IsConnected => IsConfigured && _refresh != null;
    public static string RedirectUri => _redirect;
    /// <summary>Connected with the permissions for jumping, shuffle/repeat and Liked Songs (older logins only read).</summary>
    public static bool CanControl => IsConnected && _granted.Contains("user-modify-playback-state") && _granted.Contains("user-library-modify");

    static string TokenFile => Path.Combine(Paths.Data, "spotify.json");

    public static void Init(int port)
    {
        _redirect = $"http://127.0.0.1:{port}/spotify/callback";
        try
        {
            if (!File.Exists(TokenFile)) return;
            using var doc = JsonDocument.Parse(File.ReadAllText(TokenFile));
            _refresh = doc.RootElement.TryGetProperty("refresh_token", out var r) ? r.GetString() : null;
            _granted = doc.RootElement.TryGetProperty("scope", out var sc) ? sc.GetString() ?? "" : "";
        }
        catch (Exception ex) { Log.Write("spotify.json unreadable: " + ex.Message); }
    }

    /// <summary>The Spotify sign-in page to open in the laptop's browser.</summary>
    public static string? LoginUrl()
    {
        var id = Id;
        if (id == null) return null;
        _verifier = B64Url(RandomNumberGenerator.GetBytes(48));
        _state = B64Url(RandomNumberGenerator.GetBytes(12));
        var challenge = B64Url(SHA256.HashData(Encoding.ASCII.GetBytes(_verifier)));
        return "https://accounts.spotify.com/authorize" +
               $"?client_id={Uri.EscapeDataString(id)}&response_type=code&redirect_uri={Uri.EscapeDataString(_redirect)}" +
               $"&code_challenge_method=S256&code_challenge={challenge}&state={_state}" +
               $"&scope={Uri.EscapeDataString(Scopes)}";
    }

    public static async Task<bool> CompleteLogin(string? code, string? state)
    {
        var id = Id;
        if (id == null || code == null || state == null || state != _state || _verifier == null) return false;
        var ok = await TokenRequest(new()
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = _redirect,
            ["client_id"] = id,
            ["code_verifier"] = _verifier,
        });
        _verifier = _state = null;
        if (ok) Log.Write("Spotify connected");
        return ok;
    }

    public static void Disconnect()
    {
        _refresh = _access = null;
        _granted = "";
        try { File.Delete(TokenFile); } catch { }
        Log.Write("Spotify disconnected");
    }

    public sealed record QueueItem(string Title, string Artist, string? Art, long DurationMs);

    /// <summary>Up next, as Spotify has it. Null if Spotify can't be reached.</summary>
    public static async Task<List<QueueItem>?> Queue()
    {
        using var doc = await Get("https://api.spotify.com/v1/me/player/queue");
        if (doc == null || !doc.RootElement.TryGetProperty("queue", out var q) || q.ValueKind != JsonValueKind.Array) return null;
        var list = new List<QueueItem>();
        foreach (var it in q.EnumerateArray())
        {
            if (list.Count >= 20) break;
            var title = Str(it, "name") ?? "";
            string artist = "";
            if (it.TryGetProperty("artists", out var artists) && artists.ValueKind == JsonValueKind.Array)
                artist = string.Join(", ", artists.EnumerateArray().Select(a => Str(a, "name")).OfType<string>());
            else if (it.TryGetProperty("show", out var show)) artist = Str(show, "name") ?? "";
            long dur = it.TryGetProperty("duration_ms", out var d) && d.TryGetInt64(out var dv) ? dv : 0;
            list.Add(new QueueItem(title, artist, SmallImage(it), dur));
        }
        return list;
    }

    public sealed record PlayerState(bool Shuffle, string Repeat, string? Uri, bool? Liked);

    /// <summary>Shuffle, repeat and whether the current song is in Liked Songs. Null if Spotify isn't playing.</summary>
    public static async Task<PlayerState?> Player()
    {
        string? uri;
        bool shuffle;
        string repeat;
        using (var doc = await Get("https://api.spotify.com/v1/me/player"))
        {
            if (doc == null) return null;
            var root = doc.RootElement;
            shuffle = root.TryGetProperty("shuffle_state", out var sh) && sh.ValueKind == JsonValueKind.True;
            repeat = Str(root, "repeat_state") ?? "off";
            uri = root.TryGetProperty("item", out var item) && item.ValueKind == JsonValueKind.Object ? Str(item, "uri") : null;
        }
        bool? liked = null;
        if (uri != null && _granted.Contains("user-library-read"))
        {
            using var c = await Get("https://api.spotify.com/v1/me/library/contains?uris=" + Uri.EscapeDataString(uri));
            if (c != null && c.RootElement.ValueKind == JsonValueKind.Array && c.RootElement.GetArrayLength() > 0)
                liked = c.RootElement[0].ValueKind == JsonValueKind.True;
        }
        return new PlayerState(shuffle, repeat, uri, liked);
    }

    /// <summary>Plays the n-th song in Up next (1 = the next one). Spotify has no "play queue item", so it skips n times.</summary>
    public static async Task<bool> SkipTo(int n)
    {
        n = Math.Clamp(n, 1, 20);
        for (int i = 0; i < n; i++)
        {
            if (!await Send(HttpMethod.Post, "https://api.spotify.com/v1/me/player/next")) return false;
            if (i < n - 1) await Task.Delay(120);
        }
        return true;
    }

    public static Task<bool> SetShuffle(bool on) =>
        Send(HttpMethod.Put, "https://api.spotify.com/v1/me/player/shuffle?state=" + (on ? "true" : "false"));

    /// <summary>"off", "context" (the whole album or playlist) or "track".</summary>
    public static Task<bool> SetRepeat(string state) =>
        Send(HttpMethod.Put, "https://api.spotify.com/v1/me/player/repeat?state=" + (state is "context" or "track" ? state : "off"));

    /// <summary>Adds the song to Liked Songs or removes it (Spotify's library endpoints, since February 2026).</summary>
    public static Task<bool> SetLiked(string uri, bool on) =>
        Send(on ? HttpMethod.Put : HttpMethod.Delete, "https://api.spotify.com/v1/me/library?uris=" + Uri.EscapeDataString(uri));

    /// <summary>Cover URL of what Spotify is playing, if it's the given title.</summary>
    public static async Task<string?> CurrentCoverUrl(string title)
    {
        using var doc = await Get("https://api.spotify.com/v1/me/player/currently-playing");
        if (doc == null || !doc.RootElement.TryGetProperty("item", out var item) || item.ValueKind != JsonValueKind.Object) return null;
        if (!string.Equals(Str(item, "name"), title, StringComparison.OrdinalIgnoreCase)) return null;
        return Images(item).OrderByDescending(i => i.w).Select(i => i.url).FirstOrDefault();
    }

    // ---- HTTP ----

    static async Task<JsonDocument?> Get(string url)
    {
        if (!IsConnected) return null;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            var token = await AccessToken();
            if (token == null) return null;
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, url);
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                using var res = await Http.SendAsync(req);
                if (res.StatusCode == HttpStatusCode.Unauthorized) { _access = null; continue; }
                if (res.StatusCode == HttpStatusCode.NoContent || !res.IsSuccessStatusCode) return null;
                return JsonDocument.Parse(await res.Content.ReadAsStringAsync());
            }
            catch (Exception ex)
            {
                Log.Write("Spotify request failed: " + ex.Message);
                return null;
            }
        }
        return null;
    }

    /// <summary>A command (PUT/POST/DELETE without a body). True when Spotify accepted it.</summary>
    static async Task<bool> Send(HttpMethod method, string url)
    {
        if (!IsConnected) return false;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            var token = await AccessToken();
            if (token == null) return false;
            try
            {
                using var req = new HttpRequestMessage(method, url) { Content = new ByteArrayContent([]) };
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                using var res = await Http.SendAsync(req);
                if (res.StatusCode == HttpStatusCode.Unauthorized) { _access = null; continue; }
                if (res.IsSuccessStatusCode) return true;
                var body = await res.Content.ReadAsStringAsync();
                Log.Write($"Spotify {method} {new Uri(url).AbsolutePath} failed ({(int)res.StatusCode}): {(body.Length > 200 ? body[..200] : body)}");
                return false;
            }
            catch (Exception ex)
            {
                Log.Write("Spotify request failed: " + ex.Message);
                return false;
            }
        }
        return false;
    }

    static async Task<string?> AccessToken()
    {
        await TokenGate.WaitAsync();
        try
        {
            if (_access != null && DateTimeOffset.UtcNow < _expires - TimeSpan.FromMinutes(1)) return _access;
            var id = Id;
            if (_refresh == null || id == null) return null;
            return await TokenRequest(new() { ["grant_type"] = "refresh_token", ["refresh_token"] = _refresh, ["client_id"] = id }) ? _access : null;
        }
        finally { TokenGate.Release(); }
    }

    static async Task<bool> TokenRequest(Dictionary<string, string> form)
    {
        try
        {
            using var res = await Http.PostAsync("https://accounts.spotify.com/api/token", new FormUrlEncodedContent(form));
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
            {
                Log.Write($"Spotify token request failed ({(int)res.StatusCode}): {body}");
                if (form["grant_type"] == "refresh_token" && res.StatusCode == HttpStatusCode.BadRequest) Disconnect();
                return false;
            }
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            _access = Str(root, "access_token");
            _expires = DateTimeOffset.UtcNow.AddSeconds(root.TryGetProperty("expires_in", out var e) && e.TryGetInt32(out var s) ? s : 3600);
            if (Str(root, "refresh_token") is { } refresh) _refresh = refresh; // Spotify may rotate it
            if (Str(root, "scope") is { } scope) _granted = scope;
            File.WriteAllText(TokenFile, JsonSerializerSafe(_refresh, _granted));
            return _access != null;
        }
        catch (Exception ex)
        {
            Log.Write("Spotify token request failed: " + ex.Message);
            return false;
        }
    }

    static string JsonSerializerSafe(string? refresh, string scope)
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            w.WriteString("refresh_token", refresh);
            w.WriteString("scope", scope);
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    // ---- JSON helpers ----

    static IEnumerable<(string url, int w)> Images(JsonElement item)
    {
        JsonElement images;
        if (item.TryGetProperty("album", out var album) && album.TryGetProperty("images", out images)) { }
        else if (!item.TryGetProperty("images", out images)) yield break;
        if (images.ValueKind != JsonValueKind.Array) yield break;
        foreach (var img in images.EnumerateArray())
        {
            var url = Str(img, "url");
            int w = img.TryGetProperty("width", out var wv) && wv.TryGetInt32(out var wi) ? wi : 0;
            if (url != null) yield return (url, w);
        }
    }

    /// <summary>The smallest image that's still sharp on the phone (Spotify sends 640, 300 and 64).</summary>
    static string? SmallImage(JsonElement item)
    {
        var imgs = Images(item).ToList();
        return imgs.Where(i => i.w >= 64).OrderBy(i => i.w).Select(i => i.url).FirstOrDefault() ?? imgs.Select(i => i.url).FirstOrDefault();
    }

    static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    static string B64Url(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
