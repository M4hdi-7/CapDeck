<p align="center">
  <img src="docs/icon.png" width="88" alt="CapDeck icon">
</p>

<h1 align="center">CapDeck</h1>

<p align="center">
  <b>Turn a spare phone into a Stream Deck for your Windows PC.</b><br>
  Keycap-style keys, a music player with Spotify's queue, live system tiles, Teams mic control and Claude Code / Codex status cards.
</p>

<p align="center">
  <a href="https://github.com/M4hdi-7/CapDeck/releases/latest"><img src="https://img.shields.io/github/v/release/M4hdi-7/CapDeck?label=download&color=ff8a1f" alt="Latest release"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078d4" alt="Windows 10 and 11">
  <img src="https://img.shields.io/badge/phone-any%20browser-555" alt="Works in the phone's browser">
  <a href="LICENSE"><img src="https://img.shields.io/github/license/M4hdi-7/CapDeck?color=555" alt="MIT licence"></a>
</p>

<p align="center">
  <a href="https://github.com/M4hdi-7/CapDeck/releases/latest"><b>Download</b></a> ·
  <a href="#quick-start">Quick start</a> ·
  <a href="MANUAL.md">Manual</a> ·
  <a href="CHANGELOG.md">Changelog</a>
</p>

<p align="center">
  <img src="docs/hero-v3.png" alt="Two phones running CapDeck: the Full art player, where the cover melts into its own blur, and the key grid with the music player and the Claude and Codex card">
</p>

A small tray app on your PC serves a web page to your phone over Wi-Fi. There's no app to install on the phone: open the link, add it to the home screen, and the old phone in your drawer becomes a control deck. It works on iPhone and Android, was built on an iPhone 6s in landscape, and scales to any phone or tablet screen.

## Features

| | |
|---|---|
| **🎹 Keys for everything** | Open apps (or bring them to the front), websites, folders, keyboard shortcuts you record, media keys, lock, display off. A numpad page sends real numpad keys. Give any key your own picture, sized and placed the way you like. |
| **🎵 Music player** | Whatever Windows is playing, with cover, seek and per-app volume. Tap the cover for the big player, where the album's colours glow behind everything. |
| **🟢 Spotify, optional** | Up next with tap-to-play, shuffle, repeat and a Liked Songs heart; in the Full art player, Search, Liked Songs, Playlists and **Play on** (move the music to your phone, a speaker or a TV). Through your own free Spotify developer app. |
| **📊 Live tiles** | CPU with a history line, RAM, battery, disk, network speed and a clock. They turn amber, then red, when something needs attention. |
| **🎙️ Meetings** | Mute every microphone in Windows, raise your hand or leave a Teams call. The meeting page appears by itself when a call starts. |
| **🔀 Pages that follow you** | Link a page to an app: bring VS Code to the front and your coding keys appear. |
| **🤖 Claude Code card** | Working / Needs you / Done with a timer and what Claude is doing, plus your 5-hour and weekly usage. It chimes when Claude needs you. Don't use Claude? Untick it in the tray and the music player takes the space. |
| **⌨️ Codex card** | The same for OpenAI's Codex, read from the session logs it keeps on your PC: state, timer, what it's doing and its usage. With both on, the dashboard shows both cards. |
| **🚗 Drive theme** | Besides the keycaps, a car-dashboard look: a liquid-glass dock with the apps open on your laptop, Claude and Codex as little characters, rounded app icons, widgets, and a full-screen player tinted with the album's colours, or the **Full art** style where the cover fills half the screen and melts, blurring as it goes, into a slowly moving wash of its own colours. Pick it with the Theme key. |
| **🕰️ Rest screen** | A big keycap clock when the PC is locked or asleep, or the phone has been idle for a while. |
| **⌨️ Type on PC** | Type on the phone's keyboard (any language) and send it to the PC or its clipboard. |
| **🎮 Light on resources** | About 20 MB of memory, low priority, Windows efficiency mode. Game mode pauses the extras while a fullscreen game runs. |

## Screenshots

<table>
  <tr>
    <td width="50%"><img src="docs/drive-home-v2.png" alt="Drive theme home screen with the dock and rounded app icons"><br><sub><b>Drive theme.</b> Rounded app icons and a dock with the song, Claude and Codex as little characters and the apps open on your laptop. Hold the dock to change it.</sub></td>
    <td width="50%"><img src="docs/drive-dash-v2.png" alt="Drive dashboard with the Full art song card and the Claude and Codex usage rings"><br><sub><b>Dashboard.</b> The song on its own cover, with Claude's and Codex's state and usage rings side by side.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/fullart-v2.png" alt="Full art player: the cover fills half the screen and blurs away into a moving wash of its colours"><br><sub><b>Full art player.</b> The cover fills half the screen and blurs away into a slowly moving wash of its own colours. Swipe from the left edge for the dock, swipe down or tap the arrow to close.</sub></td>
    <td width="50%"><img src="docs/player-v2.png" alt="Big player with Spotify's Up next"><br><sub><b>Big player.</b> The cover's colours, Spotify's queue, shuffle, repeat and like. Hide the queue for a full-width view.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/playon.png" alt="Play on: the list of Spotify devices, with the music moved to a living-room speaker"><br><sub><b>Play on.</b> Move the music between the laptop, your phone, speakers and TVs. The button turns green with the device's name while it plays there.</sub></td>
    <td width="50%"><img src="docs/music-panel.png" alt="The Music panel over the cover, showing your playlists as covers"><br><sub><b>Music panel.</b> Up next, Search, Liked Songs and your Playlists over the cover, with the song's keys still in reach.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/keycaps-agents.png" alt="Keycap deck with the music player and the Claude and Codex card"><br><sub><b>Keycaps.</b> The key grid with the player and one card for Claude and Codex: tap the switch to flip between them.</sub></td>
    <td width="50%"><img src="docs/tiles-v2.png" alt="Live tiles page"><br><sub><b>Live tiles.</b> CPU, RAM, battery, clock, disk and network, measured only while they're on screen.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/rest-v2.png" alt="Rest screen with a keycap clock"><br><sub><b>Rest screen.</b> The time on four keycaps, with the song and Claude's state underneath.</sub></td>
    <td width="50%"><img src="docs/customize-v2.png" alt="Customize page in the browser, giving a key its own picture"><br><sub><b>Customize.</b> Pick apps from everything installed, record shortcuts, drag keys around and between pages, give a key your own picture. The phone updates as you edit.</sub></td>
  </tr>
</table>

## Quick start

1. **Download** `CapDeck-win-x64.zip` from [Releases](https://github.com/M4hdi-7/CapDeck/releases/latest), unzip it anywhere (for example `%LOCALAPPDATA%\Programs\CapDeck`) and run `CapDeck.exe`. No .NET install needed.
2. **Allow it on private networks** when Windows asks. Your home Wi-Fi must be set to **Private** in Windows (Settings → Network & internet → Wi-Fi → your network → Private network); on public Wi-Fi such as cafés, CapDeck stays unreachable on purpose.
3. **Pair your phone:** the QR code opens by itself the first time (later: tray icon → *Pair a phone*). Scan it, open the link, add it to the home screen (iPhone: **Share → Add to Home Screen**; Android: **⋮ → Add to Home screen**) and open CapDeck from the new icon. On Android, tap the deck once to go full screen.

Then keep the phone on a charger with its screen always on (iPhone: auto-lock *Never*; Android: Developer options → *Stay awake*). *Guided Access* (iPhone) or *App pinning* (Android) keeps it locked to CapDeck.

<details>
<summary><b>Build from source</b></summary>

<br>

Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
git clone https://github.com/M4hdi-7/CapDeck.git
cd CapDeck
.\install.ps1 -StartWithWindows
```

This builds and installs to `%LOCALAPPDATA%\Programs\CapDeck`, adds a firewall rule for private networks (Windows asks for permission once), starts CapDeck and makes it start when you sign in.

</details>

## Make it yours

Tray icon → **Customize deck…** opens the editor in your browser (it only works on the PC itself). You get up to 6 pages of 12 keys, each with its own colour, and you can make a page show itself during Teams calls or when a chosen app is in front. Everything is saved to `%APPDATA%\CapDeck\deck.json`, which you can also edit by hand; see the [manual](MANUAL.md#4-changing-the-keys).

**Optional extras:**
- **Claude Code:** tray icon → *Connect Claude Code*, then start a new Claude Code session. It adds CapDeck's hooks to `~/.claude/settings.json` (backup kept; details in the [manual, §5](MANUAL.md#5-claude-code-integration)).
- **Spotify:** create a free app at developer.spotify.com, put its Client ID in `deck.json`, then tray → *Connect Spotify*. See the [manual, §6](MANUAL.md#6-optional-spotify-connection). Playback controls need Premium; that's Spotify's rule for developer apps.

## Privacy and security

- The phone and the PC talk directly over your Wi-Fi, and every phone request needs the pairing key from the QR code. The connection is plain HTTP, so use CapDeck on networks you trust: it's meant to be reachable on private networks only, never on café or hotel Wi-Fi.
- The editor, the pairing page and the Claude hooks only answer the PC itself. Requests that arrive under another site's name are refused, so web pages can't reach CapDeck through DNS rebinding.
- The only things that leave your PC:
  - Claude Code's access token, sent to `api.anthropic.com` to read your usage (Codex's usage comes from its own log files, so nothing is sent for it)
  - requests to Spotify's Web API (queue, controls and covers), if you connect it

  Details are in the [manual, §9](MANUAL.md#9-files-and-privacy). To report a security problem, see [SECURITY.md](SECURITY.md).

## Requirements

- Windows 10 (version 2004 or later) or Windows 11, 64-bit
- A phone on the same Wi-Fi: an iPhone with Safari (iOS 15 or later), or an Android phone with Chrome. It's built and tested on iPhone; Android support is new, so reports are welcome in [Issues](https://github.com/M4hdi-7/CapDeck/issues).

## Licence

[MIT](LICENSE). CapDeck isn't affiliated with Elgato, Microsoft, Spotify, Apple or Anthropic; their names only describe what CapDeck works with.
