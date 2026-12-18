using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CapDeck;

/// <summary>
/// The Customize page (/edit) and its small API. Laptop only. Saving also requires the X-CapDeck header and a
/// same-site Origin, so a web page open in the laptop's browser can't quietly rewrite your keys.
/// </summary>
static class Editor
{
    public static bool Handles(string path) => path is "/edit" or "/appicon" || path.StartsWith("/api/", StringComparison.Ordinal);

    public static async Task Handle(NetworkStream s, Request r, DeckStore store, int port)
    {
        if (!r.FromLoopback) { await Server.Respond(s, 403, "text/plain", "Open the editor on the laptop."u8.ToArray()); return; }

        switch (r.Method, r.Path)
        {
            case ("GET", "/edit"):
                var file = Path.Combine(Paths.Web, "edit.html");
                if (File.Exists(file)) await Server.Respond(s, 200, "text/html; charset=utf-8", File.ReadAllBytes(file));
                else await Server.Respond(s, 404, "text/plain", "edit.html missing"u8.ToArray());
                return;

            case ("GET", "/api/deck"):
                await Json(s, 200, DeckStore.ReadPlainJson());
                return;

            case ("POST", "/api/icon"):
                // A key's own picture. The editor shrinks it to a PNG of at most 256 x 256 first, whatever the file was
                // (JPG, SVG, ICO...), so only small PNGs arrive here; saved by its hash, so the same picture is kept once.
                if (!FromEditor(r, port)) { await Json(s, 403, "{\"error\":\"Only the CapDeck editor can add pictures.\"}"); return; }
                var img = r.Body;
                if (img.Length < 8 || img.Length > 256 * 1024 || !img.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
                {
                    await Json(s, 400, "{\"error\":\"That picture couldn't be used.\"}");
                    return;
                }
                var name = "u-" + Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(img))[..12].ToLowerInvariant() + ".png";
                Directory.CreateDirectory(Paths.IconCache);
                var path = Path.Combine(Paths.IconCache, name);
                if (!File.Exists(path)) File.WriteAllBytes(path, img);
                await Json(s, 200, $"{{\"file\":\"{name}\",\"url\":\"/icons/{name}\"}}");
                return;

            case ("POST", "/api/deck"):
                if (!FromEditor(r, port))
                {
                    await Json(s, 403, "{\"error\":\"Saving is only allowed from the CapDeck editor.\"}");
                    return;
                }
                try
                {
                    store.Save(Encoding.UTF8.GetString(r.Body));
                    await Json(s, 200, "{\"ok\":true}");
                }
                catch (Exception ex) when (ex is FormatException or JsonException)
                {
                    await Json(s, 400, JsonSerializer.Serialize(new Dictionary<string, string> { ["error"] = ex.Message }));
                }
                return;

            case ("GET", "/api/windows"):
                await Json(s, 200, Focus.WindowsJson());
                return;

            case ("GET", "/api/apps"):
                await Json(s, 200, InstalledApps.Json());
                return;

            case ("GET", "/appicon"):
                var source = r.Query("s");
                var png = string.IsNullOrEmpty(source) ? null : Icons.ForSource(source);
                if (png != null) await Server.Respond(s, 200, "image/png", png, immutable: true);
                else await Server.Respond(s, 404, "text/plain", "No icon"u8.ToArray());
                return;
        }
        await Server.Respond(s, 404, "text/plain", "Not found"u8.ToArray());
    }

    /// <summary>Changes only from the editor page itself: our own header and a same-site (or no) Origin.</summary>
    static bool FromEditor(Request r, int port)
    {
        var origin = r.Headers.GetValueOrDefault("Origin");
        bool sameSite = origin == null || origin == $"http://localhost:{port}" || origin == $"http://127.0.0.1:{port}";
        return sameSite && r.Headers.ContainsKey("X-CapDeck");
    }

    static Task Json(NetworkStream s, int status, string json) =>
        Server.Respond(s, status, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(json));
}

/// <summary>Everything in the Start menu's app list (classic and Store apps), the same list Get-StartApps shows.</summary>
static class InstalledApps
{
    sealed record App(string Name, string Id, string? Path);

    static List<App>? _cache;
    static DateTime _cachedAt;
    static readonly object Lock = new();
    static readonly Regex KnownFolderPath = new(@"^\{([0-9A-Fa-f-]{36})\}\\(.+)$");

    public static string Json()
    {
        var apps = List();
        using var ms = new MemoryStream();
        using (var j = new Utf8JsonWriter(ms))
        {
            j.WriteStartArray();
            foreach (var a in apps)
            {
                j.WriteStartObject();
                j.WriteString("name", a.Name);
                if (a.Path != null) j.WriteString("path", a.Path);
                else j.WriteString("aumid", a.Id);
                j.WriteEndObject();
            }
            j.WriteEndArray();
        }
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    static List<App> List()
    {
        lock (Lock)
        {
            if (_cache != null && DateTime.UtcNow - _cachedAt < TimeSpan.FromMinutes(2)) return _cache;
            var list = new List<App>();
            // The Shell's AppsFolder wants an STA thread.
            var t = new Thread(() =>
            {
                try
                {
                    dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
                    dynamic folder = shell.NameSpace("shell:::{4234d49b-0245-4df3-b780-3893943456e1}");
                    foreach (dynamic item in folder.Items())
                    {
                        string name = item.Name, id = item.Path;
                        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(id)) continue;
                        if (Skip(name, id)) continue;
                        list.Add(new App(name, id, ResolvePath(id)));
                    }
                }
                catch (Exception ex) { Log.Write("Listing apps failed: " + ex.Message); }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            _cache = list.GroupBy(a => a.Name, StringComparer.OrdinalIgnoreCase).Select(g => g.First())
                         .OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase).ToList();
            _cachedAt = DateTime.UtcNow;
            return _cache;
        }
    }

    /// <summary>Leaves out uninstallers, help files and web links that also sit in the Start menu.</summary>
    static bool Skip(string name, string id)
    {
        if (name.Contains("uninstall", StringComparison.OrdinalIgnoreCase)) return true;
        if (id.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return true;
        var ext = System.IO.Path.GetExtension(id).ToLowerInvariant();
        return ext is ".url" or ".chm" or ".txt" or ".pdf" or ".html" or ".htm" or ".rtf" or ".ini";
    }

    /// <summary>Classic apps appear as "{KnownFolderGuid}\Folder\app.exe"; turn that into a real path so the key can focus the app.</summary>
    static string? ResolvePath(string id)
    {
        try
        {
            if (id.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(id)) return id;
            var m = KnownFolderPath.Match(id);
            if (!m.Success || !id.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return null;
            var guid = Guid.Parse(m.Groups[1].Value);
            if (SHGetKnownFolderPath(ref guid, 0, IntPtr.Zero, out var p) != 0) return null;
            var root = Marshal.PtrToStringUni(p);
            Marshal.FreeCoTaskMem(p);
            var full = System.IO.Path.Combine(root ?? "", m.Groups[2].Value);
            return File.Exists(full) ? full : null;
        }
        catch { return null; }
    }

    [DllImport("shell32.dll")]
    static extern int SHGetKnownFolderPath(ref Guid id, uint flags, IntPtr token, out IntPtr path);
}
