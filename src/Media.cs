using Windows.Media.Control;
using Windows.Storage.Streams;
using PlaybackStatus = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;

namespace CapDeck;

/// <summary>Snapshot of what's playing, as sent to the phone.</summary>
sealed class MediaInfo
{
    public bool Has;
    public string Aumid = "", App = "", Title = "", Artist = "", Album = "";
    public bool Playing, CanPrev, CanNext;
    public long PosMs, DurMs;
    /// <summary>When PosMs was measured, so the position can be advanced while playing.</summary>
    public DateTimeOffset At = DateTimeOffset.Now;
    public string? ArtId;

    public long PositionNow()
    {
        long p = PosMs + (Playing ? (long)(DateTimeOffset.Now - At).TotalMilliseconds : 0);
        if (DurMs > 0) p = Math.Min(p, DurMs);
        return Math.Max(0, p);
    }
}

/// <summary>
/// Follows Windows' media sessions (the same source as the volume flyout). Purely event-driven:
/// Windows calls us when a track, play state or position changes; nothing is polled.
/// </summary>
sealed class Media
{
    GlobalSystemMediaTransportControlsSessionManager? _manager;
    readonly List<Session> _subscribed = new();
    readonly SemaphoreSlim _gate = new(1, 1);
    Timer? _debounce;
    volatile bool _resubscribe = true;
    Session? _session;
    string? _stickyAumid;

    public MediaInfo Info { get; private set; } = new();
    public byte[]? Art { get; private set; }
    public string ArtType { get; private set; } = "image/jpeg";
    public event Action<MediaInfo, bool>? Changed; // info, app changed

    public async Task StartAsync()
    {
        try { _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync(); }
        catch (Exception ex)
        {
            Log.Write("Media sessions unavailable: " + ex.Message);
            return;
        }
        _debounce = new Timer(_ => _ = RefreshAsync());
        _manager.SessionsChanged += (_, _) => { _resubscribe = true; Kick(); };
        _manager.CurrentSessionChanged += (_, _) => Kick();
        Kick();
    }

    // Several events usually arrive together (new track = title + art + timeline); collapse them.
    void Kick() => _debounce?.Change(120, Timeout.Infinite);

    /// <summary>
    /// Reads the player again a few times over the next seconds. For songs started through Spotify's Web API (a jump in
    /// Up next, a song from the Music panel): Spotify tells Windows the song changed while still giving the old one's
    /// details, then updates them without telling it again.
    /// </summary>
    public void Nudge()
    {
        foreach (var ms in new[] { 400, 1000, 2000, 3500, 6000 }) _ = Task.Delay(ms).ContinueWith(_ => { _artDirty = true; Kick(); });
    }

    void OnSessionEvent(Session s, object e) => Kick();

    // The song's details changed: a new song, or the same song switching between its music video and audio, which
    // changes the picture. Look at the cover again (play/pause and progress events don't need that).
    void OnMediaProperties(Session s, object e) { _artDirty = true; Kick(); }

    void Resubscribe()
    {
        foreach (var s in _subscribed)
        {
            try
            {
                s.MediaPropertiesChanged -= OnMediaProperties;
                s.PlaybackInfoChanged -= OnSessionEvent;
                s.TimelinePropertiesChanged -= OnSessionEvent;
            }
            catch { }
        }
        _subscribed.Clear();
        foreach (var s in _manager!.GetSessions())
        {
            s.MediaPropertiesChanged += OnMediaProperties;
            s.PlaybackInfoChanged += OnSessionEvent;
            s.TimelinePropertiesChanged += OnSessionEvent;
            _subscribed.Add(s);
        }
    }

    /// <summary>Which session the deck shows: something playing (Spotify first), else the last one shown, else Spotify, else Windows' pick.</summary>
    Session? Pick()
    {
        var sessions = _manager!.GetSessions();
        Session? best = null;
        foreach (var s in sessions)
        {
            if (!IsPlaying(s)) continue;
            if (best == null || (IsSpotify(s) && !IsSpotify(best))) best = s;
        }
        best ??= sessions.FirstOrDefault(s => s.SourceAppUserModelId == _stickyAumid);
        best ??= sessions.FirstOrDefault(IsSpotify);
        best ??= _manager.GetCurrentSession();
        return best;
    }

    static bool IsPlaying(Session s)
    {
        try { return s.GetPlaybackInfo().PlaybackStatus == PlaybackStatus.Playing; }
        catch { return false; }
    }

    static bool IsSpotify(Session s) => s.SourceAppUserModelId.Contains("spotify", StringComparison.OrdinalIgnoreCase);

    async Task RefreshAsync()
    {
        if (_manager == null) return;
        await _gate.WaitAsync();
        try
        {
            if (_resubscribe) { _resubscribe = false; Resubscribe(); }
            var s = Pick();
            _session = s;
            var info = new MediaInfo();

            if (s != null)
            {
                info.Has = true;
                info.Aumid = s.SourceAppUserModelId;
                info.App = AppName(info.Aumid);
                _stickyAumid = info.Aumid;

                var pb = s.GetPlaybackInfo();
                info.Playing = pb.PlaybackStatus == PlaybackStatus.Playing;
                info.CanPrev = pb.Controls.IsPreviousEnabled;
                info.CanNext = pb.Controls.IsNextEnabled;

                var tl = s.GetTimelineProperties();
                var dur = tl.EndTime - tl.StartTime;
                info.DurMs = Math.Max(0, (long)dur.TotalMilliseconds);
                var pos = tl.Position;
                // Apps only report position when it jumps; advance it by the time since their last report.
                if (info.Playing && tl.LastUpdatedTime.Year > 2000) pos += DateTimeOffset.Now - tl.LastUpdatedTime;
                info.PosMs = Math.Max(0, (long)pos.TotalMilliseconds);
                if (info.DurMs > 0) info.PosMs = Math.Min(info.PosMs, info.DurMs);
                info.At = DateTimeOffset.Now;

                GlobalSystemMediaTransportControlsSessionMediaProperties? props = null;
                try { props = await s.TryGetMediaPropertiesAsync(); } catch { }
                if (props != null)
                {
                    info.Title = props.Title ?? "";
                    info.Artist = props.Artist ?? "";
                    info.Album = props.AlbumTitle ?? "";

                    // Covers are read when the song or its details change (plus a few seconds of re-checks), and at most
                    // every 4 s otherwise, never in game mode: players fire several events a minute while playing, and
                    // Spotify can swap the picture (music video <-> audio) without saying so. An unchanged picture isn't
                    // decoded again, and a saved Spotify cover isn't even read.
                    var trackKey = info.Aumid + "|" + info.Title + "|" + info.Artist;
                    bool artDue = trackKey != _artTrackKey || DateTimeOffset.Now < _artRecheckUntil || _artDirty
                        || DateTimeOffset.Now - _artCheckedAt > TimeSpan.FromSeconds(4);
                    if (!GameMode && artDue)
                    {
                    _artTrackKey = trackKey;
                    _artDirty = false;
                    _artCheckedAt = DateTimeOffset.Now;
                    // Spotify songs: the album cover from Spotify's Web API (saved per song) beats the picture the app gives
                    // Windows, which is a frame of the video while a music video plays.
                    bool spotifySong = SpotifyCoversEnabled?.Invoke() == true && IsSpotifyAumid(info.Aumid) && info.Title.Length > 0 && info.Artist.Length > 0;
                    string? key = spotifySong ? SpotifyCovers.Key(info.Artist, info.Title) : null;
                    var found = key != null ? SpotifyCovers.Cached(key) : null;
                    if (found != null)
                    {
                        SetArt(found);
                        _rawArtId = null;
                    }
                    else
                    {
                        await LoadArt(props.Thumbnail, trackKey);
                        if (key != null && Spotify.IsConnected && SpotifyCovers.ShouldLookUp(key))
                        {
                            string title = info.Title;
                            _ = Task.Run(async () => { if (await SpotifyCovers.Fetch(key, title)) { _artDirty = true; Kick(); } });
                        }
                    }
                    }
                }
                info.ArtId = Art != null && !GameMode ? _artId : null;
            }
            else
            {
                Art = null;
                _artId = null;
            }

            bool appChanged = info.Aumid != Info.Aumid;
            bool trackChanged = info.Title != Info.Title || info.Artist != Info.Artist || appChanged;
            Info = info;
            Changed?.Invoke(info, appChanged);
            // Spotify often swaps in the new cover a few seconds after the new title, without another event. Look again.
            if (trackChanged && info.Has)
            {
                _artRecheckUntil = DateTimeOffset.Now.AddSeconds(6.5);
                _ = Task.Delay(700).ContinueWith(_ => Kick());
                _ = Task.Delay(1500).ContinueWith(_ => Kick());
                _ = Task.Delay(5000).ContinueWith(_ => Kick());
            }
        }
        catch (Exception ex) { Log.Write("Media refresh failed: " + ex.Message); }
        finally { _gate.Release(); }
    }

    string? _artId;

    // Recent covers by id, so a phone that asks for the previous one during a track change still gets it.
    readonly Dictionary<string, byte[]> _recentArt = new();
    readonly Queue<string> _recentOrder = new();
    string? _rawArtId;

    public byte[]? ArtById(string id)
    {
        lock (_recentArt) return _recentArt.TryGetValue(id, out var b) ? b : null;
    }

    // Small copies of recent covers (for the dock), made the first time the phone asks for one.
    readonly Dictionary<string, byte[]> _smallArt = new();

    public async Task<byte[]?> SmallArtById(string id)
    {
        lock (_smallArt) if (_smallArt.TryGetValue(id, out var cached)) return cached;
        var full = ArtById(id);
        if (full == null) return null;
        var small = await CoverArt.Small(full) ?? full;
        lock (_smallArt)
        {
            if (_smallArt.Count >= 6) _smallArt.Clear();
            _smallArt[id] = small;
        }
        return small;
    }

    // The last picture of the current song that was a cover, not a video frame.
    string? _coverTrackKey;
    byte[]? _trackCover;

    async Task LoadArt(IRandomAccessStreamReference? thumb, string trackKey)
    {
        if (thumb == null) { Art = null; _artId = null; _rawArtId = null; return; }
        try
        {
            using var ras = await thumb.OpenReadAsync();
            if (ras.Size == 0 || ras.Size > 4_000_000) return;
            var raw = new byte[ras.Size];
            using (var stream = ras.AsStreamForRead())
            {
                int read = 0;
                while (read < raw.Length)
                {
                    int n = await stream.ReadAsync(raw.AsMemory(read));
                    if (n == 0) break;
                    read += n;
                }
            }
            // Same picture as last time: skip the decode work.
            var rawId = Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(raw))[..16].ToLowerInvariant();
            if (rawId == _rawArtId && Art != null) return;
            _rawArtId = rawId;

            var (clean, videoFrame) = await CoverArt.Thumbnail(raw);
            var art = clean ?? raw;
            if (videoFrame && _coverTrackKey == trackKey && _trackCover != null)
            {
                // The song switched to its music video: keep the cover it had.
                SetArt(_trackCover);
                return;
            }
            if (!videoFrame) { _coverTrackKey = trackKey; _trackCover = art; }
            SetArt(art);
        }
        catch (Exception ex) { Log.Write("Cover art unavailable: " + ex.Message); }
    }

    void SetArt(byte[] art)
    {
        var id = Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(art))[..16].ToLowerInvariant();
        Art = art;
        ArtType = art.Length > 3 && art[0] == 0x89 && art[1] == 0x50 ? "image/png" : "image/jpeg";
        _artId = id;
        lock (_recentArt)
        {
            if (_recentArt.TryAdd(id, art)) _recentOrder.Enqueue(id);
            while (_recentOrder.Count > 3) _recentArt.Remove(_recentOrder.Dequeue());
        }
    }

    string? _artTrackKey;
    DateTimeOffset _artRecheckUntil;
    DateTimeOffset _artCheckedAt;
    volatile bool _artDirty;
    volatile bool _gameMode;

    /// <summary>While a game runs, covers aren't loaded or looked up. Turning it off fetches the current cover.</summary>
    public bool GameMode
    {
        get => _gameMode;
        set
        {
            if (_gameMode == value) return;
            _gameMode = value;
            if (!value) { _artDirty = true; Kick(); }
            else Kick(); // tell the phone the cover is paused
        }
    }

    /// <summary>Whether Spotify songs get their covers from Spotify's Web API; read from deck.json each time so changes apply live.</summary>
    public Func<bool>? SpotifyCoversEnabled { get; set; }

    static bool IsSpotifyAumid(string aumid) => aumid.Contains("spotify", StringComparison.OrdinalIgnoreCase);

    /// <summary>Play/pause, next or previous. Returns a message for the phone only when something went wrong.</summary>
    public async Task<string?> Command(string cmd)
    {
        var s = _session;
        if (s == null)
        {
            // No session yet: a media key wakes whichever player Windows last used.
            if (cmd == "toggle") { Keyboard.Send("PlayPause"); return null; }
            return "Nothing playing";
        }
        bool ok = false;
        try
        {
            ok = cmd switch
            {
                "toggle" => await s.TryTogglePlayPauseAsync(),
                "next" => await s.TrySkipNextAsync(),
                "prev" => await s.TrySkipPreviousAsync(),
                _ => false,
            };
        }
        catch (Exception ex) { Log.Write($"Media command '{cmd}' failed: {ex.Message}"); }
        return ok ? null : $"{Info.App} didn't respond";
    }

    public async Task Seek(long ms)
    {
        var s = _session;
        if (s == null) return;
        try { await s.TryChangePlaybackPositionAsync(TimeSpan.FromMilliseconds(Math.Max(0, ms)).Ticks); }
        catch (Exception ex) { Log.Write("Seek failed: " + ex.Message); }
    }

    /// <summary>Process that owns the audio for a media app, so the volume slider can target it.</summary>
    public static string? ProcessFor(string aumid)
    {
        var a = aumid.ToLowerInvariant();
        if (a.Contains("spotify")) return "Spotify";
        if (a.Contains("brave")) return "brave";
        if (a.Contains("msedge")) return "msedge";
        if (a.Contains("chrome")) return "chrome";
        if (a.Contains("firefox")) return "firefox";
        if (a.Contains("zunemusic") || a.Contains("media player")) return "Microsoft.Media.Player";
        if (a.EndsWith(".exe")) return Path.GetFileNameWithoutExtension(aumid);
        return null;
    }

    /// <summary>Colour theme for the player: Spotify green, or YouTube red for Brave (where YouTube is watched).</summary>
    public static string Theme(string aumid)
    {
        var a = aumid.ToLowerInvariant();
        if (a.Contains("spotify")) return "spotify";
        if (a.Contains("brave")) return "youtube";
        return "";
    }

    static string AppName(string aumid)
    {
        var a = aumid.ToLowerInvariant();
        if (a.Contains("spotify")) return "Spotify";
        if (a.Contains("brave")) return "YouTube";
        if (a.Contains("msedge")) return "Edge";
        if (a.Contains("chrome")) return "Chrome";
        if (a.Contains("firefox")) return "Firefox";
        if (a.Contains("zunemusic")) return "Media Player";
        var name = aumid.Split('!')[^1];
        if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
        name = name.Split('.', '_')[0];
        return name.Length > 0 ? char.ToUpperInvariant(name[0]) + name[1..] : "Media";
    }
}
