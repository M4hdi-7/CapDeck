using System.Diagnostics;
using System.Net.Sockets;

namespace CapDeck;

static class Program
{
    [STAThread]
    static int Main()
    {
        using var mutex = new Mutex(true, @"Local\CapDeck.SingleInstance", out bool first);
        if (!first)
        {
            Native.MessageBox(IntPtr.Zero, "CapDeck is already running. Look for its icon in the system tray.", "CapDeck", 0x40);
            return 0;
        }

        Native.SetProcessDpiAwarenessContext(new IntPtr(-4)); // per-monitor v2, for a crisp tray icon
        Paths.MoveFromOldName();
        Directory.CreateDirectory(Paths.Data);
        Log.Init();
        Power.Init();

        var settings = Settings.Load();
        var store = new DeckStore();
        var tray = new Tray();
        string? startupError = null;
        store.Error += msg => startupError ??= msg;
        store.Load();

        var media = new Media { SpotifyCoversEnabled = () => store.Current.SpotifyCovers };
        _ = Task.Run(SpotifyCovers.RemoveOldCache); // 1.5.1: covers come only from Spotify now
        Spotify.ClientId = () => store.Current.SpotifyClientId;
        Spotify.Init(settings.Port);
        ClaudeSetup.Port = settings.Port;
        var claude = new Claude();
        using var codex = new Codex();
        var server = new Server(settings, store, media, claude, codex);
        media.Changed += server.OnMediaChanged;
        claude.Changed += server.OnClaudeChanged;
        codex.Changed += server.OnCodexChanged;
        try
        {
            server.Start();
        }
        catch (SocketException ex)
        {
            Log.Write("Could not listen: " + ex.Message);
            Native.MessageBox(IntPtr.Zero,
                $"CapDeck couldn't use port {settings.Port}. Another program may be using it.\n\nChange \"port\" in {Paths.Settings} and start CapDeck again.",
                "CapDeck", 0x10);
            return 1;
        }

        tray.BuildMenu = () =>
        [
            new($"Phone link: {settings.PhoneUrl.Split('?')[0]}", Enabled: false),
            new("Customize deck…", () => Shell($"http://localhost:{settings.Port}/edit")),
            new("Pair a phone (QR code)…", () => Shell($"http://localhost:{settings.Port}/pair")),
            new("Copy phone link", () =>
            {
                if (tray.CopyText(settings.PhoneUrl))
                    tray.Balloon("Phone link copied", "Open it on the phone, then add it to the home screen.");
            }),
            new("Open deck on this PC", () => Shell(settings.LocalUrl)),
            Tray.MenuItem.Separator,
            ClaudeSetup.IsConnected()
                ? new("Disconnect Claude Code", () =>
                {
                    var (ok, msg) = ClaudeSetup.Disconnect();
                    tray.Balloon(ok ? "Claude Code disconnected" : "Claude Code not changed", msg);
                    claude.Refresh();
                })
                : new("Connect Claude Code", () =>
                {
                    var (ok, msg) = ClaudeSetup.Connect();
                    tray.Balloon(ok ? "Claude Code connected" : "Claude Code not connected", msg);
                    claude.Refresh();
                }),
            new("Show Claude panel on phone", () =>
            {
                settings.SetClaudePanel(!settings.ClaudePanel);
                server.BroadcastDeck();
            }, Checked: settings.ClaudePanel),
            new("Show Codex panel on phone", () =>
            {
                settings.SetCodexPanel(!settings.CodexPanel);
                server.BroadcastDeck();
            }, Checked: settings.CodexPanel),
            Spotify.IsConnected
                ? new("Disconnect Spotify", Spotify.Disconnect)
                : new("Connect Spotify (for the queue)", () =>
                {
                    var url = Spotify.LoginUrl();
                    if (url != null) Shell(url);
                    else tray.Balloon("Spotify Client ID needed",
                        $"Create an app at developer.spotify.com with redirect URI {Spotify.RedirectUri}, then put its Client ID in deck.json as \"spotifyClientId\".");
                }),
            Tray.MenuItem.Separator,
            new("Game mode: Automatic", () => server.SetGameMode("auto"), Checked: server.GameMode == "auto"),
            new("Game mode: Always on", () => server.SetGameMode("on"), Checked: server.GameMode == "on"),
            new("Game mode: Off", () => server.SetGameMode("off"), Checked: server.GameMode == "off"),
            Tray.MenuItem.Separator,
            new("Edit buttons (deck.json)", () => Shell(Paths.Deck)),
            new("Open data folder", () => Shell(Paths.Data)),
            new("Start with Windows", () => Autostart.Set(!Autostart.IsEnabled), Checked: Autostart.IsEnabled),
            Tray.MenuItem.Separator,
            new("Exit CapDeck", tray.Quit),
        ];

        tray.Create(AppIcon.CreateTrayIcon());
        Focus.Changed += server.OnFocusChanged;
        Focus.Watch(); // on the tray thread: its message loop delivers the focus events
        Native.WTSRegisterSessionNotification(tray.Handle, 0); // lock/unlock, for the phone's rest screen
        tray.SystemMessage = server.OnSystemMessage;
        UpdateTip(tray, 0);

        store.Error += msg => tray.Balloon("deck.json has a problem", msg + "\nThe previous buttons stay active until it's fixed.");
        store.Changed += () =>
        {
            server.BroadcastDeck();
            if (!store.FromPhone) tray.Balloon("Buttons updated", "deck.json reloaded and sent to the phone.");
        };
        store.Watch();
        server.ClientsChanged += n => UpdateTip(tray, n);
        server.CopyToClipboard = text => tray.Invoke(() => tray.CopyText(text));
        Audio.Watch(server.OnAudioDevicesChanged);
        _ = media.StartAsync();
        _ = Task.Run(codex.Start); // the first read of Codex's logs can take a moment

        if (startupError != null)
            tray.Balloon("deck.json has a problem", startupError);
        else if (!File.Exists(Path.Combine(Paths.Data, ".welcomed")))
        {
            // First run: show the QR code and setup steps straight away.
            tray.Balloon("CapDeck is running", "Scan the QR code to set up the phone. It's also in this icon's menu.");
            Shell($"http://localhost:{settings.Port}/pair");
            try { File.WriteAllText(Path.Combine(Paths.Data, ".welcomed"), ""); } catch { }
        }

        tray.Run();
        server.Stop();
        Log.Write("Exited");
        return 0;
    }

    static void UpdateTip(Tray tray, int clients) =>
        tray.SetTip(clients switch
        {
            0 => "CapDeck · waiting for the phone",
            1 => "CapDeck · phone connected",
            _ => $"CapDeck · {clients} devices connected",
        });

    static void Shell(string target)
    {
        try { Power.Launch(new ProcessStartInfo(target) { UseShellExecute = true }); }
        catch (Exception ex) { Log.Write($"Open '{target}' failed: {ex.Message}"); }
    }
}
