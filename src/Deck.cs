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

    public IEnumerable<Button> AllButtons => Pages.SelectMany(p => p.Buttons).OfType<Button>();
    public Button? Find(string id) => AllButtons.FirstOrDefault(b => b.Id == id);

    /// <summary>Look Spotify covers up on iTunes ("coverLookup": "itunes" or "off").</summary>
    public bool CoverLookup { get; private set; } = true;

    /// <summary>Look of the deck: "light" (grey aluminium) or "dark" (black case, grey keys shading darker row by row).</summary>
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
                deck.CoverLookup = false;
            deck.SpotifyClientId = Str(root, "spotifyClientId");
            if (Str(root, "theme") is "dark" or "f75") deck.Theme = "dark";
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
                        page.Buttons.Add(be.ValueKind == JsonValueKind.Null ? null : ParseButton(be, pi, bi));
                        bi++;
                    }
                }
                deck.Pages.Add(page);
                pi++;
            }
            if (deck.Pages.Count == 0) throw new FormatException("\"pages\" is empty.");
            return deck;
        }
    }

    static Button ParseButton(JsonElement e, int pi, int bi)
    {
        var b = new Button
        {
            Id = $"p{pi}b{bi}",
            Label = Str(e, "label") ?? "",
            Icon = Str(e, "icon"),
            Cap = Str(e, "cap"),
        };
        if (!e.TryGetProperty("action", out var a) || a.ValueKind != JsonValueKind.Object)
            throw new FormatException($"Button \"{b.Label}\" on page {pi + 1} has no \"action\".");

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
    /// <summary>URL of the extracted app icon, when there is one.</summary>
    public string? IconUrl;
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
    public void Save(string json)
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
        Log.Write("deck.json saved from the editor");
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
