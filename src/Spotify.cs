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
    const string Scopes = "user-read-playback-state user-read-currently-playing user-modify-playback-state user-library-read user-library-modify playlist-read-private playlist-read-collaborative";
    const string Api = "https://api.spotify.com/v1/";
    static DateTimeOffset _expires;

    public static Func<string?>? ClientId { get; set; }
    static string? Id => ClientId?.Invoke() is { Length: > 0 } id ? id.Trim() : null;
    public static bool IsConfigured => Id != null;
    public static bool IsConnected => IsConfigured && _refresh != null;
    public static string RedirectUri => _redirect;
    /// <summary>Connected with the permissions for jumping, shuffle/repeat and Liked Songs (older logins only read).</summary>
    public static bool CanControl => IsConnected && _granted.Contains("user-modify-playback-state") && _granted.Contains("user-library-modify");
    /// <summary>Connected with the permission to list your playlists (logins before CapDeck 1.6 need a reconnect).</summary>
    public static bool CanBrowsePlaylists => IsConnected && _granted.Contains("playlist-read-private");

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
        _refresh = _access = _me = null;
        _granted = "";
        try { File.Delete(TokenFile); } catch { }
        Log.Write("Spotify disconnected");
    }

    public sealed record QueueItem(string Title, string Artist, string? Art, long DurationMs, string? Uri);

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
            long dur = it.TryGetProperty("duration_ms", out var d) && d.ValueKind == JsonValueKind.Number && d.TryGetInt64(out var dv) ? dv : 0;
            list.Add(new QueueItem(title, artist, SmallImage(it), dur, Str(it, "uri")));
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

    /// <summary>
    /// Jumps straight to the n-th song in Up next when it belongs to the playlist, album or Liked Songs that's
    /// playing: that list starts again at the song. False when it can't (a song queued by hand, radio, an artist,
    /// a playlist whose songs Spotify won't list): then the caller skips to it.
    /// </summary>
    public static async Task<(bool Jumped, QueueItem? Target)> JumpTo(int n)
    {
        if (n < 2) return (false, null); // the next song: one skip is just as quick
        var queue = await Queue();
        var item = queue != null && n <= queue.Count ? queue[n - 1] : null;
        var target = item?.Uri;
        if (target == null) { Log.Write($"Up next jump to song {n}: Spotify gave no song there (queue has {queue?.Count ?? -1})"); return (false, item); }
        string? context;
        using (var doc = await Get(Api + "me/player"))
            context = doc != null && doc.RootElement.TryGetProperty("context", out var c) && c.ValueKind == JsonValueKind.Object ? Str(c, "uri") : null;
        if (context == null) { Log.Write($"Up next jump to song {n}: nothing is playing from a list, skipping instead"); return (false, item); }
        // Playlists Spotify makes for each listener (Daily Mix, Your Top Songs…): the API's copy isn't the one playing,
        // so a jump can land on another song. Those get there by skipping.
        if (context.StartsWith("spotify:playlist:37i9dQZ", StringComparison.Ordinal)) { Log.Write($"Up next jump to song {n}: {context} is made by Spotify for you, skipping instead"); return (false, item); }
        if (!await InContext(context, target)) { Log.Write($"Up next jump to song {n}: {target} isn't in {context}, skipping instead"); return (false, item); }
        Log.Write($"Up next jump to song {n}: straight to it in {context}");
        return (await Send(HttpMethod.Put, Api + "me/player/play", Body(w =>
        {
            w.WriteString("context_uri", context);
            w.WriteStartObject("offset"); w.WriteString("uri", target); w.WriteEndObject();
        })), item);
    }

    /// <summary>Whether the song is part of the playlist, album or Liked Songs (looked up, at most 500 songs in).</summary>
    static async Task<bool> InContext(string context, string track)
    {
        var parts = context.Split(':');
        if (context.EndsWith(":collection", StringComparison.Ordinal))
        {
            using var doc = await Get(Api + "me/library/contains?uris=" + Uri.EscapeDataString(track));
            return doc != null && doc.RootElement.ValueKind == JsonValueKind.Array && doc.RootElement.GetArrayLength() > 0 &&
                   doc.RootElement[0].ValueKind == JsonValueKind.True;
        }
        if (parts.Length != 3 || parts[1] is not ("playlist" or "album")) return false;
        for (int offset = 0; offset < 500; offset += PageSize)
        {
            var page = parts[1] == "album" ? await AlbumTracks(parts[2], null, offset) : await PlaylistItems(parts[2], offset);
            if (page == null) return false;
            if (page.Items.Any(t => t.Uri == track)) return true;
            if (offset + PageSize >= page.Total) return false;
        }
        return false;
    }

    /// <summary>Plays the n-th song in Up next (1 = the next one) by skipping n times.</summary>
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

    // ---- Spotify Connect: devices, and playing somewhere other than this laptop ----

    public sealed record Device(string Id, string Name, string Type, bool Active, int? Volume);

    /// <summary>Spotify on this laptop: Spotify names its devices after the computer.</summary>
    public static bool IsThisPc(Device d) =>
        d.Type.Equals("Computer", StringComparison.OrdinalIgnoreCase) &&
        (d.Name.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase) || d.Name.Equals(Dns.GetHostName(), StringComparison.OrdinalIgnoreCase));

    /// <summary>The devices Spotify can play on right now (each one's Spotify has to be awake). Null if Spotify can't be reached.</summary>
    public static async Task<List<Device>?> Devices()
    {
        using var doc = await Get(Api + "me/player/devices");
        if (doc == null || !doc.RootElement.TryGetProperty("devices", out var ds) || ds.ValueKind != JsonValueKind.Array) return null;
        var list = new List<Device>();
        foreach (var d in ds.EnumerateArray())
        {
            if (d.TryGetProperty("is_restricted", out var r) && r.ValueKind == JsonValueKind.True) continue; // can't be controlled
            if (ParseDevice(d) is { } dev) list.Add(dev);
        }
        return list;
    }

    static Device? ParseDevice(JsonElement d)
    {
        var id = Str(d, "id");
        if (id == null) return null;
        int? vol = d.TryGetProperty("volume_percent", out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var vi) ? vi : null;
        return new Device(id, Str(d, "name") ?? "Device", Str(d, "type") ?? "", d.TryGetProperty("is_active", out var a) && a.ValueKind == JsonValueKind.True, vol);
    }

    /// <summary>Moves playback to the device and keeps it playing.</summary>
    public static Task<bool> Transfer(string deviceId) =>
        Send(HttpMethod.Put, Api + "me/player", Body(w =>
        {
            w.WriteStartArray("device_ids"); w.WriteStringValue(deviceId); w.WriteEndArray();
            w.WriteBoolean("play", true);
        }));

    public sealed record Playback(Device? Device, bool Playing, long PosMs, long DurMs, string Title, string Artist, string Album,
                                  string? Cover, string? Uri, DateTimeOffset At)
    {
        public long PositionNow()
        {
            long p = PosMs + (Playing ? (long)(DateTimeOffset.Now - At).TotalMilliseconds : 0);
            return Math.Max(0, DurMs > 0 ? Math.Min(p, DurMs) : p);
        }
    }

    /// <summary>What Spotify is playing, and where. Null if nothing (or Spotify can't be reached).</summary>
    public static async Task<Playback?> Now()
    {
        using var doc = await Get(Api + "me/player");
        if (doc == null) return null;
        var root = doc.RootElement;
        var dev = root.TryGetProperty("device", out var d) && d.ValueKind == JsonValueKind.Object ? ParseDevice(d) : null;
        bool playing = root.TryGetProperty("is_playing", out var ip) && ip.ValueKind == JsonValueKind.True;
        long pos = root.TryGetProperty("progress_ms", out var pm) && pm.ValueKind == JsonValueKind.Number && pm.TryGetInt64(out var pv) ? pv : 0;
        if (!root.TryGetProperty("item", out var item) || item.ValueKind != JsonValueKind.Object)
            return new Playback(dev, playing, pos, 0, "", "", "", null, null, DateTimeOffset.Now);
        string album = item.TryGetProperty("album", out var al) && al.ValueKind == JsonValueKind.Object ? Str(al, "name") ?? "" : "";
        if (album.Length == 0 && item.TryGetProperty("show", out var show)) album = Str(show, "name") ?? "";
        long dur = item.TryGetProperty("duration_ms", out var dm) && dm.ValueKind == JsonValueKind.Number && dm.TryGetInt64(out var dv) ? dv : 0;
        var cover = Images(item).OrderByDescending(i => i.w).Select(i => i.url).FirstOrDefault();
        return new Playback(dev, playing, pos, dur, Str(item, "name") ?? "", Artists(item), album, cover, Str(item, "uri"), DateTimeOffset.Now);
    }

    public static Task<bool> Pause() => Send(HttpMethod.Put, Api + "me/player/pause");
    public static Task<bool> Resume() => Send(HttpMethod.Put, Api + "me/player/play");
    public static Task<bool> Next() => Send(HttpMethod.Post, Api + "me/player/next");
    public static Task<bool> Previous() => Send(HttpMethod.Post, Api + "me/player/previous");
    public static Task<bool> Seek(long ms) => Send(HttpMethod.Put, Api + "me/player/seek?position_ms=" + Math.Max(0, ms));
    public static Task<bool> SetVolume(int percent, string? deviceId) =>
        Send(HttpMethod.Put, Api + "me/player/volume?volume_percent=" + Math.Clamp(percent, 0, 100) +
                             (deviceId != null ? "&device_id=" + Uri.EscapeDataString(deviceId) : ""));

    // ---- Your music: Liked Songs, playlists, albums, search ----

    public sealed record Track(string Uri, string Title, string Artist, string? Art, long Dur);
    /// <summary>A playlist or an album. Sub is the line under its name; Mine: a playlist you made or share.</summary>
    public sealed record Coll(string Id, string Uri, string Name, string Sub, string? Art, int Count, bool Mine);
    public sealed record Page<T>(List<T> Items, int Total);

    const int PageSize = 50;
    static string? _me;

    /// <summary>Your Spotify user id (for your playlists and Liked Songs).</summary>
    static async Task<string?> Me()
    {
        if (_me != null) return _me;
        using var doc = await Get(Api + "me");
        return _me = doc == null ? null : Str(doc.RootElement, "id");
    }

    /// <summary>Liked Songs, newest first, 50 at a time.</summary>
    public static async Task<Page<Track>?> Liked(int offset)
    {
        using var doc = await Get(Api + $"me/tracks?limit={PageSize}&offset={Math.Max(0, offset)}");
        return doc == null ? null : Tracks(doc.RootElement, null);
    }

    /// <summary>Your playlists (made, followed and shared), as Spotify orders them.</summary>
    public static async Task<Page<Coll>?> Playlists(int offset)
    {
        var me = await Me();
        using var doc = await Get(Api + $"me/playlists?limit={PageSize}&offset={Math.Max(0, offset)}");
        if (doc == null) return null;
        var root = doc.RootElement;
        var list = new List<Coll>();
        if (root.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
        {
            foreach (var p in items.EnumerateArray())
                if (p.ValueKind == JsonValueKind.Object && ParsePlaylist(p, me) is { } c) list.Add(c); // Spotify leaves holes
        }
        else Log.Write("Spotify playlists: unexpected answer " + Short(root.GetRawText()));
        return new Page<Coll>(list, Total(root));
    }

    /// <summary>A playlist's songs. Null when Spotify won't share them (playlists Spotify made, or another person's).</summary>
    public static async Task<Page<Track>?> PlaylistItems(string id, int offset)
    {
        var q = $"?limit={PageSize}&offset={Math.Max(0, offset)}";
        var pid = Uri.EscapeDataString(id);
        using var doc = await Get(Api + $"playlists/{pid}/items{q}") ?? await Get(Api + $"playlists/{pid}/tracks{q}");
        return doc == null ? null : Tracks(doc.RootElement, null);
    }

    /// <summary>An album's songs. They carry no pictures: the album's cover goes on each.</summary>
    public static async Task<Page<Track>?> AlbumTracks(string id, string? art, int offset)
    {
        using var doc = await Get(Api + $"albums/{Uri.EscapeDataString(id)}/tracks?limit={PageSize}&offset={Math.Max(0, offset)}");
        return doc == null ? null : Tracks(doc.RootElement, art);
    }

    /// <summary>Songs ("track"), albums or playlists matching the words; Spotify sends at most 10 at a time.</summary>
    public static async Task<(Page<Track>? Tracks, Page<Coll>? Colls)> Search(string text, string kind, int offset)
    {
        kind = kind is "album" or "playlist" ? kind : "track";
        using var doc = await Get(Api + $"search?q={Uri.EscapeDataString(text)}&type={kind}&limit=10&offset={Math.Max(0, offset)}");
        if (doc == null || !doc.RootElement.TryGetProperty(kind + "s", out var res) || res.ValueKind != JsonValueKind.Object) return (null, null);
        if (kind == "track") return (Tracks(res, null), null);
        var me = kind == "playlist" ? await Me() : null;
        var list = new List<Coll>();
        if (res.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
            foreach (var it in items.EnumerateArray())
            {
                if (it.ValueKind != JsonValueKind.Object) continue; // Spotify leaves holes for playlists it can't show
                if (kind == "playlist") { if (ParsePlaylist(it, me) is { } p) list.Add(p); continue; }
                var id = Str(it, "id");
                var uri = Str(it, "uri");
                if (id == null || uri == null) continue;
                int n = it.TryGetProperty("total_tracks", out var tt) && tt.ValueKind == JsonValueKind.Number && tt.TryGetInt32(out var tv) ? tv : 0;
                list.Add(new Coll(id, uri, Str(it, "name") ?? "", Artists(it), MidImage(it), n, false));
            }
        return (null, new Page<Coll>(list, Total(res)));
    }

    /// <summary>
    /// Plays a playlist or album (context), from one of its songs (fromUri) or shuffled; or a list of songs (uris).
    /// context "liked" is Liked Songs. With nothing playing anywhere Spotify has no device to use, so then it starts
    /// on this laptop (or the first device Spotify knows).
    /// </summary>
    public static async Task<bool> Play(string? context, string? fromUri, IReadOnlyList<string>? uris, bool shuffle)
    {
        if (context == "liked")
        {
            var me = await Me();
            context = me != null ? $"spotify:user:{me}:collection" : null;
        }
        if (context == null && (uris == null || uris.Count == 0)) return false;
        string body(bool asList) => Body(w =>
        {
            if (!asList && context != null)
            {
                w.WriteString("context_uri", context);
                if (fromUri != null && !shuffle) { w.WriteStartObject("offset"); w.WriteString("uri", fromUri); w.WriteEndObject(); }
            }
            else
            {
                w.WriteStartArray("uris");
                foreach (var u in uris!.Take(100)) w.WriteStringValue(u);
                w.WriteEndArray();
            }
        });
        async Task<bool> start(string? device)
        {
            var url = Api + "me/player/play" + (device != null ? "?device_id=" + Uri.EscapeDataString(device) : "");
            if (context != null && await Send(HttpMethod.Put, url, body(false))) return true;
            // Liked Songs can't always be started as a whole: play the songs the phone has instead.
            return uris is { Count: > 0 } && await Send(HttpMethod.Put, url, body(true));
        }
        if (shuffle) await SetShuffle(true);
        if (await start(null)) return true;
        var devices = await Devices();
        var pick = devices?.FirstOrDefault(IsThisPc) ?? devices?.FirstOrDefault();
        return pick != null && await start(pick.Id);
    }

    /// <summary>Adds the song to the end of Up next.</summary>
    public static Task<bool> AddToQueue(string uri) => Send(HttpMethod.Post, Api + "me/player/queue?uri=" + Uri.EscapeDataString(uri));

    static Page<Track> Tracks(JsonElement page, string? art)
    {
        var list = new List<Track>();
        if (page.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
            foreach (var it in items.EnumerateArray())
            {
                if (it.ValueKind != JsonValueKind.Object) continue;
                // Saved songs and playlist entries wrap the song ("track", or "item" since 2026); search and albums don't.
                var t = it.TryGetProperty("item", out var i1) && i1.ValueKind == JsonValueKind.Object ? i1
                      : it.TryGetProperty("track", out var i2) && i2.ValueKind == JsonValueKind.Object ? i2 : it;
                if (t.TryGetProperty("is_local", out var loc) && loc.ValueKind == JsonValueKind.True) continue; // files on someone's own computer
                var uri = Str(t, "uri");
                if (uri == null || !uri.StartsWith("spotify:", StringComparison.Ordinal)) continue;
                long dur = t.TryGetProperty("duration_ms", out var d) && d.ValueKind == JsonValueKind.Number && d.TryGetInt64(out var dv) ? dv : 0;
                list.Add(new Track(uri, Str(t, "name") ?? "", Artists(t), SmallImage(t) ?? art, dur));
            }
        return new Page<Track>(list, Total(page));
    }

    static Coll? ParsePlaylist(JsonElement p, string? me)
    {
        var id = Str(p, "id");
        var uri = Str(p, "uri");
        if (id == null || uri == null) return null;
        string owner = "", ownerName = "";
        if (p.TryGetProperty("owner", out var o) && o.ValueKind == JsonValueKind.Object)
        {
            owner = Str(o, "id") ?? "";
            ownerName = Str(o, "display_name") ?? owner;
        }
        bool mine = (me != null && owner == me) || (p.TryGetProperty("collaborative", out var co) && co.ValueKind == JsonValueKind.True);
        int count = 0;
        foreach (var key in new[] { "items", "tracks" })
            if (p.TryGetProperty(key, out var tr) && tr.ValueKind == JsonValueKind.Object && tr.TryGetProperty("total", out var tt) && tt.ValueKind == JsonValueKind.Number && tt.TryGetInt32(out count)) break;
        var sub = mine || ownerName.Length == 0 ? (count == 1 ? "1 song" : $"{count:N0} songs") : "by " + ownerName;
        return new Coll(id, uri, Str(p, "name") ?? "", sub, MidImage(p), count, mine);
    }

    static string Artists(JsonElement item) =>
        item.TryGetProperty("artists", out var a) && a.ValueKind == JsonValueKind.Array
            ? string.Join(", ", a.EnumerateArray().Select(x => Str(x, "name")).OfType<string>())
            : item.TryGetProperty("show", out var show) ? Str(show, "name") ?? "" : "";

    static int Total(JsonElement page) => page.TryGetProperty("total", out var t) && t.ValueKind == JsonValueKind.Number && t.TryGetInt32(out var n) ? n : 0;

    /// <summary>A picture big enough for a grid tile (Spotify's 300 px one), else whatever there is.</summary>
    static string? MidImage(JsonElement item)
    {
        var imgs = Images(item).ToList();
        return imgs.Where(i => i.w >= 200).OrderBy(i => i.w).Select(i => i.url).FirstOrDefault() ?? imgs.Select(i => i.url).FirstOrDefault();
    }

    static string Body(Action<Utf8JsonWriter> write)
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            write(w);
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(ms.ToArray());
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
                if (res.StatusCode == HttpStatusCode.NoContent) return null;
                var text = await res.Content.ReadAsStringAsync();
                if (!res.IsSuccessStatusCode)
                {
                    Log.Write($"Spotify GET {new Uri(url).AbsolutePath} failed ({(int)res.StatusCode}): {Short(text)}");
                    return null;
                }
                return JsonDocument.Parse(text);
            }
            catch (Exception ex)
            {
                Log.Write("Spotify request failed: " + ex.Message);
                return null;
            }
        }
        return null;
    }

    /// <summary>A command (PUT/POST/DELETE, with a JSON body or none). True when Spotify accepted it.</summary>
    static async Task<bool> Send(HttpMethod method, string url, string? json = null)
    {
        if (!IsConnected) return false;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            var token = await AccessToken();
            if (token == null) return false;
            try
            {
                using var req = new HttpRequestMessage(method, url)
                {
                    Content = json != null ? new StringContent(json, Encoding.UTF8, "application/json") : new ByteArrayContent([]),
                };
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
            _expires = DateTimeOffset.UtcNow.AddSeconds(root.TryGetProperty("expires_in", out var e) && e.ValueKind == JsonValueKind.Number && e.TryGetInt32(out var s) ? s : 3600);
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
        if (item.TryGetProperty("album", out var album) && album.ValueKind == JsonValueKind.Object && album.TryGetProperty("images", out images)) { }
        else if (!item.TryGetProperty("images", out images)) yield break;
        if (images.ValueKind != JsonValueKind.Array) yield break;
        foreach (var img in images.EnumerateArray())
        {
            if (img.ValueKind != JsonValueKind.Object) continue;
            var url = Str(img, "url");
            int w = img.TryGetProperty("width", out var wv) && wv.ValueKind == JsonValueKind.Number && wv.TryGetInt32(out var wi) ? wi : 0;
            if (url != null) yield return (url, w);
        }
    }

    /// <summary>The smallest image that's still sharp on the phone (Spotify sends 640, 300 and 64).</summary>
    static string? SmallImage(JsonElement item)
    {
        var imgs = Images(item).ToList();
        return imgs.Where(i => i.w >= 64).OrderBy(i => i.w).Select(i => i.url).FirstOrDefault() ?? imgs.Select(i => i.url).FirstOrDefault();
    }

    static string Short(string s) => s.Length > 300 ? s[..300] : s;

    static string? Str(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    static string B64Url(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
