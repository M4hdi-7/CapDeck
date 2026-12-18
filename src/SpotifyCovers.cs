using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace CapDeck;

/// <summary>
/// Album covers for Spotify songs, from Spotify's Web API when it's connected. The picture the Spotify app hands
/// Windows is small and, while a music video plays, a frame of the video; the API always gives the album cover
/// (640 px). Each song's cover is saved once, so it shows straight away the next time, video or not.
/// </summary>
static class SpotifyCovers
{
    const int MaxCached = 400;
    static readonly HttpClient Http = CreateClient();
    static readonly ConcurrentDictionary<string, byte> InFlight = new();
    static readonly ConcurrentDictionary<string, (DateTime At, int Count, bool Failed)> Tries = new();
    static string? _memKey;
    static byte[]? _memArt;

    static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("CapDeck/1.5");
        return c;
    }

    /// <summary>The song exactly as Spotify names it, so a live or remastered version keeps its own cover.</summary>
    public static string Key(string artist, string title) => artist.Trim().ToLowerInvariant() + "|" + title.Trim().ToLowerInvariant();

    /// <summary>The saved cover for this song, if Spotify gave one before.</summary>
    public static byte[]? Cached(string key)
    {
        if (key == _memKey) return _memArt;
        var file = FileFor(key);
        if (!File.Exists(file)) return null;
        try
        {
            var bytes = File.ReadAllBytes(file);
            _memKey = key;
            _memArt = bytes;
            return bytes;
        }
        catch { return null; }
    }

    /// <summary>
    /// Whether to ask Spotify now. Right after a skip Spotify's API can still report the previous song, and while the
    /// app is idle it reports nothing, so a miss is tried again soon (the track-change re-checks do that), then every
    /// 20 s while the song plays. Errors (offline, Spotify down) wait two minutes.
    /// </summary>
    public static bool ShouldLookUp(string key)
    {
        if (InFlight.ContainsKey(key)) return false;
        if (!Tries.TryGetValue(key, out var t)) return true;
        var wait = t.Failed ? TimeSpan.FromMinutes(2) : t.Count < 4 ? TimeSpan.FromSeconds(0.5) : TimeSpan.FromSeconds(20);
        return DateTime.UtcNow - t.At >= wait;
    }

    /// <summary>Asks Spotify for the cover of the song it's playing and saves it. True if a cover was saved.</summary>
    public static async Task<bool> Fetch(string key, string title)
    {
        if (!InFlight.TryAdd(key, 0)) return false;
        try
        {
            var url = await Spotify.CurrentCoverUrl(title);
            if (url == null) { Missed(key, failed: false); return false; } // not this song (yet), or nothing playing
            var image = await Http.GetByteArrayAsync(url);
            var cover = await CoverArt.Clean(image, trimBorders: false) ?? image;
            Directory.CreateDirectory(Paths.CoverCache);
            await File.WriteAllBytesAsync(FileFor(key), cover);
            Tries.TryRemove(key, out _);
            Prune();
            return true;
        }
        catch (Exception ex)
        {
            Missed(key, failed: true);
            Log.Write("Spotify cover unavailable: " + ex.Message);
            return false;
        }
        finally { InFlight.TryRemove(key, out _); }
    }

    static void Missed(string key, bool failed) =>
        Tries.AddOrUpdate(key, _ => (DateTime.UtcNow, 1, failed), (_, t) => (DateTime.UtcNow, t.Count + 1, failed));

    /// <summary>Removes the cover folder of older versions (covers looked up on iTunes and the small 240 px ones).</summary>
    public static void RemoveOldCache()
    {
        try
        {
            var old = Path.Combine(Paths.Data, "covers");
            if (Directory.Exists(old)) Directory.Delete(old, recursive: true);
        }
        catch (Exception ex) { Log.Write("Couldn't remove the old cover folder: " + ex.Message); }
    }

    static string FileFor(string key) =>
        Path.Combine(Paths.CoverCache, Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(key)))[..20].ToLowerInvariant() + ".jpg");

    static void Prune()
    {
        try
        {
            var files = new DirectoryInfo(Paths.CoverCache).GetFiles("*.jpg");
            if (files.Length <= MaxCached) return;
            foreach (var f in files.OrderBy(f => f.LastWriteTimeUtc).Take(files.Length - MaxCached)) f.Delete();
        }
        catch { }
    }
}
