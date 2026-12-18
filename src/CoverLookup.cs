using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CapDeck;

/// <summary>
/// Finds the real album cover on the iTunes Search API (free, no account), because the image Spotify gives Windows
/// is sometimes a video frame or a different picture. Only the artist and title are sent. Results are cached on disk,
/// so each song is looked up once.
/// </summary>
static class CoverLookup
{
    const int MaxCached = 400;
    static readonly HttpClient Http = CreateClient();
    static readonly ConcurrentDictionary<string, byte> InFlight = new();
    static readonly ConcurrentDictionary<string, byte> Misses = new();
    static string? _memKey;
    static byte[]? _memArt;

    static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("CapDeck/0.1");
        return c;
    }

    public static string Key(string artist, string title) => Normalize(PrimaryArtist(artist)) + "|" + Normalize(title);

    /// <summary>The cached cover for this song, if it was found before.</summary>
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

    public static bool ShouldLookUp(string key) => !Misses.ContainsKey(key) && !InFlight.ContainsKey(key);

    /// <summary>Looks the song up and caches the cover. True if a cover was found.</summary>
    public static async Task<bool> Fetch(string key, string artist, string title)
    {
        if (!InFlight.TryAdd(key, 0)) return false;
        try
        {
            // Connected to Spotify: ask it for the exact cover first.
            string? url = Spotify.IsConnected ? await Spotify.CurrentCoverUrl(title) : null;
            if (url != null)
            {
                var exact = await Http.GetByteArrayAsync(url);
                var clean = await CoverArt.Clean(exact, trimBorders: false) ?? exact;
                Directory.CreateDirectory(Paths.CoverCache);
                await File.WriteAllBytesAsync(FileFor(key), clean);
                Prune();
                return true;
            }

            var term = Uri.EscapeDataString($"{PrimaryArtist(artist)} {StripExtras(title)}");
            foreach (var store in Storefronts)
            {
                var json = await Http.GetStringAsync($"https://itunes.apple.com/search?term={term}&media=music&entity=song&limit=10&country={store}");
                using var doc = JsonDocument.Parse(json);
                foreach (var r in doc.RootElement.GetProperty("results").EnumerateArray())
                {
                    var art = Str(r, "artworkUrl100");
                    if (art != null && TitleMatches(Str(r, "trackName"), title) && ArtistMatches(Str(r, "artistName"), artist))
                    {
                        url = art;
                        break;
                    }
                }
                if (url != null) break;
            }
            if (url == null)
            {
                Misses.TryAdd(key, 0);
                Log.Write($"No cover match for \"{title}\"; using Spotify's image");
                return false;
            }

            var image = await Http.GetByteArrayAsync(url.Replace("100x100bb", "1200x1200bb"));
            var cover = await CoverArt.Clean(image, trimBorders: false) ?? image;
            Directory.CreateDirectory(Paths.CoverCache);
            await File.WriteAllBytesAsync(FileFor(key), cover);
            Prune();
            return true;
        }
        catch (Exception ex)
        {
            // Offline or rate-limited: keep Spotify's image for this song and don't retry until restart.
            Misses.TryAdd(key, 0);
            Log.Write("Cover lookup failed: " + ex.Message);
            return false;
        }
        finally { InFlight.TryRemove(key, out _); }
    }

    /// <summary>The iTunes store for the Windows region first (regional releases often live only there), then the US store.</summary>
    static readonly string[] Storefronts = BuildStorefronts();

    static string[] BuildStorefronts()
    {
        var list = new List<string>();
        try
        {
            using var geo = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Control Panel\International\Geo");
            if (geo?.GetValue("Name") is string region && region.Length == 2) list.Add(region.ToLowerInvariant());
        }
        catch { }
        if (!list.Contains("us")) list.Add("us");
        return list.ToArray();
    }

    // "hd|": covers saved before 1.5 were shrunk to 240px; a new name makes each song fetch its large cover once
    // (the old small files age out in Prune).
    static string FileFor(string key) =>
        Path.Combine(Paths.CoverCache, Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes("hd|" + key)))[..20].ToLowerInvariant() + ".jpg");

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

    // ---- matching ----

    static bool TitleMatches(string? candidate, string title)
    {
        if (candidate == null) return false;
        string a = Normalize(candidate), b = Normalize(title);
        if (a.Length == 0 || b.Length == 0) return false;
        return a == b || (Math.Min(a.Length, b.Length) >= 4 && (a.StartsWith(b) || b.StartsWith(a)));
    }

    static bool ArtistMatches(string? candidate, string artist)
    {
        if (candidate == null) return false;
        string a = Normalize(candidate), b = Normalize(PrimaryArtist(artist));
        return b.Length > 0 && (a.Contains(b) || b.Contains(a));
    }

    /// <summary>"Saliou, Jazeek" or "Saliou feat. Jazeek" becomes "Saliou".</summary>
    static string PrimaryArtist(string artist)
    {
        var s = artist;
        foreach (var sep in new[] { ",", " & ", " feat", " ft.", " x ", ";" })
        {
            int i = s.IndexOf(sep, StringComparison.OrdinalIgnoreCase);
            if (i > 0) s = s[..i];
        }
        return s.Trim();
    }

    /// <summary>Drops "(feat. X)", "[Remastered]", " - Radio Edit" and similar.</summary>
    static string StripExtras(string title)
    {
        var sb = new StringBuilder();
        int depth = 0;
        foreach (char c in title)
        {
            if (c is '(' or '[') { depth++; continue; }
            if (c is ')' or ']') { if (depth > 0) depth--; continue; }
            if (depth == 0) sb.Append(c);
        }
        var s = sb.ToString();
        int dash = s.IndexOf(" - ", StringComparison.Ordinal);
        if (dash > 0) s = s[..dash];
        return s.Trim();
    }

    /// <summary>Lower-case letters and digits only, in any script (Arabic titles keep their letters).</summary>
    static string Normalize(string s)
    {
        var sb = new StringBuilder();
        foreach (char c in StripExtras(s).ToLowerInvariant())
            if (char.IsLetterOrDigit(c)) sb.Append(c);
        return sb.ToString();
    }

    static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
