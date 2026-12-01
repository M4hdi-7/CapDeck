# Changelog

## 1.0.0 — 2 December 2026

First public release.

- Tray app for Windows with a raw-socket HTTP/WebSocket server, pairing key and QR pairing page; the phone link uses the PC's `.local` name with an IP fallback.
- Phone page in a hardware-keycap look (dark and light), 4 × 3 keys, up to 6 pages, swipe between them, numpad page.
- Keys: apps (with live "running" LEDs and real icons), websites, folders, shortcuts, media keys, lock, display off, mic mute for all of Windows, Teams raise hand / leave, type on PC or copy to its clipboard, game mode, theme, live tiles.
- Music player from Windows' media sessions with per-app volume and the player's own icon; big player with cover-colour glow.
- Optional Spotify connection: Up next with tap-to-play (Spotify is muted while skipping), shuffle, repeat, Liked Songs heart, exact covers. iTunes cover lookup otherwise.
- Live tiles for CPU, RAM, battery, disk, network and clock, sampled only while shown.
- Automatic pages during Teams calls and per foreground app.
- Rest screen with a keycap clock when the PC is locked, asleep or unreachable, or the phone is idle.
- Claude Code card from HTTP hooks, with plan usage.
- Game mode; low-priority, efficiency-mode process using about 20 MB.
- Browser-based Customize editor.
- Security: pairing key on every phone request, laptop-only editor and pairing page, Host-header check against DNS rebinding.
- Before the public release the project was called PhoneDeck; CapDeck moves its old settings folder on first start.
