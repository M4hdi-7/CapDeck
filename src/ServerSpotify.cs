using System.Security.Cryptography;
using System.Text;

namespace CapDeck;

/// <summary>
/// Spotify in the Full art player: "Play on" (Spotify Connect), music playing on another device, and the Music
/// panel's Search, Liked Songs and Playlists.
/// </summary>
sealed partial class Server
{
    // ---------- playing on another device ----------
    // Windows only sees music played on this laptop. When Spotify plays on a phone or a speaker, the player shows
    // Spotify's own state instead, read every 3 s while it lasts. While nothing plays here it looks every 15 s;
    // while Spotify plays here it doesn't look at all.
    volatile Spotify.Playback? _remote;
    DateTime _remoteNextCheck;
    Timer? _remoteTimer;
    int _remoteBusy;
    string? _spotifyAumid;

    void StartRemoteWatch() => _remoteTimer = new Timer(_ => _ = RemoteTick(), null, 3000, 3000);

    async Task RemoteTick()
    {
        try
        {
            if (ClientCount == 0 || !Spotify.CanControl)
            {
                if (_remote != null) SetRemote(null);
                return;
            }
            if (_remote == null)
            {
                var m = _media.Info;
                if (m.Has && m.Playing && Media.Theme(m.Aumid) == "spotify") return;
                if (DateTime.UtcNow < _remoteNextCheck) return;
                _remoteNextCheck = DateTime.UtcNow.AddSeconds(15);
            }
            await RemoteCheck();
        }
        catch (Exception ex) { Log.Write("Spotify device check failed: " + ex.Message); }
    }

    /// <summary>Asks Spotify where it plays now, and switches the player to it (or back to this laptop).</summary>
    async Task RemoteCheck()
    {
        if (Interlocked.Exchange(ref _remoteBusy, 1) == 1) return;
        try
        {
            var now = await Spotify.Now();
            SetRemote(now is { Device: { } d, Title.Length: > 0 } && !Spotify.IsThisPc(d) ? now : null);
        }
        finally { _remoteBusy = 0; }
    }

    void SetRemote(Spotify.Playback? r)
    {
        var old = _remote;
        _remote = r;
        if (r?.Cover != null) _ = FetchRemoteArt(r.Cover);
        bool switched = (old == null) != (r == null);
        bool changed = switched || (old != null && r != null &&
            (old.Title != r.Title || old.Artist != r.Artist || old.Album != r.Album || old.Playing != r.Playing || old.DurMs != r.DurMs ||
             old.Device?.Id != r.Device?.Id || Math.Abs(old.PositionNow() - r.PositionNow()) > 2500));
        if (ClientCount == 0) return;
        if (changed) Broadcast(MediaJson());
        // The volume slider follows the device; not right after a drag, while Spotify may still report the old level.
        if ((switched || old?.Device?.Volume != r?.Device?.Volume) && DateTime.UtcNow - _remoteVolAt > TimeSpan.FromSeconds(2.5))
            _ = Task.Run(() => Broadcast(VolumeJson()));
        if (switched) Log.Write(r != null ? $"Spotify is playing on {r.Device?.Name}" : "Spotify is back on this laptop (or stopped)");
    }

    // The cover of the song playing elsewhere: fetched once, served at /art/ like the laptop's own covers.
    static readonly HttpClient ArtHttp = new() { Timeout = TimeSpan.FromSeconds(8) };
    readonly object _remoteArtLock = new();
    string? _remoteArtUrl, _remoteArtId;
    byte[]? _remoteArtBytes;

    async Task FetchRemoteArt(string url)
    {
        lock (_remoteArtLock)
        {
            if (_remoteArtUrl == url) return;
            _remoteArtUrl = url;
        }
        try
        {
            var bytes = await ArtHttp.GetByteArrayAsync(url);
            var id = "sp" + Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(url)))[..16].ToLowerInvariant();
            lock (_remoteArtLock)
            {
                if (_remoteArtUrl != url) return;
                _remoteArtId = id;
                _remoteArtBytes = bytes;
            }
            if (_remote != null) Broadcast(MediaJson());
        }
        catch (Exception ex)
        {
            lock (_remoteArtLock) if (_remoteArtUrl == url) _remoteArtUrl = null;
            Log.Write("Spotify cover unavailable: " + ex.Message);
        }
    }

    byte[]? RemoteArtById(string id)
    {
        lock (_remoteArtLock) return id == _remoteArtId ? _remoteArtBytes : null;
    }

    string? RemoteArtIdFor(string? cover)
    {
        lock (_remoteArtLock) return cover != null && cover == _remoteArtUrl ? _remoteArtId : null;
    }

    string RemoteMediaJson(Spotify.Playback r) => Json(j =>
    {
        j.WriteString("t", "media");
        j.WriteBoolean("has", true);
        j.WriteString("app", "Spotify");
        j.WriteString("theme", "spotify");
        if (_spotifyAumid != null && Icons.UrlForPlayer(_spotifyAumid) is { } icon) j.WriteString("icon", icon);
        j.WriteString("title", r.Title);
        j.WriteString("artist", r.Artist);
        j.WriteString("album", r.Album);
        j.WriteBoolean("playing", r.Playing);
        j.WriteNumber("pos", r.PositionNow());
        j.WriteNumber("dur", r.DurMs);
        j.WriteBoolean("canPrev", true);
        j.WriteBoolean("canNext", true);
        if (RemoteArtIdFor(r.Cover) is { } art) j.WriteString("art", "/art/" + art);
        j.WriteString("dev", r.Device?.Name ?? "another device");
        j.WriteString("devType", r.Device?.Type ?? "");
    });

    string RemoteVolumeJson(Spotify.Playback r) => Json(j =>
    {
        j.WriteString("t", "vol");
        j.WriteNumber("v", Math.Round((r.Device?.Volume ?? 50) / 100.0, 3));
        j.WriteString("target", r.Device?.Name ?? "Spotify");
    });

    /// <summary>Play, pause and skip for music playing elsewhere, through Spotify.</summary>
    async Task RemoteMedia(Client c, string cmd, Spotify.Playback r)
    {
        bool ok = cmd switch
        {
            "toggle" => r.Playing ? await Spotify.Pause() : await Spotify.Resume(),
            "next" => await Spotify.Next(),
            "prev" => await Spotify.Previous(),
            _ => false,
        };
        if (!ok) await c.Send(Toast("Spotify didn't respond"));
        await Task.Delay(cmd == "toggle" ? 350 : 800);
        await RemoteCheck();
        Broadcast(MediaJson()); // even if Spotify still reports the old state: the phone has already flipped its key
    }

    // A volume drag sends many values; Spotify gets the latest one at most every 150 ms.
    int _remoteVolWanted = -1, _remoteVolBusy;
    DateTime _remoteVolAt;

    async Task RemoteVolume(double v)
    {
        _remoteVolWanted = (int)Math.Round(Math.Clamp(v, 0, 1) * 100);
        _remoteVolAt = DateTime.UtcNow;
        if (Interlocked.Exchange(ref _remoteVolBusy, 1) == 1) return;
        try
        {
            int sent = -1;
            while (_remoteVolWanted != sent)
            {
                sent = _remoteVolWanted;
                await Spotify.SetVolume(sent, _remote?.Device?.Id);
                _remoteVolAt = DateTime.UtcNow;
                await Task.Delay(150);
            }
        }
        finally { _remoteVolBusy = 0; }
    }

    // ---------- Play on ----------
    bool _devsLogged;

    /// <summary>Spotify's devices, and this laptop's sound outputs (the same ones the output key cycles through).</summary>
    async Task<string> DevicesJson()
    {
        var devTask = Spotify.IsConnected ? Spotify.Devices() : Task.FromResult<List<Spotify.Device>?>(null);
        var filter = _store.Current.OutputButton?.Action.Devices;
        var (all, outs) = await Task.Run(() =>
        {
            var a = Audio.Outputs();
            var o = filter is { Length: > 0 }
                ? filter.Select(f => a.FirstOrDefault(x => x.Name.Contains(f, StringComparison.OrdinalIgnoreCase))).OfType<Audio.Output>().DistinctBy(x => x.Id).ToList()
                : a;
            return (a, o.Take(4).ToList());
        });
        var devs = await devTask;
        if (devs != null && !_devsLogged)
        {
            // Once, so a laptop that Spotify names differently (and isn't recognised as this one) shows in the log.
            _devsLogged = true;
            Log.Write("Spotify devices: " + string.Join(", ", devs.Select(d => $"{d.Name} ({d.Type}{(Spotify.IsThisPc(d) ? ", this laptop" : "")})")));
        }
        // Playing somewhere this laptop didn't know about (started from that device): show it in the player now.
        if (devs != null && _remote == null && devs.Any(d => d.Active && !Spotify.IsThisPc(d))) _ = RemoteCheck();
        return Json(j =>
        {
            j.WriteString("t", "devs");
            j.WriteBoolean("configured", Spotify.IsConfigured);
            j.WriteBoolean("connected", Spotify.IsConnected);
            j.WriteBoolean("control", Spotify.CanControl);
            if (devs != null)
            {
                j.WriteStartArray("items");
                foreach (var d in devs)
                {
                    j.WriteStartObject();
                    j.WriteString("id", d.Id);
                    j.WriteString("name", d.Name);
                    j.WriteString("type", d.Type);
                    j.WriteBoolean("on", d.Active);
                    j.WriteBoolean("pc", Spotify.IsThisPc(d));
                    j.WriteEndObject();
                }
                j.WriteEndArray();
            }
            j.WriteStartArray("outs");
            foreach (var o in outs)
            {
                j.WriteStartObject();
                j.WriteString("id", o.Id);
                j.WriteString("label", Audio.ShortName(o, all));
                j.WriteBoolean("head", Audio.IsHeadphones(o.Name));
                j.WriteBoolean("on", o.IsDefault);
                j.WriteEndObject();
            }
            j.WriteEndArray();
        });
    }

    async Task Transfer(Client c, string deviceId)
    {
        if (!await Spotify.Transfer(deviceId))
            await c.Send(Toast(Spotify.CanControl ? "Spotify couldn't move the music there" : "Reconnect Spotify in the tray menu"));
        await Task.Delay(900); // Spotify needs a moment before it reports the new device
        await RemoteCheck();
        Broadcast(MediaJson());
        await c.Send(await DevicesJson());
    }

    async Task SetLaptopOutput(Client c, string outputId)
    {
        if (!await Task.Run(() => Audio.SetDefaultOutput(outputId))) await c.Send(Toast("Couldn't switch output"));
        await c.Send(await DevicesJson());
    }

    // ---------- the Music panel: Liked Songs, playlists, albums, search ----------

    /// <summary>
    /// One page of a list. cmd: liked, pls (your playlists), pl (a playlist's songs, id), al (an album's songs, id;
    /// text = its cover), search (text, kind = track, album or playlist). err: setup, connect, scope (reconnect for
    /// playlists), locked (Spotify doesn't share that playlist's songs), fail.
    /// </summary>
    async Task<string> LibJson(string cmd, string? id, string? text, string? kind, int offset)
    {
        string? err = null;
        Spotify.Page<Spotify.Track>? tracks = null;
        Spotify.Page<Spotify.Coll>? colls = null;
        if (!Spotify.IsConnected) err = Spotify.IsConfigured ? "connect" : "setup";
        else
        {
            switch (cmd)
            {
                case "liked": tracks = await Spotify.Liked(offset); break;
                case "pls":
                    if (Spotify.CanBrowsePlaylists) colls = await Spotify.Playlists(offset);
                    else err = "scope";
                    break;
                case "pl":
                    if (id != null && (tracks = await Spotify.PlaylistItems(id, offset)) == null) err = "locked";
                    break;
                case "al": if (id != null) tracks = await Spotify.AlbumTracks(id, text, offset); break;
                case "search":
                    if (!string.IsNullOrWhiteSpace(text)) (tracks, colls) = await Spotify.Search(text.Trim(), kind ?? "track", offset);
                    else tracks = new([], 0);
                    break;
            }
            if (err == null && tracks == null && colls == null) err = "fail";
        }
        return Json(j =>
        {
            j.WriteString("t", "lib");
            j.WriteString("cmd", cmd);
            if (id != null) j.WriteString("id", id);
            if (cmd == "search") { j.WriteString("q", text ?? ""); j.WriteString("kind", kind ?? "track"); }
            j.WriteNumber("off", offset);
            if (err != null) { j.WriteString("err", err); return; }
            if (tracks != null)
            {
                j.WriteNumber("total", tracks.Total);
                j.WriteStartArray("items");
                foreach (var t in tracks.Items)
                {
                    j.WriteStartObject();
                    j.WriteString("u", t.Uri);
                    j.WriteString("t", t.Title);
                    j.WriteString("a", t.Artist);
                    if (t.Art != null) j.WriteString("i", t.Art);
                    j.WriteNumber("d", t.Dur);
                    j.WriteEndObject();
                }
                j.WriteEndArray();
            }
            else if (colls != null)
            {
                j.WriteBoolean("coll", true);
                j.WriteNumber("total", colls.Total);
                j.WriteStartArray("items");
                foreach (var p in colls.Items)
                {
                    j.WriteStartObject();
                    j.WriteString("id", p.Id);
                    j.WriteString("u", p.Uri);
                    j.WriteString("n", p.Name);
                    j.WriteString("s", p.Sub);
                    if (p.Art != null) j.WriteString("i", p.Art);
                    j.WriteNumber("c", p.Count);
                    j.WriteBoolean("own", p.Mine);
                    j.WriteEndObject();
                }
                j.WriteEndArray();
            }
        });
    }

    /// <summary>
    /// Starts music from the panel. cmd: track (id = a song), ctx (id = a playlist or album, text = the song to start
    /// from, on = shuffled), liked (id = the song to start from, list = the songs from there, on = shuffled),
    /// queue (id = a song to add to Up next).
    /// </summary>
    async Task Play(Client c, string cmd, string? id, string? text, bool shuffle, string[]? list)
    {
        bool ok = cmd switch
        {
            "track" when id != null => await Spotify.Play(null, null, [id], false),
            "ctx" when id != null => await Spotify.Play(id, text, null, shuffle),
            "liked" => await Spotify.Play("liked", id, list, shuffle),
            "queue" when id != null => await Spotify.AddToQueue(id),
            _ => false,
        };
        if (!ok) await c.Send(Toast(Spotify.CanControl ? "Spotify didn't respond" : "Reconnect Spotify in the tray menu"));
        else if (cmd == "queue") await c.Send(Toast("Added to Up next"));
        else _media.Nudge(); // a new song: make sure the player shows it
        await Task.Delay(900);
        if (_remote != null) await RemoteCheck();
        await c.Send(await QueueJson());
    }
}
