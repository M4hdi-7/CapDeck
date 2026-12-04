# Changelog

## 1.4.0 — 5 December 2026

- **Drive theme:** a new car-dashboard look next to the keycaps.
  - A liquid-glass dock (WebGL; frosted CSS when WebGL isn't available) with:
    - the time and the date, plus a red tag only when the laptop is offline or its battery is low
    - the song, then what you pin (Claude to start with), then the deck's apps open on the laptop, newest first, as many as fit (at most 2, 3 or 4)
    - a home / dashboard switch
  - **Customize the dock:** hold it on the phone. Items jiggle, − takes one off, + on a key (or an open app) pins it, and the bar at the top turns open apps on or off and sets how many. The same options are in Customize deck on the laptop. Pinned keys are copies, saved in `deck.json` under `"dock"`.
  - **Spark,** Claude as a little character: looks around while working, hops with a red badge when it needs you, smiles with a green tick when done, and sleeps when idle. It sits in the dock and in the middle of the usage rings.
  - Keys become rounded app icons with name pills and running dots; pages are dots.
  - Live tiles become ring widgets.
  - The dashboard holds the song card in the album's colours, Claude's usage rings, and Up next (or the laptop's clock and battery).
  - The song card puts the cover in the middle with the title and artist centred under it, the time either side of the bar, then the keys and the volume. A title too long for its line waits a moment, then scrolls slowly round so all of it can be read, like Apple Music.
  - The big player is full-screen in the album's colours. It has a draggable scrubber, shuffle / repeat / like, a volume pop-up and a slide-in Up next.
  - The rest screen becomes a lock-screen clock.
  - The Claude card shows usage rings with Spark in the middle, a state pill with its timer, what Claude is doing, and when the limits reset (on wider screens).
  - Play, pause and skip are filled shapes with their corners rounded into them (an even gap between the pause bars); shuffle, repeat and like are matching pills that fill white when on.
  - Motion:
    - the cover flies from its card into the big player while the album's colours fade in, and flies back on close (the dock's thumbnail stays put, so the cover lands on it without blinking)
    - home and dashboard swap: one fades out before the other zooms or rises in
    - presses spring back
    - the page dot stretches to the next page
    - sheets and the Up next / volume panels spring out of their buttons
    - all of it is off when the phone asks for reduced motion
  - The numpad has flat calculator keys, like Apple's Calculator: white digits, grey operators and an orange Enter (dark grey digits in Drive Dark).
- **Drive Dark:** Drive at night, with a graphite wallpaper and dark glass (`"theme": "drive-dark"`).
- **Full screen on phones with a Dynamic Island or notch:** the case or wallpaper runs to the screen's edges instead of black bands. Keys and cards stay inside the safe area; in Drive the dock moves out to the side without the island.
- **Theme picker:** the Theme key opens a sheet with Keycaps Light, Keycaps Dark, Drive and Drive Dark. Each phone keeps its own pick.
- **Claude panel switch:** tray → *Show Claude panel on phone* hides the Claude card (and its chime) for people who don't use Claude Code; the music player takes its place. It starts on only if Claude Code is installed on the PC.
- **Laptop battery** is sent to the phone (the Drive dock warns when it's low) and updates when it changes.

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
