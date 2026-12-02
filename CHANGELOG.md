# Changelog

## 1.3.0 — 2 December 2026

- **Connect Claude Code:** a new tray item adds CapDeck's hooks to Claude Code's `settings.json` in one click, so the Claude card shows Working / Needs you / Done. It only touches CapDeck's own entries, keeps a backup (`settings.json.capdeck-backup`), never writes a file that isn't valid JSON, and **Disconnect Claude Code** removes them again. Hooks added by hand are recognised.
- **Claude card hint:** until Claude Code is connected, the card says where to connect it instead of sitting on Idle.

## 1.2.0 — 2 December 2026

- **Android phones:** CapDeck now works in Chrome on Android. The QR code holds the laptop's IP address, which every phone can open; phones that can find the laptop by name (iPhones) move to the `name.local` link by themselves, so it still survives a new IP from the router.
- **Full screen on Android:** the first tap puts the deck in full screen and turns it sideways (Android only opens home-screen sites full screen on https). The tap never presses a key.
- **Pairing page:** an iPhone / Android switch with the setup steps for each phone.
- **More screen shapes:** the layout fills even wider screens (for example Android with Chrome's address bar showing) and taller ones (iPads, foldables), where the Claude card gets a bigger buddy.

## 1.1.0 — 2 December 2026

- **Claude buddy:** a small keycap character in the Claude card acts out what Claude is doing: working, needs you, done or idle. The card is outlined in orange while Claude works and yellow when it needs you.
- **Big player redesign:** with Up next shown, the cover is centred with its keys beside it and the song underneath. With Up next hidden, a big cover sits on the left, with the song and an "Up next" card (tap it to open the list) on the right.
- **Rest screen:** a larger keycap clock. The date, the laptop's state, the song and Claude's state sit in the corners instead of one line.
- **Long titles** in the player slide to their end and back, so you can read all of them.
- **Fits any screen:** the layout stretches to wider phones and taller tablets instead of leaving empty bands, and keeps clear of the notch.
- **Tabs and status:** the status strip always has room for its text; page tabs are more compact, scroll sideways when there are many (with a fade at the edge), and switch when your finger lifts.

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
