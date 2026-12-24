# Changelog

## 1.7.2 — 24 December 2026

- **Move keys between pages in Customize.** Drag a key and hold it over another page's tab, or at the left or right side of the deck, for half a second: that page opens and you drop the key where you want it. A key already in that slot swaps places, also across pages.
- **Quick drop on a tab:** the key goes to that page's first free slot. A page without one shows **Full** and the key stays where it was.
- **Esc**, or letting go outside the deck, puts the key back. Nothing reaches the phone until you drop it, and one **Undo** takes back the whole move.

## 1.7.1 — 20 December 2026

- **Covers no longer vanish while a maximized app is in front.** On a monitor without a taskbar (a second screen, or an auto-hiding taskbar), a maximized window fills the whole screen, and CapDeck took it for a borderless game: game mode switched on and the phone lost the cover until the player's own window was opened. Maximized apps and windows with a title bar no longer count as games.
- **Game mode can be turned off.** The Game mode key now steps through **Game: auto**, **Game: on** and **Game: off**; Off never switches it on, so covers and the open-apps check always run. The tray menu has the same three choices, and the choice is kept when CapDeck restarts.

## 1.7.0 — 18 December 2026

- **A moving background in the Full art player**, as Apple Music does it: copies of the cover turn and drift slowly behind the controls, blurred into a soft wash of its colours with the colour turned up. It settles to a stop while the music is paused, and a new song's colours fade in over about a second. Drawn small, 15 times a second, so it's light on an old iPhone.
- **The cover blurs as it fades:** it stays sharp to about halfway, then gets steadily softer until it melts into the background, instead of turning see-through while still sharp. Next to the cover the background carries the cover's own edge colours, so there's no seam. The blur is a true one (close to Gaussian) with a faint grain, so dark covers don't show bands; it's made once per song, nothing blurs live.
- **Theme → Background: Moving | Still.** Still keeps the backdrop that doesn't move. Each phone remembers its own pick.
- **Smoother song changes:** the old cover waits until the new one is decoded before it fades, and the small zoom on the new cover is gone (it made the fade stutter on older iPhones).

## 1.6.1 — 18 December 2026

- **Up next jumps straight to the song you tap.** When the song is part of the playlist, album or Liked Songs that's playing, that list starts again at it, with no songs flashing past.
- **Skipping lands on the right song.** Songs you queued by hand, radio, artist mixes and playlists Spotify makes for you (Daily Mix, Your Top Songs…) still get there by skipping, muted on the laptop. Spotify sometimes drops a skip, so CapDeck now checks where it landed and skips the rest of the way. Playlists Spotify makes for you are always skipped through: the copy Spotify gives apps isn't the one you hear, so a jump could land on another song.
- **The phone shows the right song.** While CapDeck skips, the phone doesn't flash through the songs in between. After a jump or a song started from the Music panel, it looks again over the next few seconds, since Spotify can report the new song late.

## 1.6.0 — 18 December 2026

- **Play on (Spotify Connect):** in the Full art player, the speaker button opens a list of the devices Spotify can play on: this laptop, your phone, speakers, TVs. Tap one and the music moves there and keeps playing. Under "This laptop", the laptop's outputs (Headphones, Speakers…) are two buttons; picking one while the music is elsewhere brings it back to the laptop.
  - **Playing on another device:** the player keeps showing the song, its cover and its time, and play, pause, skip, seek and the volume slider control that device. The speaker button turns green with the device's name. CapDeck asks Spotify every 3 seconds while the music is elsewhere, every 15 seconds while nothing plays here, and not at all while Spotify plays on the laptop.
- **The Music panel:** the list button in the Full art player opens a panel over the cover with four tabs. The song's keys and volume stay on the right.
  - **Up next**, as before.
  - **Search:** type a song, album or playlist; results come in as you type. Tap a song to play it, **+** to add it to Up next, an album or playlist to open it. While the keyboard is up, the panel spreads across the screen with two columns of results.
  - **Liked:** your Liked Songs, newest first, with a Shuffle button. Tap a song and the rest of the list plays after it.
  - **Playlists:** your playlists as covers. Tap one for its songs, with Play and Shuffle; tap a song to play the playlist from there.
  - Lists load 50 songs at a time as you scroll. The song that's playing shows in green.
- Playlists need a new Spotify permission: connected before 1.6, choose **Connect Spotify** in the tray once more. Spotify doesn't let apps list the songs of playlists it makes for you (Discover Weekly, Daily Mix…) or of other people's; those open with Play and Shuffle only.

## 1.5.1 — 18 December 2026

- **Covers come only from Spotify now.** With the Spotify connection, a Spotify song's album cover comes from Spotify itself and is saved once per song. Without it, CapDeck uses the picture the Spotify app gives Windows. CapDeck no longer looks covers up on Apple's iTunes, so nothing about your songs leaves the laptop except to Spotify. The old cover folder (`covers\`, which held iTunes covers) is removed once; Spotify's covers go in `spotify-covers\`.
- **Music videos no longer leave their frame as the cover.** While a song plays as a music video, the Spotify app hands Windows a frame of the video. CapDeck now spots those (a wide picture rather than a square cover) and keeps the album cover the song already had; switching back to audio brings the cover back within a few seconds. A frame is never saved as a song's cover.
- When Spotify hasn't caught up with a skip yet, or reports nothing because it was idle, the cover is asked for again a moment later (then every 20 seconds while the song plays, or every two minutes when offline) instead of not until CapDeck restarts.
- A live or remastered version keeps its own cover instead of sharing the original's.

## 1.5.0 — 18 December 2026

- **Codex panel:** a card for OpenAI's Codex next to the Claude one: Working / Needs you / Done with a timer, what Codex is doing ("Shell: npm test", "Editing files") and its plan usage (the 5-hour window and the week, or one ring for plans with a weekly limit only).
  - CapDeck only reads the session logs Codex writes on the laptop (`~/.codex/sessions`). Nothing to connect, no tokens, nothing sent anywhere.
  - Tray → **Show Codex panel on phone** turns it on or off (on by default when Codex is installed).
  - With Claude and Codex both on, Drive's dashboard shows both cards (Up next moves to the big player), and the keycap themes get a **Claude | Codex** switch that flips by itself to the one that starts working or needs you.
- **Nib,** Codex as a little character: an indigo keycap with a `>_` prompt on top. Like Spark, it looks around while Codex works (its cursor blinking), hops with a red badge when Codex needs you, smiles with a green tick when done and sleeps when idle. It sits in the dock and in the middle of its rings; the keycap themes get a matching buddy.
- **Your own pictures on keys:** in Customize deck, pick **Image** under Icon and choose a PNG, JPG, SVG, ICO or WebP (or drop it on the panel). Set its size, drag it into place, and pick a white, clear, black or any-colour background, fitted inside the tile or filling it. Previews show the keycap and the Drive icon as you go.
- **Always landscape:** a phone held upright draws the deck sideways, so it's ready when you tip the phone, even with rotation lock on.
- **Full art music style (Drive):** the cover fills the left side of the big player and melts into a blur of itself, with the title, scrubber, keys, volume and the audio output on the right. The song card on the dashboard gets the same look. A new song cross-fades the cover and its blur. Pick it in the Theme sheet: **Music → Classic | Full art**.
  - The dock slides away while the player is open, so the cover runs from the left edge of the screen. Swipe right from the left edge to bring the dock back (the cover moves over beside it, with a soft edge), swipe left on it to send it away again. Each phone remembers which you chose. On the right the cover goes out of focus and melts into a blur that carries its colours across the screen, like Apple Music.
  - On a light cover the dock (when shown) turns a darker glass, so the clock stays readable.
  - The song card darkens a little under its keys and gives them a soft shadow, so they show up on white covers too.
  - Roomier controls: a bigger title, larger keys spread across the panel, more space between the rows.
  - Close it with the round ⌄ button on the cover or a swipe down on the cover. The old bar at the top edge is gone: reaching for it pulled down the phone's notifications.
  - Smoother song changes: the title and the cover change together. Spotify sends a new song's title a moment before its cover; the phone now waits for the cover (up to about a second and a half) instead of showing the new title over the old cover. A new cover is fully loaded, with its blur, before it fades in, so there's no grey or half-drawn step. The sharper copy that follows swaps in with a short fade, and an old cover no longer hangs on screen before vanishing.
  - Opening and closing: the cover's fade changes in flight, so it leaves and lands looking just like the song card's own cover and never hides the card's song and keys. The dashboard is there at once under the fading blur. On older iPhones the song card's top corners are rounded again (they showed square).
  - A long title that scrolls now lines up with the artist under it (it used to start a little to the right), and the song and artist no longer sit in a faint dark box.
- **Sharper covers:** covers are now kept at up to 1200 px (they were 240 px). Album art looked up online comes at 1200 px, and Spotify's at its full 640 px. The dock, the keycap card and the rest screen get a small copy, so they load as fast as before.
- Pin Codex to the dock on the phone (hold the dock) or in Customize deck (**+ Codex**). A deck without a `"dock"` setting pins both.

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
