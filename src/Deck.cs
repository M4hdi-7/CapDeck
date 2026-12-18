using System.Text.Json;

namespace CapDeck;

sealed class Deck
{
    public const int MaxPages = 6;
    public const int ButtonsPerPage = 12;

    public static readonly Deck Empty = new();

    public List<Page> Pages { get; } = new();
    public bool ClickSound { get; private set; } = true;

    /// <summary>Some page follows the app in front, so the phone needs to hear about focus changes.</summary>
    public bool FollowsApps => Pages.Any(p => p.FollowApps.Length > 0);

    public IEnumerable<Button> AllButtons => Pages.SelectMany(p => p.Buttons).OfType<Button>().Concat(DockButtons);

    /// <summary>Drive's dock: what's pinned, in order ("claude", "codex" or the id of a pinned key, d0, d1, ...), whether apps
    /// open on the laptop fill in below, and at most how many. Pinned keys are copies, so moving keys around the
    /// pages doesn't change the dock.</summary>
    public List<string> DockOrder { get; } = new();
    public List<Button> DockButtons { get; } = new();
    public bool DockApps { get; private set; } = true;
    public int DockMax { get; private set; } = 3;
    public const int MaxPinned = 4;
    public Button? Find(string id) => AllButtons.FirstOrDefault(b => b.Id == id);

    /// <summary>Covers for Spotify songs from Spotify's Web API, when it's connected ("coverLookup": "spotify" or "off").</summary>
    public bool SpotifyCovers { get; private set; } = true;

    /// <summary>Look of the deck: "light" (grey aluminium), "dark" (black case, grey keys shading darker row by row)
    /// "drive" (car-dashboard style: glass dock, round icons, the player coloured by the album art) or "drive-dark"
    /// (Drive at night: a dark wallpaper and dark glass).</summary>
    public string Theme { get; private set; } = "light";

    /// <summary>Process names that always count as a game (borderless or not).</summary>
    public string[] GameProcesses { get; private set; } = [];

    /// <summary>Client ID of your own Spotify developer app, for the queue and exact covers.</summary>
    public string? SpotifyClientId { get; private set; }

    static readonly HashSet<string> ActionTypes = new(StringComparer.OrdinalIgnoreCase) { "app", "open", "keys", "system", "audiooutput", "type", "mic", "teams", "game", "theme", "stat" };
    static readonly HashSet<string> TeamsCommands = new(StringComparer.OrdinalIgnoreCase) { "mute", "camera", "hand", "leave" };

    /// <summary>The first output-switch button, whose device list the music player's output key reuses.</summary>
    public Button? OutputButton => AllButtons.FirstOrDefault(b => b.Action.Type == "audiooutput");

    /// <summary>Parses deck.json. Throws FormatException with a message meant for the user.</summary>
    public static Deck Parse(string json)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        }
        catch (JsonException ex)
        {
            throw new FormatException($"Not valid JSON (line {ex.LineNumber + 1}): {ex.Message}");
        }

        using (doc)
        {
            var root = doc.RootElement;
            var deck = new Deck();
            if (root.TryGetProperty("clickSound", out var cs) && cs.ValueKind is JsonValueKind.False) deck.ClickSound = false;
            if (root.TryGetProperty("coverLookup", out var cl) &&
                (cl.ValueKind == JsonValueKind.False || (cl.ValueKind == JsonValueKind.String && cl.GetString() is "off" or "none")))
                deck.SpotifyCovers = false;
            deck.SpotifyClientId = Str(root, "spotifyClientId");
            var theme = Str(root, "theme")?.ToLowerInvariant();
            if (theme is "dark" or "f75") deck.Theme = "dark";
            else if (theme is "drive") deck.Theme = "drive";
            else if (theme is "drive-dark" or "drivedark" or "drive dark") deck.Theme = "drive-dark";
            if (root.TryGetProperty("gameProcesses", out var gp) && gp.ValueKind == JsonValueKind.Array)
                deck.GameProcesses = gp.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String)
                    .Select(x => Path.GetFileNameWithoutExtension(x.GetString()!)).ToArray();
            if (!root.TryGetProperty("pages", out var pages) || pages.ValueKind != JsonValueKind.Array)
                throw new FormatException("Missing \"pages\" list.");

            int pi = 0;
            foreach (var pe in pages.EnumerateArray())
            {
                if (pi >= MaxPages) break;
                var page = new Page { Name = Str(pe, "name") ?? $"Page {pi + 1}" };
                if (pe.TryGetProperty("duringCall", out var dc) && dc.ValueKind == JsonValueKind.True) page.DuringCall = true;
                if (pe.TryGetProperty("followApps", out var fa) && fa.ValueKind == JsonValueKind.Array)
                    page.FollowApps = fa.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String && x.GetString()!.Trim().Length > 0)
                        .Select(x => Path.GetFileNameWithoutExtension(x.GetString()!.Trim())).ToArray();
                if (Str(pe, "type") == "numpad") page.Type = "numpad";
                else if (pe.TryGetProperty("buttons", out var buttons) && buttons.ValueKind == JsonValueKind.Array)
                {
                    int bi = 0;
                    foreach (var be in buttons.EnumerateArray())
                    {
                        if (bi >= ButtonsPerPage) break;
                        // null keeps a slot empty, so keys can sit anywhere in the 4 x 3 grid
                        page.Buttons.Add(be.ValueKind == JsonValueKind.Null ? null : ParseButton(be, $"p{pi}b{bi}", $"on page {pi + 1}"));
                        bi++;
                    }
                }
                deck.Pages.Add(page);
                pi++;
            }
            if (deck.Pages.Count == 0) throw new FormatException("\"pages\" is empty.");

            // "dock": { "pinned": ["claude", "codex", { a key }], "apps": true, "max": 3 }. Without it, Claude and Codex are pinned.
            JsonElement pinned = default;
            if (root.TryGetProperty("dock", out var dk) && dk.ValueKind == JsonValueKind.Object)
            {
                if (dk.TryGetProperty("apps", out var da) && da.ValueKind == JsonValueKind.False) deck.DockApps = false;
                if (dk.TryGetProperty("max", out var dm) && dm.ValueKind == JsonValueKind.Number && dm.TryGetInt32(out var mx)) deck.DockMax = Math.Clamp(mx, 1, 6);
                dk.TryGetProperty("pinned", out pinned);
            }
            if (pinned.ValueKind == JsonValueKind.Array)
            {
                int di = 0;
                foreach (var de in pinned.EnumerateArray())
                {
                    if (deck.DockOrder.Count >= MaxPinned) break;
                    if (de.ValueKind == JsonValueKind.String && de.GetString() is "claude" or "codex")
                    {
                        var who = de.GetString()!;
                        if (!deck.DockOrder.Contains(who)) deck.DockOrder.Add(who);
                    }
                    else if (de.ValueKind == JsonValueKind.Object)
                    {
                        var b = ParseButton(de, $"d{di}", "in the dock");
                        deck.DockButtons.Add(b);
                        deck.DockOrder.Add(b.Id);
                    }
                    di++;
                }
            }
            else { deck.DockOrder.Add("claude"); deck.DockOrder.Add("codex"); } // each shows only when its panel is on
            return deck;
        }
    }

    static Button ParseButton(JsonElement e, string id, string where)
    {
        var b = new Button
        {
            Id = id,
            Label = Str(e, "label") ?? "",
            Icon = Str(e, "icon"),
            Cap = Str(e, "cap"),
            Image = UserImage.Parse(e),
        };
        if (!e.TryGetProperty("action", out var a) || a.ValueKind != JsonValueKind.Object)
            throw new FormatException($"Button \"{b.Label}\" {where} has no \"action\".");

        var act = new ButtonAction
        {
            Type = (Str(a, "type") ?? "").ToLowerInvariant(),
            Path = Str(a, "path"),
            Aumid = Str(a, "aumid"),
            Target = Str(a, "target"),
            Keys = Str(a, "keys"),
            Args = Str(a, "args"),
            Process = Str(a, "process"),
            Cmd = Str(a, "cmd"),
            Stat = Str(a, "stat")?.ToLowerInvariant(),
        };
        if (a.TryGetProperty("focus", out var f) && f.ValueKind == JsonValueKind.False) act.Focus = false;
        if (a.TryGetProperty("devices", out var devs) && devs.ValueKind == JsonValueKind.Array)
            act.Devices = devs.EnumerateArray().Where(d => d.ValueKind == JsonValueKind.String).Select(d => d.GetString()!).ToArray();
        if (!ActionTypes.Contains(act.Type))
            throw new FormatException($"Button \"{b.Label}\": unknown action type \"{act.Type}\". Use app, open, keys, system, audioOutput, type, mic or teams.");
        if (act.Type == "teams" && (act.Cmd == null || !TeamsCommands.Contains(act.Cmd)))
            throw new FormatException($"Button \"{b.Label}\": a teams action needs \"cmd\": mute, camera, hand or leave.");
        if (act.Type == "stat" && (act.Stat == null || !Stats.Kinds.Contains(act.Stat)))
            throw new FormatException($"Button \"{b.Label}\": a stat action needs \"stat\": cpu, ram, battery, disk, net or clock.");
        if (act.Type == "app" && act.Path == null && act.Aumid == null)
            throw new FormatException($"Button \"{b.Label}\": an app action needs \"path\" or \"aumid\".");
        if (act.Type == "open" && act.Target == null)
            throw new FormatException($"Button \"{b.Label}\": an open action needs \"target\".");
        if (act.Type == "keys" && act.Keys == null)
            throw new FormatException($"Button \"{b.Label}\": a keys action needs \"keys\", like \"Win+D\".");

        b.Action = act;
        if (act.Type == "app")
            b.ProcessName = act.Process ?? (act.Path != null ? System.IO.Path.GetFileNameWithoutExtension(Environment.ExpandEnvironmentVariables(act.Path)) : null);
        return b;
    }

    static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}

sealed class Page
{
    public string Name = "";
    /// <summary>"keys" (a 4 x 3 grid) or "numpad".</summary>
    public string Type = "keys";
    public List<Button?> Buttons = new();
    /// <summary>Shown by itself during a Teams call.</summary>
    public bool DuringCall;
    /// <summary>Shown by itself when one of these apps (process names) comes to the front on the laptop.</summary>
    public string[] FollowApps = [];
}

sealed class Button
{
    public string Id = "";
    public string Label = "";
    public string? Icon;
    public string? Cap;
    public ButtonAction Action = new();
    /// <summary>Process name used for focus and the running LED (app buttons only).</summary>
    public string? ProcessName;
    /// <summary>URL of the extracted app icon, or of the user's own picture, when there is one.</summary>
    public string? IconUrl;
    /// <summary>The user's own picture for this key, chosen in Customize ("image" in deck.json).</summary>
    public UserImage? Image;
}

/// <summary>
/// "image": { "file": "u-1a2b3c4d5e6f.png", "size": 1.2, "x": 0, "y": -5, "bg": "white", "fill": false }.
/// The picture sits in %APPDATA%\CapDeck\icons (Customize saves it there). size scales it (0.5 to 2), x and y move it
/// (percent of the tile, -50 to 50), bg is the tile behind it ("white", "none", "black" or #rrggbb) and fill makes it
/// cover the whole tile instead of fitting inside.
/// </summary>
sealed record UserImage(string File, double Size, double X, double Y, string Bg, bool Fill)
{
    public static bool ValidFile(string? f) => f != null && System.Text.RegularExpressions.Regex.IsMatch(f, @"^u-[0-9a-f]{12}\.png$");

    public static UserImage? Parse(JsonElement e)
    {
        if (!e.TryGetProperty("image", out var im) || im.ValueKind != JsonValueKind.Object) return null;
        var file = im.TryGetProperty("file", out var f) && f.ValueKind == JsonValueKind.String ? f.GetString() : null;
        if (!ValidFile(file)) return null;
        double Num(string n, double def, double lo, double hi) =>
            im.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.Number ? Math.Clamp(v.GetDouble(), lo, hi) : def;
        var bg = im.TryGetProperty("bg", out var b) && b.ValueKind == JsonValueKind.String ? b.GetString()!.Trim().ToLowerInvariant() : "white";
        if (bg is not ("white" or "none" or "black") && !System.Text.RegularExpressions.Regex.IsMatch(bg, "^#[0-9a-f]{6}$")) bg = "white";
        return new UserImage(file!, Num("size", 1, 0.5, 2), Num("x", 0, -50, 50), Num("y", 0, -50, 50), bg,
            im.TryGetProperty("fill", out var fl) && fl.ValueKind == JsonValueKind.True);
    }
}

sealed class ButtonAction
{
    public string Type = "";
    public string? Path, Aumid, Target, Keys, Args, Process, Cmd;
    /// <summary>stat only: which live number the key shows (cpu, ram, battery, disk, net, clock).</summary>
    public string? Stat;
    public bool Focus = true;
    /// <summary>audioOutput only: names (or parts of names) of the outputs to cycle through, in order.</summary>
    public string[]? Devices;
}

/// <summary>Loads deck.json, extracts icons, and reloads when the file changes.</summary>
sealed class DeckStore
{
    public Deck Current { get; private set; } = Deck.Empty;
    public event Action? Changed;
    public event Action<string>? Error;
    /// <summary>The last reload came from a dock change on the phone (no need to tell the laptop about it).</summary>
    public bool FromPhone { get; private set; }
    DateTime _phoneSave;

    FileSystemWatcher? _watcher;
    Timer? _debounce;

    public void Load(bool notify = false)
    {
        try
        {
            if (!File.Exists(Paths.Deck)) File.Copy(Paths.DefaultDeck, Paths.Deck);
            var deck = Deck.Parse(ReadWithRetry(Paths.Deck));
            Icons.Prepare(deck);
            Current = deck;
            FromPhone = DateTime.UtcNow - _phoneSave < TimeSpan.FromSeconds(5);
            _phoneSave = default;
            Log.Write($"deck.json loaded: {deck.Pages.Count} page(s), {deck.AllButtons.Count()} button(s)");
            if (notify) Changed?.Invoke();
        }
        catch (Exception ex)
        {
            Log.Write("deck.json error: " + ex.Message);
            Error?.Invoke(ex.Message);
        }
    }

    public void Watch()
    {
        _debounce = new Timer(_ => Load(notify: true));
        _watcher = new FileSystemWatcher(Paths.Data, "deck.json")
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size,
        };
        _watcher.Changed += (_, _) => Kick();
        _watcher.Created += (_, _) => Kick();
        _watcher.Renamed += (_, _) => Kick();
        _watcher.EnableRaisingEvents = true;
    }

    void Kick() => _debounce?.Change(400, Timeout.Infinite);

    /// <summary>
    /// Saves a deck from the editor: checks it first (throws FormatException with a readable message),
    /// keeps the previous file as deck.json.bak, and writes it with the help comments on top. The file watcher
    /// then reloads it and the phone updates.
    /// </summary>
    public void Save(string json, string from = "the editor")
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(json, documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })
                   ?? throw new FormatException("Empty deck");
        var pretty = node.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        Deck.Parse(pretty); // throws if something's wrong; nothing is written then

        var header = File.Exists(Paths.DefaultDeck)
            ? string.Join(Environment.NewLine, File.ReadLines(Paths.DefaultDeck).TakeWhile(l => l.TrimStart().StartsWith("//")))
            : "";
        if (File.Exists(Paths.Deck)) File.Copy(Paths.Deck, Paths.Deck + ".bak", overwrite: true);
        File.WriteAllText(Paths.Deck, (header.Length > 0 ? header + Environment.NewLine : "") + pretty + Environment.NewLine);
        Log.Write("deck.json saved from " + from);
    }

    readonly object _dockLock = new();

    /// <summary>
    /// Changes the dock from the phone: "pin" a key (its id, p{page}b{slot}, or "claude"), "unpin" one (d{i} or
    /// "claude"), or "apps" (show open apps: on; at most: max). Returns a message for the phone when it can't.
    /// </summary>
    public string? EditDock(string cmd, string? id, bool on, int max)
    {
        lock (_dockLock)
        {
            var opts = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
            if (System.Text.Json.Nodes.JsonNode.Parse(ReadWithRetry(Paths.Deck), documentOptions: opts) is not System.Text.Json.Nodes.JsonObject root)
                return "deck.json can't be read";
            if (root["dock"] is not System.Text.Json.Nodes.JsonObject dock) root["dock"] = dock = new System.Text.Json.Nodes.JsonObject();
            if (dock["pinned"] is not System.Text.Json.Nodes.JsonArray pinned) dock["pinned"] = pinned = new System.Text.Json.Nodes.JsonArray("claude", "codex");
            int Index(string what) { for (int i = 0; i < pinned.Count; i++) if (pinned[i]?.ToJsonString() == what) return i; return -1; }

            if (cmd == "pin" && id is "claude" or "codex")
            {
                if (Index($"\"{id}\"") >= 0) return null;
                if (pinned.Count >= Deck.MaxPinned) return "The dock is full";
                // Claude and Codex sit at the top of the dock, Claude first.
                int at = id == "codex" && Index("\"claude\"") is var ci && ci >= 0 ? ci + 1 : 0;
                pinned.Insert(at, id);
            }
            else if (cmd == "pin" && id != null)
            {
                static System.Text.Json.Nodes.JsonNode? At(System.Text.Json.Nodes.JsonNode? list, int i) =>
                    list is System.Text.Json.Nodes.JsonArray a && i >= 0 && i < a.Count ? a[i] : null;
                var m = System.Text.RegularExpressions.Regex.Match(id, @"^p(\d)b(\d{1,2})$");
                if (!m.Success || At(At(root["pages"], int.Parse(m.Groups[1].Value))?["buttons"], int.Parse(m.Groups[2].Value)) is not System.Text.Json.Nodes.JsonObject key)
                    return "That key is gone";
                if ((key["action"]?["type"]?.GetValue<string>() ?? "").Equals("stat", StringComparison.OrdinalIgnoreCase)) return "Live tiles can't go in the dock";
                var copy = System.Text.Json.Nodes.JsonNode.Parse(key.ToJsonString())!;
                if (Index(copy.ToJsonString()) >= 0) return null;
                if (pinned.Count >= Deck.MaxPinned) return "The dock is full";
                pinned.Add(copy);
            }
            else if (cmd == "unpin" && id is "claude" or "codex")
            {
                int i = Index($"\"{id}\"");
                if (i < 0) return null;
                pinned.RemoveAt(i);
            }
            else if (cmd == "unpin" && id != null && id.Length > 1 && id[0] == 'd' && int.TryParse(id.AsSpan(1), out var di))
            {
                if (di < 0 || di >= pinned.Count) return null;
                pinned.RemoveAt(di);
            }
            else if (cmd == "apps")
            {
                dock["apps"] = on;
                if (max >= 1 && max <= 6) dock["max"] = max;
            }
            else return null;

            _phoneSave = DateTime.UtcNow;
            Save(root.ToJsonString(), "the phone (dock)");
            return null;
        }
    }

    /// <summary>deck.json as plain JSON (comments removed), for the editor.</summary>
    public static string ReadPlainJson()
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(ReadWithRetry(Paths.Deck), documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        return node?.ToJsonString() ?? "{}";
    }

    static string ReadWithRetry(string path)
    {
        for (int i = 0; ; i++)
        {
            try { return File.ReadAllText(path); }
            catch (IOException) when (i < 5) { Thread.Sleep(100); }
        }
    }
}
