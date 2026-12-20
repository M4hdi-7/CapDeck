using System.Buffers;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CapDeck;

/// <summary>
/// A deliberately small HTTP + WebSocket server on a raw socket: serves the phone page and talks to it over one WebSocket.
/// Idle cost is one waiting accept and one waiting receive per connected phone.
/// </summary>
sealed partial class Server
{
    readonly Settings _settings;
    readonly DeckStore _store;
    readonly Media _media;
    readonly Claude _claude;
    readonly Codex _codex;
    Timer? _codexDebounce;
    readonly CancellationTokenSource _cts = new();
    Timer? _claudeDebounce;
    readonly List<Client> _clients = new();
    readonly object _lock = new();
    TcpListener? _listener;
    Timer? _runningTimer, _callTimer;
    string _lastRunning = "", _lastCall = "";
    readonly object _callLock = new();
    readonly SemaphoreSlim _actionGate = new(1, 1);

    // Game mode (saved in settings.json): "auto" follows the game detector, "on" is forced, "off" never switches on.
    Timer? _gameTimer, _idleTrimTimer, _usageTimer, _statsTimer, _batteryTimer;
    readonly Stats _stats = new();
    readonly object _statsLock = new();
    int _statsPeriod = Timeout.Infinite;
    volatile bool _gameActive;

    void CheckGame()
    {
        var mode = _settings.GameMode;
        bool active = mode == "on" || (mode == "auto" && ClientCount > 0 && Game.InFront(_store.Current.GameProcesses));
        if (active == _gameActive) return;
        _gameActive = active;
        _media.GameMode = active;
        Log.Write(active ? "Game mode on" : "Game mode off");
        if (active) Memory.Trim("game mode");
        Broadcast(GameJson());
        UpdateStatsTimer();
    }

    public string GameMode => _settings.GameMode;

    /// <summary>Game mode from the phone key or the tray: auto, on or off. Saved, so it lasts after a restart.</summary>
    public void SetGameMode(string mode)
    {
        if (!Settings.IsGameMode(mode)) return;
        _settings.SetGameMode(mode);
        Log.Write("Game mode setting: " + mode);
        UpdateGameTimer();
        CheckGame();
        Broadcast(GameJson());
    }

    /// <summary>The detector only runs in automatic mode, while a phone is connected.</summary>
    void UpdateGameTimer()
    {
        bool run = ClientCount > 0 && _settings.GameMode == "auto";
        _gameTimer?.Change(run ? 1000 : Timeout.Infinite, run ? 5000 : Timeout.Infinite);
    }

    /// <summary>Live tiles: sample every 2 s (5 s in game mode), and only while a phone shows a page with a tile.</summary>
    void UpdateStatsTimer()
    {
        bool wanted;
        lock (_lock) wanted = _clients.Any(c => c.WantsStats);
        int period = !wanted ? Timeout.Infinite : _gameActive ? 5000 : 2000;
        lock (_statsLock)
        {
            if (period == _statsPeriod) return;
            _statsPeriod = period;
            _statsTimer?.Change(period == Timeout.Infinite ? Timeout.Infinite : 0, period);
        }
    }

    void SendStats()
    {
        string json;
        lock (_statsLock) json = Json(j => _stats.Write(j));
        Client[] targets;
        lock (_lock) targets = _clients.Where(c => c.WantsStats).ToArray();
        foreach (var c in targets) _ = c.Send(json);
    }

    /// <summary>The app in front changed. Only sent when a page follows apps, and not while gaming.</summary>
    public void OnFocusChanged(string app)
    {
        if (ClientCount == 0 || _gameActive || !_store.Current.FollowsApps) return;
        Broadcast(FocusJson());
    }

    static string FocusJson() => Json(j => { j.WriteString("t", "focus"); j.WriteString("app", Focus.Current); });

    /// <summary>Plays the n-th queued song: straight there when Spotify allows it. Otherwise it can only skip one song at a time, so Spotify is muted on the
    /// laptop while it skips past the others, and unmuted once the chosen song has started.</summary>
    async Task<bool> SkipQuietly(int n)
    {
        var (jumped, target) = await Spotify.JumpTo(n);
        if (jumped) { _media.Nudge(); return true; } // straight there, when the song is in what's playing
        if (target != null) HoldMedia(target.Title); // the phone keeps showing the chosen song, not the ones skipped past
        var proc = n > 1 ? Media.ProcessFor(_media.Info.Aumid) : null;
        bool muted = proc != null && await Task.Run(() => Audio.MuteApp(proc, true));
        try
        {
            if (!await Spotify.SkipTo(n)) return false;
            if (target != null) await LandOn(target);
            return true;
        }
        finally
        {
            if (target != null) _media.Nudge();
            if (muted)
            {
                await Task.Delay(450); // let the last skip land before the sound comes back
                await Task.Run(() => Audio.MuteApp(proc!, false));
            }
        }
    }

    /// <summary>
    /// Spotify can drop skips sent close together, and stop short of the chosen song. Once it has settled, this looks where the song
    /// now is in Up next and skips the rest of the way, up to three times.
    /// </summary>
    async Task LandOn(Spotify.QueueItem target)
    {
        static bool Same(string? a, string? b) => a != null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        for (int round = 0; round < 3; round++)
        {
            // Settled once Spotify's answer and the laptop's player agree on the song (or one of them already has the chosen one).
            string? now = null;
            for (int wait = 0; wait < 6; wait++)
            {
                await Task.Delay(wait == 0 ? 900 : 600);
                now = (await Spotify.Now())?.Title;
                if (Same(now, target.Title) || Same(_media.Info.Title, target.Title)) { Log.Write($"Up next skip: landed on \"{target.Title}\""); return; }
                if (Same(now, _media.Info.Title)) break;
            }
            var queue = await Spotify.Queue();
            int k = queue?.FindIndex(q => q.Uri == target.Uri) ?? -1;
            if (k < 0) { Log.Write($"Up next skip: wanted \"{target.Title}\", playing \"{now}\", and it's no longer in Up next"); return; }
            Log.Write($"Up next skip: playing \"{now}\", \"{target.Title}\" is still {k + 1} away, skipping again");
            HoldMedia(target.Title);
            if (!await Spotify.SkipTo(k + 1)) return;
        }
    }

    sealed record MediaHold(string Title, DateTime Until);
    volatile MediaHold? _hold;

    /// <summary>For the next few seconds, sends the phone no song but the one titled so: Spotify is being skipped there.</summary>
    void HoldMedia(string title)
    {
        var hold = new MediaHold(title, DateTime.UtcNow.AddSeconds(9));
        _hold = hold;
        _ = Task.Delay(9200).ContinueWith(_ =>
        {
            if (_hold != hold) return;
            _hold = null;
            OnMediaChanged(_media.Info, false); // whatever is playing by now
        });
    }

    // ---------- laptop state, for the phone's rest screen ----------
    volatile bool _locked, _asleep;

    string PcJson() => Json(j =>
    {
        j.WriteString("t", "pc");
        j.WriteString("state", _asleep ? "asleep" : _locked ? "locked" : "on");
        // The laptop's battery, for the status corner of the dock in the Drive theme.
        if (Stats.Battery() is var (pct, charging)) { j.WriteNumber("bat", pct); j.WriteBoolean("charging", charging); }
    });

    /// <summary>Once a minute while a phone is connected: tell it when the battery level or charger changed.</summary>
    (int, bool)? _lastBattery;
    void CheckBattery()
    {
        if (ClientCount == 0) return;
        var b = Stats.Battery();
        if (b == _lastBattery) return;
        _lastBattery = b;
        Broadcast(PcJson());
    }

    /// <summary>From the tray window: the session locked or unlocked, or the laptop is going to sleep or woke up.</summary>
    public void OnSystemMessage(uint msg, int code)
    {
        const int WTS_SESSION_LOCK = 7, WTS_SESSION_UNLOCK = 8, PBT_APMSUSPEND = 4, PBT_APMRESUMESUSPEND = 7, PBT_APMRESUMEAUTOMATIC = 0x12;
        if (msg == 0x02B1 && code is WTS_SESSION_LOCK or WTS_SESSION_UNLOCK) _locked = code == WTS_SESSION_LOCK;
        else if (msg == 0x0218 && code == PBT_APMSUSPEND) _asleep = true;
        else if (msg == 0x0218 && code is PBT_APMRESUMESUSPEND or PBT_APMRESUMEAUTOMATIC) _asleep = false;
        else return;
        Log.Write($"Laptop: {(_asleep ? "asleep" : _locked ? "locked" : "on")}");
        if (ClientCount == 0) return;
        Broadcast(PcJson());
        // Going to sleep: give the message a moment to leave before Windows stops the network.
        if (_asleep) Thread.Sleep(400);
    }

    string GameJson() => Json(j =>
    {
        j.WriteString("t", "game");
        j.WriteBoolean("active", _gameActive);
        j.WriteString("mode", _settings.GameMode);
    });

    /// <summary>Changes whenever the phone page's files change, so an open phone reloads itself after an update.</summary>
    readonly string _webVersion = ComputeWebVersion();

    static string ComputeWebVersion()
    {
        try
        {
            using var sha = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA1);
            foreach (var f in Directory.GetFiles(Paths.Web).OrderBy(f => f, StringComparer.Ordinal))
                sha.AppendData(File.ReadAllBytes(f));
            return Convert.ToHexString(sha.GetHashAndReset())[..12];
        }
        catch { return DateTime.UtcNow.Ticks.ToString(); }
    }

    public event Action<int>? ClientsChanged;

    /// <summary>Puts text on the laptop clipboard; set by Program because it needs the tray window.</summary>
    public Func<string, Task<bool>>? CopyToClipboard { get; set; }

    Timer? _devicesDebounce;

    /// <summary>Called from a Core Audio thread when outputs change. Debounced: one switch fires several events.</summary>
    public void OnAudioDevicesChanged()
    {
        _devicesDebounce ??= new Timer(_ =>
        {
            if (ClientCount == 0) return;
            Broadcast(OutputsJson());
            Broadcast(VolumeJson());
        });
        _devicesDebounce.Change(300, Timeout.Infinite);
    }

    public Server(Settings settings, DeckStore store, Media media, Claude claude, Codex codex)
    {
        _settings = settings;
        _store = store;
        _media = media;
        _claude = claude;
        _codex = codex;
    }

    /// <summary>Codex wrote to its logs. Sent at most every 200 ms.</summary>
    public void OnCodexChanged()
    {
        _codexDebounce ??= new Timer(_ => { if (ClientCount > 0) Broadcast(CodexJson()); });
        _codexDebounce.Change(200, Timeout.Infinite);
    }

    string CodexJson() => Json(j => _codex.WriteJson(j));

    /// <summary>Claude's state changed. Tool calls can come in bursts, so send at most every 150 ms.</summary>
    public void OnClaudeChanged()
    {
        _claudeDebounce ??= new Timer(_ => { if (ClientCount > 0) Broadcast(ClaudeJson()); });
        _claudeDebounce.Change(150, Timeout.Infinite);
    }

    string ClaudeJson() => Json(j => _claude.WriteJson(j));

    /// <summary>Called by Media when the track, play state or position changes.</summary>
    MediaInfo? _lastSentMedia;

    public void OnMediaChanged(MediaInfo info, bool appChanged)
    {
        if (info.Has && Media.Theme(info.Aumid) == "spotify") _spotifyAumid = info.Aumid;
        if (_hold is { } hold)
        {
            if (DateTime.UtcNow < hold.Until && !(info.Has && string.Equals(info.Title, hold.Title, StringComparison.OrdinalIgnoreCase))) return;
            _hold = null;
        }
        if (ClientCount == 0) return;
        // Players report their position every few seconds. The phone advances the bar itself, so skip
        // updates that only confirm where it already is (within 1.5 s). Saves the phone's radio, too.
        var last = _lastSentMedia;
        if (last != null && !appChanged && last.Has == info.Has && last.Title == info.Title && last.Artist == info.Artist &&
            last.Album == info.Album && last.Playing == info.Playing && last.ArtId == info.ArtId && last.DurMs == info.DurMs &&
            last.CanPrev == info.CanPrev && last.CanNext == info.CanNext &&
            Math.Abs(last.PositionNow() - info.PositionNow()) < 1500)
            return;
        _lastSentMedia = info;
        Broadcast(MediaJson());
        if (appChanged) _ = Task.Run(() => Broadcast(VolumeJson()));
    }

    public int ClientCount { get { lock (_lock) return _clients.Count; } }

    public void Start()
    {
        _listener = new TcpListener(IPAddress.Any, _settings.Port);
        _listener.Start();
        _runningTimer = new Timer(_ => CheckRunning(force: false));
        _callTimer = new Timer(_ => CheckCall(force: false));
        _gameTimer = new Timer(_ => CheckGame());
        CheckGame(); // a saved "on" applies straight away (the detector timer only runs in automatic mode)
        _usageTimer = new Timer(_ => _ = _claude.RefreshUsage());
        _statsTimer = new Timer(_ => SendStats());
        _batteryTimer = new Timer(_ => CheckBattery(), null, 60_000, 60_000);
        _idleTrimTimer = new Timer(_ => { if (ClientCount == 0) Memory.Trim("no phone for a minute"); });
        StartRemoteWatch();
        _ = AcceptLoop();
        Log.Write($"Listening on port {_settings.Port}");
    }

    public void Stop()
    {
        _cts.Cancel();
        try { _listener?.Stop(); } catch { }
        _runningTimer?.Dispose();
        _callTimer?.Dispose();
        _statsTimer?.Dispose();
        _batteryTimer?.Dispose();
    }

    public void BroadcastDeck()
    {
        Broadcast(HelloJson());
        // Button ids can change (a key pinned to the dock is a new one): send the running apps again.
        _ = Task.Run(() => CheckRunning(force: true));
    }

    async Task AcceptLoop()
    {
        while (!_cts.IsCancellationRequested)
        {
            TcpClient tcp;
            try { tcp = await _listener!.AcceptTcpClientAsync(_cts.Token); }
            catch { break; }
            _ = Task.Run(() => Handle(tcp));
        }
    }

    async Task Handle(TcpClient tcp)
    {
        using (tcp)
        {
            try
            {
                tcp.NoDelay = true;
                var stream = tcp.GetStream();
                Request? req;
                using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
                    req = await Request.Read(stream, timeout.Token);
                if (req == null) return;
                req.FromLoopback = tcp.Client.RemoteEndPoint is IPEndPoint ep && IPAddress.IsLoopback(ep.Address);
                if (!Net.HostAllowed(req.Headers.GetValueOrDefault("Host")))
                {
                    await Respond(stream, 403, "text/plain", "Unknown host name"u8.ToArray());
                    return;
                }

                if (req.Path == "/ws") await Session(stream, req);
                else await Serve(stream, req);
            }
            catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or WebSocketException) { }
            catch (Exception ex) { Log.Write("Connection error: " + ex); }
        }
    }

    // ---------- static files ----------

    async Task Serve(NetworkStream s, Request r)
    {
        // Claude Code hooks and status line. Only from this PC, and never from a browser (browsers always send Origin
        // on a cross-site POST): nothing on the network or on a web page may fake Claude's state.
        if (r.Method == "POST" && r.Path is "/claude/hook" or "/claude/status")
        {
            if (!r.FromLoopback || r.Headers.ContainsKey("Origin")) { await Respond(s, 403, "text/plain", "Local only"u8.ToArray()); return; }
            if (r.Path == "/claude/hook")
            {
                _claude.OnHook(r.Body);
                await Respond(s, 200, "text/plain", []);
            }
            else
            {
                var line = _claude.OnStatus(r.Body);
                await Respond(s, 200, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes(line));
            }
            return;
        }

        if (Editor.Handles(r.Path))
        {
            await Editor.Handle(s, r, _store, _settings.Port);
            return;
        }

        if (r.Method is not ("GET" or "HEAD"))
        {
            await Respond(s, 405, "text/plain", "Method not allowed"u8.ToArray());
            return;
        }

        byte[]? body = null;
        string type = "application/octet-stream";
        bool immutable = false;
        switch (r.Path)
        {
            case "/":
            case "/index.html":
                // Stamp the version on the CSS and JS links so Safari can never keep an old copy.
                var html = ReadWeb("index.html");
                if (html != null)
                    body = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(html)
                        .Replace("/app.css\"", $"/app.css?v={_webVersion}\"").Replace("/app.js\"", $"/app.js?v={_webVersion}\""));
                type = "text/html; charset=utf-8";
                break;
            case "/pair":
                // The pairing page shows the secret link, so only the laptop itself may open it.
                if (!r.FromLoopback) { await Respond(s, 403, "text/plain", "Open this page on the laptop."u8.ToArray()); return; }
                body = Encoding.UTF8.GetBytes(PairPage());
                type = "text/html; charset=utf-8";
                break;
            case "/spotify/callback":
                body = Encoding.UTF8.GetBytes(await SpotifyCallback(r));
                type = "text/html; charset=utf-8";
                break;
            case "/apple-touch-icon.png":
                body = AppIcon.TouchPng; type = "image/png"; break;
            case "/favicon.png":
                body = AppIcon.FaviconPng; type = "image/png"; break;
            default:
                if (r.Path.StartsWith("/art/", StringComparison.Ordinal))
                {
                    // Cover art is addressed by its hash, so the phone can cache it forever. ?s=1: the small copy.
                    var artId = r.Path[5..];
                    var art = (r.Query("s") == "1" ? await _media.SmallArtById(artId) : _media.ArtById(artId)) ?? RemoteArtById(artId);
                    if (art != null)
                    {
                        body = art;
                        type = art.Length > 3 && art[0] == 0x89 && art[1] == 0x50 ? "image/png" : "image/jpeg";
                        immutable = true;
                    }
                }
                else if (r.Path.StartsWith("/icons/", StringComparison.Ordinal))
                {
                    var name = r.Path[7..];
                    var file = Path.Combine(Paths.IconCache, name);
                    if (SafeName(name) && File.Exists(file)) { body = File.ReadAllBytes(file); type = "image/png"; }
                }
                else
                {
                    var name = r.Path.TrimStart('/');
                    if (SafeName(name)) { body = ReadWeb(name); type = Mime(name); }
                }
                break;
        }

        if (body == null) await Respond(s, 404, "text/plain; charset=utf-8", "Not found"u8.ToArray());
        else await Respond(s, 200, type, body, headOnly: r.Method == "HEAD", immutable: immutable);
    }

    /// <summary>QR code for the phone link plus the one-time phone setup steps.</summary>
    string PairPage()
    {
        var url = _settings.PhoneUrl;
        var qr = Qr.Svg(url, 300) ?? "";
        var enc = System.Net.WebUtility.HtmlEncode(url);
        bool lan = !url.Contains("localhost");
        // The iPhone / Android switch is two radio buttons and CSS, so the page needs no script.
        return $$$"""
        <!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
        <title>Pair your phone · CapDeck</title>
        <style>
        *{box-sizing:border-box}body{margin:0;min-height:100vh;background:linear-gradient(#e4e4e0,#c9c9c3);color:#26262a;font:16px/1.5 "Segoe UI",system-ui,sans-serif;display:grid;place-items:center;padding:24px}
        .card{display:grid;grid-template-columns:auto minmax(0,420px);gap:36px;align-items:center;background:#ececE8;border-radius:22px;padding:32px;box-shadow:0 8px 0 #b3b3ac,0 18px 40px rgba(0,0,0,.25)}
        .qr{background:#fff;border-radius:14px;padding:10px;box-shadow:inset 0 0 0 1px #d6d6d0}.qr svg{display:block}
        h1{margin:0 0 6px;font-size:30px;letter-spacing:-.02em}.sub{margin:0 0 18px;color:#55554f}
        ol{margin:0;padding-left:22px}li{margin-bottom:9px}b{font-weight:700}
        .url{margin-top:18px;padding:10px 12px;border-radius:10px;background:#0e100d;color:#f1f1ea;font:13px ui-monospace,Consolas,monospace;overflow-wrap:anywhere}
        .warn{margin-top:14px;padding:10px 12px;border-radius:10px;background:#fff1c2;color:#5b4300;font-size:14px}
        .seg{display:inline-flex;background:#d6d6d0;border-radius:12px;padding:3px;gap:3px;margin-bottom:16px}
        input[name=phone]{position:absolute;opacity:0;pointer-events:none}
        .seg label{font-weight:600;font-size:15px;color:#55554f;padding:7px 18px;border-radius:9px;cursor:pointer}
        #p-ios:checked~.seg label[for=p-ios],#p-and:checked~.seg label[for=p-and]{background:#fff;color:#26262a;box-shadow:0 2px 0 #b3b3ac}
        #p-ios:focus-visible~.seg label[for=p-ios],#p-and:focus-visible~.seg label[for=p-and]{outline:2px solid #e8542f;outline-offset:1px}
        #p-ios:checked~.and,#p-and:checked~.ios{display:none}
        @media(max-width:760px){.card{grid-template-columns:1fr;justify-items:center}}
        </style></head><body><div class="card">
        <div class="qr">{{{qr}}}</div>
        <div><h1>Pair your phone</h1><p class="sub">Scan with the phone camera, on the same Wi-Fi as this laptop.</p>
        <input type="radio" name="phone" id="p-ios" checked><input type="radio" name="phone" id="p-and">
        <div class="seg"><label for="p-ios">iPhone</label><label for="p-and">Android</label></div>
        <ol class="ios">
        <li>Open the camera and tap the link that appears. It opens in <b>Safari</b>.</li>
        <li>Tap <b>Share → Add to Home Screen</b>, then open CapDeck from its new icon so it runs full screen.</li>
        <li>In Settings: <b>Display &amp; Brightness → Auto-Lock → Never</b>, and keep the phone on a charger.</li>
        <li>Optional: <b>Accessibility → Guided Access</b> keeps the phone locked to CapDeck.</li>
        <li>Turn the phone sideways. Tap the cover to open the big player; swipe the keys to change page.</li>
        </ol>
        <ol class="and">
        <li>Open the camera (or Google Lens) and tap the link that appears. It opens in <b>Chrome</b>.</li>
        <li>Tap <b>⋮ → Add to Home screen</b>, then open CapDeck from its new icon.</li>
        <li>Tap the deck once: it goes <b>full screen</b> and turns sideways.</li>
        <li>Keep the phone on a charger, and turn on <b>Developer options → Stay awake</b> so the screen stays on. (No Developer options? <b>Settings → About phone</b>, tap <b>Build number</b> 7 times.)</li>
        <li>Optional: <b>Settings → Security → App pinning</b> keeps the phone on CapDeck.</li>
        </ol>
        <div class="url">{{{enc}}}</div>
        {{{(lan ? "" : "<div class=\"warn\">This laptop doesn't seem to be on a network right now, so the link only works on this PC. Connect to Wi-Fi and reopen this page.</div>")}}}
        </div></div></body></html>
        """;
    }

    /// <summary>Spotify sends the browser here after you approve CapDeck. Only accepted from this PC.</summary>
    async Task<string> SpotifyCallback(Request r)
    {
        static string Page(string msg) =>
            $"<!doctype html><meta charset=utf-8><title>CapDeck</title><body style=\"font:18px system-ui;padding:40px;background:#dededa\"><h2>CapDeck</h2><p>{System.Net.WebUtility.HtmlEncode(msg)}</p>";
        if (!r.FromLoopback) return Page("This page only works on the laptop running CapDeck.");
        var error = r.Query("error");
        if (error != null) return Page("Spotify didn't connect: " + error);
        var ok = await Spotify.CompleteLogin(r.Query("code"), r.Query("state"));
        return Page(ok ? "Spotify is connected. You can close this tab; the queue shows on the phone when you open the player."
                       : "Spotify didn't connect. Try \"Connect Spotify\" in the tray menu again.");
    }

    static byte[]? ReadWeb(string name)
    {
        var file = Path.Combine(Paths.Web, name);
        return File.Exists(file) ? File.ReadAllBytes(file) : null;
    }

    static bool SafeName(string n) =>
        n.Length is > 0 and < 100 && !n.StartsWith('.') && n.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_');

    static string Mime(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".html" => "text/html; charset=utf-8",
        ".css" => "text/css; charset=utf-8",
        ".js" => "text/javascript; charset=utf-8",
        ".json" => "application/json",
        ".png" => "image/png",
        ".svg" => "image/svg+xml",
        _ => "application/octet-stream",
    };

    internal static async Task Respond(NetworkStream s, int status, string type, byte[] body, bool headOnly = false, bool immutable = false)
    {
        string reason = status switch { 200 => "OK", 400 => "Bad Request", 403 => "Forbidden", 404 => "Not Found", 405 => "Method Not Allowed", _ => "Error" };
        string cache = immutable ? "public, max-age=31536000, immutable" : "no-cache";
        var head = $"HTTP/1.1 {status} {reason}\r\nContent-Type: {type}\r\nContent-Length: {body.Length}\r\n" +
                   $"Cache-Control: {cache}\r\nX-Content-Type-Options: nosniff\r\nConnection: close\r\n\r\n";
        await s.WriteAsync(Encoding.ASCII.GetBytes(head));
        if (!headOnly) await s.WriteAsync(body);
    }

    // ---------- WebSocket session ----------

    async Task Session(NetworkStream s, Request r)
    {
        if (!r.Headers.TryGetValue("Sec-WebSocket-Key", out var wsKey) ||
            !string.Equals(r.Headers.GetValueOrDefault("Upgrade"), "websocket", StringComparison.OrdinalIgnoreCase))
        {
            await Respond(s, 400, "text/plain", "Expected a WebSocket upgrade"u8.ToArray());
            return;
        }

        var accept = Convert.ToBase64String(SHA1.HashData(Encoding.ASCII.GetBytes(wsKey.Trim() + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
        await s.WriteAsync(Encoding.ASCII.GetBytes(
            $"HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: {accept}\r\n\r\n"));

        using var ws = WebSocket.CreateFromStream(s, new WebSocketCreationOptions { IsServer = true, KeepAliveInterval = TimeSpan.FromSeconds(30) });
        var client = new Client(ws);

        if (!_settings.KeyMatches(r.Query("k")))
        {
            // Tell the page why, so it can show a useful message instead of retrying forever.
            await client.Send("{\"t\":\"denied\"}");
            await ws.CloseAsync(WebSocketCloseStatus.PolicyViolation, "Wrong pairing key", CancellationToken.None);
            return;
        }

        lock (_lock) _clients.Add(client);
        OnClientsChanged();
        try
        {
            await client.Send(HelloJson());
            await client.Send(MediaJson());
            await client.Send(ClaudeJson());
            await client.Send(CodexJson());
            await client.Send(GameJson());
            await client.Send(PcJson());
            if (_store.Current.FollowsApps) await client.Send(FocusJson());
            CheckRunning(force: true);
            _ = Task.Run(async () =>
            {
                await client.Send(VolumeJson());
                await client.Send(OutputsJson());
                CheckCall(force: true);
            });
            await Receive(client);
        }
        finally
        {
            lock (_lock) _clients.Remove(client);
            OnClientsChanged();
        }
    }

    async Task Receive(Client c)
    {
        var buffer = new byte[4096];
        using var message = new MemoryStream();
        while (c.Ws.State == WebSocketState.Open && !_cts.IsCancellationRequested)
        {
            var res = await c.Ws.ReceiveAsync(new ArraySegment<byte>(buffer), _cts.Token);
            if (res.MessageType == WebSocketMessageType.Close)
            {
                try { await c.Ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None); } catch { }
                return;
            }
            message.Write(buffer, 0, res.Count);
            if (message.Length > 64 * 1024) return;
            if (!res.EndOfMessage) continue;

            var bytes = message.ToArray();
            message.SetLength(0);
            // Numpad keys are typed in the order they arrive, right here; everything else runs alongside.
            if (bytes.AsSpan().IndexOf("\"t\":\"vk\""u8) >= 0)
            {
                try
                {
                    using var doc = JsonDocument.Parse(bytes);
                    if (doc.RootElement.TryGetProperty("k", out var k) && k.GetString() is { } key) Keyboard.Numpad(key);
                }
                catch (Exception ex) when (ex is JsonException or FormatException) { }
                continue;
            }
            _ = OnMessage(c, bytes);
        }
    }

    async Task OnMessage(Client c, byte[] bytes)
    {
        string? type, id, cmd, text, kind;
        string[]? list;
        double num = double.NaN;
        bool flag = false;
        try
        {
            using var doc = JsonDocument.Parse(bytes);
            var root = doc.RootElement;
            type = root.TryGetProperty("t", out var t) ? t.GetString() : null;
            id = root.TryGetProperty("id", out var i) ? i.GetString() : null;
            cmd = root.TryGetProperty("cmd", out var cm) ? cm.GetString() : null;
            text = root.TryGetProperty("text", out var tx) && tx.ValueKind == JsonValueKind.String ? tx.GetString() : null;
            kind = root.TryGetProperty("kind", out var kd) && kd.ValueKind == JsonValueKind.String ? kd.GetString() : null;
            list = root.TryGetProperty("list", out var ls) && ls.ValueKind == JsonValueKind.Array
                ? ls.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!).Take(100).ToArray()
                : null;
            flag = root.TryGetProperty("on", out var on) && on.ValueKind == JsonValueKind.True;
            if (root.TryGetProperty("v", out var v) && v.ValueKind == JsonValueKind.Number) num = v.GetDouble();
            else if (root.TryGetProperty("ms", out var ms) && ms.ValueKind == JsonValueKind.Number) num = ms.GetDouble();
        }
        catch (JsonException) { return; }

        if (type == "media" && cmd != null)
        {
            if (_remote is { } remote) { await RemoteMedia(c, cmd, remote); return; }
            var error = await _media.Command(cmd);
            if (error != null) await c.Send(Toast(error));
            return;
        }
        if (type == "view")
        {
            // The phone says whether the page it shows has live tiles.
            c.WantsStats = flag;
            UpdateStatsTimer();
            return;
        }
        if (type == "hi")
        {
            Log.Write($"Phone connected: page {(text ?? "?")} (current {_webVersion})");
            return;
        }
        if (type == "queue")
        {
            // The player opened: look where Spotify plays at the next tick, in case it moved to another device.
            if (_remote == null) _remoteNextCheck = DateTime.MinValue;
            await c.Send(await QueueJson());
            return;
        }
        if (type == "sp" && cmd != null)
        {
            // Spotify controls in the big player: jump to a queued song, shuffle, repeat, like.
            bool ok = cmd switch
            {
                "skip" when !double.IsNaN(num) => await SkipQuietly((int)num),
                "shuffle" => await Spotify.SetShuffle(flag),
                "repeat" => await Spotify.SetRepeat(text ?? "off"),
                "like" => await Spotify.Player() is { Uri: { } uri } && await Spotify.SetLiked(uri, flag),
                _ => false,
            };
            if (!ok) await c.Send(Toast(Spotify.CanControl ? "Spotify didn't respond" : "Reconnect Spotify in the tray menu"));
            // Spotify takes a moment to apply it; then send the fresh state (the skip also changes the song).
            await Task.Delay(cmd == "skip" ? 900 : 400);
            await c.Send(await QueueJson());
            return;
        }
        if (type == "devs")
        {
            await c.Send(await DevicesJson());
            return;
        }
        if (type == "xfer" && id != null)
        {
            await Transfer(c, id);
            return;
        }
        if (type == "aout" && id != null)
        {
            await SetLaptopOutput(c, id);
            return;
        }
        if (type == "lib" && cmd != null)
        {
            string lib;
            try { lib = await LibJson(cmd, id, text, kind, double.IsNaN(num) ? 0 : (int)num); }
            catch (Exception ex)
            {
                Log.Write($"Spotify list '{cmd}' failed: {ex}");
                lib = Json(j => { j.WriteString("t", "lib"); j.WriteString("cmd", cmd); if (id != null) j.WriteString("id", id); j.WriteNumber("off", 0); j.WriteString("err", "fail"); });
            }
            await c.Send(lib);
            return;
        }
        if (type == "play" && cmd != null)
        {
            await Play(c, cmd, id, text, flag, list);
            return;
        }
        if (type == "output")
        {
            var filter = _store.Current.OutputButton?.Action.Devices;
            await c.Send(Toast(await Task.Run(() => Actions.CycleOutput(filter))));
            return;
        }
        if (type == "type" && text != null)
        {
            if (text.Length == 0) return;
            if (text.Length > 5000) { await c.Send(Toast("Too long: 5000 characters at most")); return; }
            string result;
            if (cmd == "clip")
            {
                bool ok = CopyToClipboard != null && await CopyToClipboard(text);
                result = ok ? "Copied to laptop clipboard" : "Couldn't use the clipboard";
            }
            else
            {
                result = await Task.Run(() => Actions.TypeText(text));
            }
            await c.Send(Toast(result));
            return;
        }
        if (type == "seek" && !double.IsNaN(num))
        {
            if (_remote != null) { await Spotify.Seek((long)num); await Task.Delay(400); await RemoteCheck(); return; }
            await _media.Seek((long)num);
            return;
        }
        if (type == "vol" && !double.IsNaN(num))
        {
            if (_remote != null) { await RemoteVolume(num); return; }
            var info = _media.Info;
            await Task.Run(() => Audio.Set(info.Has ? Media.ProcessFor(info.Aumid) : null, info.App, (float)num));
            // Echo to other phones; the one dragging already shows the value.
            var json = VolumeJson();
            Client[] others;
            lock (_lock) others = _clients.Where(x => x != c).ToArray();
            foreach (var o in others) _ = o.Send(json);
            return;
        }

        if (type == "dock" && cmd != null)
        {
            // Pin or unpin from the phone (hold the dock). Saved to deck.json; the reload sends the new dock to every phone.
            string? problem;
            try { problem = await Task.Run(() => _store.EditDock(cmd, id, flag, double.IsNaN(num) ? 0 : (int)num)); }
            catch (Exception ex) { problem = "Couldn't save the dock: " + ex.Message; Log.Write("dock edit failed: " + ex.Message); }
            if (problem != null) await c.Send(Toast(problem));
            return;
        }

        if (type == "press" && id != null)
        {
            var button = _store.Current.Find(id);
            if (button == null)
            {
                await c.Send(Toast("That button no longer exists"));
                return;
            }
            if (button.Action.Type == "game")
            {
                // Auto -> On -> Off -> Auto.
                var next = _settings.GameMode switch { "auto" => "on", "on" => "off", _ => "auto" };
                SetGameMode(next);
                await c.Send(Toast(next switch { "on" => "Game mode on", "off" => "Game mode off", _ => "Game mode: automatic" }));
                return;
            }

            // One action at a time: two quick taps on a toggle (like Mic) must see each other's result.
            string message;
            await _actionGate.WaitAsync();
            try { message = await Task.Run(() => Actions.Run(button)); }
            finally { _actionGate.Release(); }
            await c.Send(Toast(message));
            if (button.Action.Type == "app")
                _ = Task.Delay(2500).ContinueWith(_ => CheckRunning(force: false));
            else if (button.Action.Type is "mic" or "teams")
                _ = Task.Run(() => CheckCall(force: false));
        }
    }

    void OnClientsChanged()
    {
        int n = ClientCount;
        // Only look at running apps and the mic while a phone is watching.
        _runningTimer?.Change(n > 0 ? 15000 : Timeout.Infinite, n > 0 ? 15000 : Timeout.Infinite);
        _callTimer?.Change(n > 0 ? 5000 : Timeout.Infinite, n > 0 ? 5000 : Timeout.Infinite);
        UpdateGameTimer();
        _idleTrimTimer?.Change(n == 0 ? 60000 : Timeout.Infinite, Timeout.Infinite);
        // Claude plan usage: right after a phone connects, then every 5 minutes while one is connected.
        _usageTimer?.Change(n > 0 ? 2000 : Timeout.Infinite, n > 0 ? 300000 : Timeout.Infinite);
        if (n == 0) { _lastRunning = ""; lock (_callLock) _lastCall = ""; }
        UpdateStatsTimer();
        ClientsChanged?.Invoke(n);
    }

    void CheckRunning(bool force)
    {
        if (ClientCount == 0 || _gameActive) return; // listing processes is the priciest check; skip it while gaming
        HashSet<string> names;
        try { names = Windows.RunningProcessNames(); }
        catch { return; }

        var ids = _store.Current.AllButtons
            .Where(b => b.ProcessName != null && names.Contains(b.ProcessName))
            .Select(b => b.Id).ToList();
        var key = string.Join(",", ids);
        if (!force && key == _lastRunning) return;
        _lastRunning = key;

        Broadcast(Json(j =>
        {
            j.WriteString("t", "running");
            j.WriteStartArray("ids");
            foreach (var i in ids) j.WriteStringValue(i);
            j.WriteEndArray();
        }));
    }

    /// <summary>Teams call (Teams is using the mic) and the Windows mic mute. A few Core Audio calls, every 5 s while a phone is connected.</summary>
    void CheckCall(bool force)
    {
        if (ClientCount == 0) return;
        bool inCall = Teams.InCall();
        bool? muted = Audio.MicMuted();
        lock (_callLock)
        {
            var key = $"{inCall}|{muted}";
            if (!force && key == _lastCall) return;
            _lastCall = key;
        }
        Broadcast(Json(j =>
        {
            j.WriteString("t", "call");
            j.WriteBoolean("inCall", inCall);
            j.WriteBoolean("micKnown", muted != null);
            j.WriteBoolean("muted", muted == true);
        }));
    }

    void Broadcast(string json)
    {
        Client[] all;
        lock (_lock) all = _clients.ToArray();
        foreach (var c in all) _ = c.Send(json);
    }

    // ---------- messages ----------

    string HelloJson()
    {
        var d = _store.Current;
        return Json(j =>
        {
            j.WriteString("t", "hello");
            j.WriteString("web", _webVersion);
            j.WriteString("host", Environment.MachineName);
            j.WriteString("name", Net.LocalName()); // the phone tries this name and moves to it if it can reach it
            j.WriteBoolean("clickSound", d.ClickSound);
            j.WriteString("theme", d.Theme);
            j.WriteBoolean("claude", _settings.ClaudePanel);
            j.WriteBoolean("codex", _settings.CodexPanel);
            j.WriteStartObject("dock");
            j.WriteBoolean("apps", d.DockApps);
            j.WriteNumber("max", d.DockMax);
            j.WriteStartArray("pinned");
            foreach (var o in d.DockOrder)
            {
                if (o is "claude" or "codex") j.WriteStringValue(o);
                else if (d.Find(o) is { } db) WriteButton(j, db);
            }
            j.WriteEndArray();
            j.WriteEndObject();
            j.WriteStartArray("pages");
            foreach (var p in d.Pages)
            {
                j.WriteStartObject();
                j.WriteString("name", p.Name);
                if (p.Type == "numpad") j.WriteString("type", "numpad");
                if (p.DuringCall) j.WriteBoolean("call", true);
                if (p.FollowApps.Length > 0)
                {
                    j.WriteStartArray("apps");
                    foreach (var a in p.FollowApps) j.WriteStringValue(a);
                    j.WriteEndArray();
                }
                j.WriteStartArray("buttons");
                foreach (var b in p.Buttons)
                {
                    if (b == null) { j.WriteNullValue(); continue; }
                    WriteButton(j, b);
                }
                j.WriteEndArray();
                j.WriteEndObject();
            }
            j.WriteEndArray();
        });
    }

    static void WriteButton(Utf8JsonWriter j, Button b)
    {
        j.WriteStartObject();
        j.WriteString("id", b.Id);
        j.WriteString("label", b.Label);
        if (b.IconUrl != null) j.WriteString("img", b.IconUrl);
        else if (b.Icon != null && b.Icon != "app") j.WriteString("icon", b.Icon);
        if (b.Image is { } im)
        {
            j.WriteStartObject("uimg");
            j.WriteNumber("size", im.Size);
            j.WriteNumber("x", im.X);
            j.WriteNumber("y", im.Y);
            j.WriteString("bg", im.Bg);
            j.WriteBoolean("fill", im.Fill);
            j.WriteEndObject();
        }
        if (b.Cap != null) j.WriteString("cap", b.Cap);
        j.WriteBoolean("app", b.ProcessName != null);
        // The app's process, so the dock shows an app once even when two keys open it.
        if (b.ProcessName != null) j.WriteString("proc", b.ProcessName.ToLowerInvariant());
        // Buttons the phone handles itself: the output key shows the live device, the type key opens the keyboard.
        if (b.Action.Type is "audiooutput" or "type" or "mic" or "teams" or "game" or "theme" or "stat") j.WriteString("kind", b.Action.Type);
        if (b.Action.Stat != null) j.WriteString("stat", b.Action.Stat);
        j.WriteEndObject();
    }

    static string Toast(string text) => Json(j => { j.WriteString("t", "toast"); j.WriteString("text", text); });

    string MediaJson()
    {
        if (_remote is { } remote) return RemoteMediaJson(remote);
        var m = _media.Info;
        return Json(j =>
        {
            j.WriteString("t", "media");
            j.WriteBoolean("has", m.Has);
            if (!m.Has) return;
            j.WriteString("app", m.App);
            j.WriteString("theme", Media.Theme(m.Aumid));
            var icon = Icons.UrlForPlayer(m.Aumid);
            if (icon != null) j.WriteString("icon", icon);
            j.WriteString("title", m.Title);
            j.WriteString("artist", m.Artist);
            j.WriteString("album", m.Album);
            j.WriteBoolean("playing", m.Playing);
            j.WriteNumber("pos", m.PositionNow());
            j.WriteNumber("dur", m.DurMs);
            j.WriteBoolean("canPrev", m.CanPrev);
            j.WriteBoolean("canNext", m.CanNext);
            if (m.ArtId != null) j.WriteString("art", "/art/" + m.ArtId);
        });
    }

    /// <summary>Spotify's up-next list, if Spotify is connected through its Web API.</summary>
    async Task<string> QueueJson()
    {
        var m = _media.Info;
        bool spotify = (m.Has && Media.Theme(m.Aumid) == "spotify") || _remote != null;
        var itemsTask = spotify && Spotify.IsConnected ? Spotify.Queue() : Task.FromResult<List<Spotify.QueueItem>?>(null);
        var playerTask = spotify && Spotify.IsConnected ? Spotify.Player() : Task.FromResult<Spotify.PlayerState?>(null);
        var items = await itemsTask;
        var player = await playerTask;
        return Json(j =>
        {
            j.WriteString("t", "queue");
            j.WriteBoolean("spotify", spotify);
            j.WriteBoolean("configured", Spotify.IsConfigured);
            j.WriteBoolean("connected", Spotify.IsConnected);
            j.WriteBoolean("control", spotify && Spotify.CanControl);
            if (player != null)
            {
                j.WriteBoolean("shuffle", player.Shuffle);
                j.WriteString("repeat", player.Repeat);
                if (player.Liked is bool liked) j.WriteBoolean("liked", liked);
            }
            if (items == null) return;
            j.WriteStartArray("items");
            foreach (var it in items)
            {
                j.WriteStartObject();
                j.WriteString("title", it.Title);
                j.WriteString("artist", it.Artist);
                if (it.Art != null) j.WriteString("art", it.Art);
                j.WriteNumber("dur", it.DurationMs);
                j.WriteEndObject();
            }
            j.WriteEndArray();
        });
    }

    /// <summary>Current output device, for the output keys. Core Audio call; keep off the receive loop.</summary>
    static string OutputsJson()
    {
        var all = Audio.Outputs();
        var current = all.FirstOrDefault(o => o.IsDefault);
        return Json(j =>
        {
            j.WriteString("t", "outputs");
            j.WriteNumber("count", all.Count);
            if (current == null) return;
            j.WriteString("name", current.Name);
            j.WriteString("label", Audio.ShortName(current, all));
            j.WriteBoolean("head", Audio.IsHeadphones(current.Name));
        });
    }

    /// <summary>Reads volume through Core Audio; call off the receive loop.</summary>
    string VolumeJson()
    {
        if (_remote is { } remote) return RemoteVolumeJson(remote);
        var m = _media.Info;
        var (level, target) = Audio.Get(m.Has ? Media.ProcessFor(m.Aumid) : null, m.App);
        return Json(j =>
        {
            j.WriteString("t", "vol");
            j.WriteNumber("v", Math.Round(level, 3));
            j.WriteString("target", target);
        });
    }

    static string Json(Action<Utf8JsonWriter> body)
    {
        var buffer = new ArrayBufferWriter<byte>(512);
        using (var j = new Utf8JsonWriter(buffer))
        {
            j.WriteStartObject();
            body(j);
            j.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    sealed class Client(WebSocket ws)
    {
        public WebSocket Ws { get; } = ws;
        /// <summary>The page the phone shows has live tiles.</summary>
        public volatile bool WantsStats;
        readonly SemaphoreSlim _sendLock = new(1, 1);

        public async Task Send(string json)
        {
            var bytes = Encoding.UTF8.GetBytes(json);
            await _sendLock.WaitAsync();
            try
            {
                if (Ws.State == WebSocketState.Open)
                    await Ws.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
            }
            catch { }
            finally { _sendLock.Release(); }
        }
    }
}

/// <summary>Just enough HTTP/1.1 request parsing for GET requests and the WebSocket upgrade.</summary>
sealed class Request
{
    public string Method = "", Path = "", RawQuery = "";
    public bool FromLoopback;
    public Dictionary<string, string> Headers { get; } = new(StringComparer.OrdinalIgnoreCase);

    public string? Query(string name)
    {
        foreach (var part in RawQuery.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int eq = part.IndexOf('=');
            var k = eq < 0 ? part : part[..eq];
            if (k == name) return eq < 0 ? "" : Uri.UnescapeDataString(part[(eq + 1)..]);
        }
        return null;
    }

    /// <summary>Request body (POST only), read when Content-Length says there is one. Capped at 256 KB.</summary>
    public byte[] Body = [];

    public static async Task<Request?> Read(NetworkStream s, CancellationToken ct)
    {
        var buf = new byte[8192];
        int n = 0;
        while (true)
        {
            if (n == buf.Length) return null; // headers too large
            int read = await s.ReadAsync(buf.AsMemory(n), ct);
            if (read == 0) return null;
            n += read;
            int end = buf.AsSpan(0, n).IndexOf("\r\n\r\n"u8);
            if (end < 0) continue;

            var req = Parse(Encoding.Latin1.GetString(buf, 0, end));
            if (req == null) return null;
            if (req.Headers.TryGetValue("Content-Length", out var cl) && int.TryParse(cl, out int len) && len > 0)
            {
                if (len > 256 * 1024) return null;
                var body = new byte[len];
                int have = Math.Min(len, n - (end + 4));
                Array.Copy(buf, end + 4, body, 0, have);
                while (have < len)
                {
                    int r = await s.ReadAsync(body.AsMemory(have), ct);
                    if (r == 0) return null;
                    have += r;
                }
                req.Body = body;
            }
            return req;
        }
    }

    static Request? Parse(string head)
    {
        var lines = head.Split("\r\n");
        var first = lines[0].Split(' ');
        if (first.Length < 3) return null;
        var r = new Request { Method = first[0] };
        var target = first[1];
        int q = target.IndexOf('?');
        r.Path = q < 0 ? target : target[..q];
        r.RawQuery = q < 0 ? "" : target[(q + 1)..];
        for (int i = 1; i < lines.Length; i++)
        {
            int c = lines[i].IndexOf(':');
            if (c > 0) r.Headers[lines[i][..c].Trim()] = lines[i][(c + 1)..].Trim();
        }
        return r;
    }
}
