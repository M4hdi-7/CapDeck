# CapDeck manual

CapDeck turns a spare phone into a control deck for a Windows PC: app keys, a music player, Teams mic control, a Claude Code status card, live system tiles and a few system tools. The PC runs a small tray program; the phone shows a full-screen web page that talks to it over Wi-Fi. It works on iPhone and Android, was designed on an iPhone 6s in landscape, and scales to other phones and tablets.

---

## 1. Everyday use

### The screen

```
┌───────────────────────┬──────────────────────────────────────────────┐
│ MUSIC PLAYER          │ STATUS STRIP              [Main][Meeting][Tools]
│ cover · title · artist├──────────┬──────────┬──────────┬──────────┤
│ progress bar          │   key    │   key    │   key    │   key    │
│ [ ⏮ ][  ⏯  ][ ⏭ ]     ├──────────┼──────────┼──────────┼──────────┤
│ volume fader          │   key    │   key    │   key    │   key    │
├───────────────────────┼──────────┼──────────┼──────────┼──────────┤
│ CLAUDE CARD           │   key    │   key    │   key    │   key    │
│ state · timer · usage │          │          │          │          │
└───────────────────────┴──────────┴──────────┴──────────┴──────────┘
```

**Keys** act when you lift your finger. A small green LED on an app key means that app is open; pressing it brings the app to the front instead of opening a second copy.

**Pages:** swipe left or right on the keys, or tap **Main / Meeting / Tools** at the top.

**Status strip** (top middle) shows, in order of importance:
- a short confirmation after each tap ("Opening Chrome", "Mic muted")
- **Teams call · Mic on / Mic muted** while you're in a call
- **Game mode** while a game is running
- otherwise **Connected** and the laptop's name, or **Laptop offline / Retrying** if it can't reach the laptop

### Music player

- Shows whatever is playing on the laptop: Spotify, or YouTube in Brave, or any other player Windows knows about. If several play at once, Spotify wins.
- The player's own icon (Spotify, Brave…) sits before its name, greyed while paused.
- Colours follow the app: **green for Spotify**, **red for YouTube (Brave)**, orange for anything else.
- **⏮ ⏯ ⏭** control the player. **Tap the progress bar** to jump to that point.
- The **fader** sets that app's own volume (labelled "Spotify", "YouTube"…), not the whole laptop's. If the app has no volume of its own it falls back to the system volume and says "System".
- **Tap the cover or title** to open the **big player**: a large cover with its colours glowing behind it, the full title and big keys. Close it with **✕**.
- With the Spotify connection (§6) the big player also shows **Up next** (tap a song to play it), **shuffle** and **repeat** keys either side of the transport (repeat cycles off → all → this song, shown with a small 1), and a **heart** that adds the song to Liked Songs or removes it.
- **Full art** player with the Spotify connection:
  - The **speaker button** (bottom middle) opens **Play on**: this laptop, your phone, speakers and TVs (every device whose Spotify is open). Tap one and the music moves there. Under "This laptop", pick its output (Headphones, Speakers…). While Spotify plays on another device, the button turns green with that device's name, the player follows that device, and the volume slider sets its volume.
  - The **list button** (bottom right) opens the **Music** panel over the cover, with four tabs: **Up next**, **Search** (songs, albums or playlists; tap a song to play it, **+** adds it to Up next), **Liked** (your Liked Songs, with Shuffle; a song plays with the rest of the list after it) and **Playlists** (tap one for its songs, Play and Shuffle). The panel opens on the tab you used last.
- With the Spotify connection (§6), Spotify songs get their album cover from Spotify itself, saved once per song. Without it, the cover is the picture the Spotify app gives Windows. While a song plays as a **music video**, that picture is a frame of the video: the song keeps the album cover it already had, and the cover comes back when you switch to audio.

### Claude card

| LED | State | Meaning |
|---|---|---|
| orange, pulsing | **Working** | Claude is thinking or running a tool; the timer counts up and the line below shows what it's doing ("Edit app.js") |
| amber, blinking (card outlined) | **Needs you** | A permission prompt or question is waiting |
| green | **Done** | Finished; shows how long the run took and how long ago |
| off | **Idle** | No session running |

A soft chime plays when Claude needs you or finishes (it follows the key-click sound setting).

The two bars show your **plan usage**: the 5-hour window and the week, with reset times. They turn red past 80%. They refresh when Claude finishes and every 5 minutes while the phone is connected.

### Codex card

The same card for OpenAI's **Codex** (the CLI or the VS Code extension): **Working** with what it's doing ("Shell: npm test", "Editing files"), **Needs you** when it asks for approval, **Done** with how long the run took. The usage shows the 5-hour window and the week; plans with a weekly limit only get one bar (one ring in Drive).

CapDeck reads the session logs Codex keeps on the laptop (`~/.codex/sessions`, or `CODEX_HOME` if you set it). There's nothing to connect: the card fills in the next time Codex runs. The numbers are the ones Codex last reported, so they update while Codex is in use.

With **both** cards on, the keycap themes show one card with a **Claude | Codex** switch: tap to change, and it flips by itself to the one that starts working or needs you. Drive's dashboard shows both cards, and Up next moves into the big player.

### Default keys

| Main | Meeting | Tools |
|---|---|---|
| Chrome, VS Code, Spotify, Settings | **Mic** (mutes every microphone; glows red while muted) | Task Manager, Calculator, Explorer, Settings |
| Teams, Snip, Type on PC, Downloads | Raise hand, Leave (Teams shortcuts) | Sound settings, Terminal, Mute PC, Vol down |
| Desktop, Display off, Lock PC | Teams, Type on PC, Snip, Lock PC | Vol up, Play/Pause, **Game mode**, **Theme** |

A fourth page, **Numpad**, is a full numpad (tall + and Enter). It sends real numpad keys, so Excel and games see a numpad; ⌫ repeats while you hold it.

**Mic** mutes the microphone for all of Windows, so nobody can hear you in any app. Teams itself keeps showing its own mic icon as on.

**Raise hand / Leave** send Teams' own shortcuts to the call window and then put focus back where you were. They're dimmed when you're not in a call. (Teams' own control API is often blocked by organisations, which is why it works this way.)

**Type on PC** opens a keyboard sheet at the top of the phone. Type, then:
- **Type it**: types the text into whatever window has focus on the laptop (any language, Arabic included)
- **Copy**: puts it on the laptop's clipboard
- **Close**: keeps the text as a draft for next time

Windows doesn't allow typing into programs running as administrator, and most games ignore it.

### Game mode

Switches on by itself when a game is in front: a fullscreen game, a borderless window covering the screen, or a game listed in `deck.json` under `gameProcesses`. A maximized app isn't a game, even on a monitor without a taskbar. It pauses cover art and the open-apps check and gives memory back to Windows; everything else keeps working. The status strip shows **Game mode**.

The **Game mode** key (Tools) steps through **Game: auto** (switches by itself), **Game: on** (always on) and **Game: off** (never on: covers and the open-apps check always run). The tray menu has the same three choices. The choice is kept when CapDeck restarts.

### Pages that switch by themselves

- **During a Teams call** the Meeting page appears, and when the call ends the phone goes back to the page you were on.
- A page can also follow an app: when that app comes to the front on the laptop (for example VS Code), the phone shows its page.
- **AUTO** under the tab means the phone switched by itself. Picking a page by hand always wins until the next call or app change.
- Set it up in Customize (§4). Nothing switches in game mode.

### Rest screen

A big clock on four keycaps, with the date, the song and Claude's state underneath. It appears when:

- the laptop is **locked** or **asleep** (the top-left corner says which),
- the laptop has been **unreachable** for 30 seconds,
- or nobody has touched the phone for **10 minutes** while nothing plays and there's no call.

It goes away by itself when the reason does (unlock, laptop back, music starts, Claude asks something). **One tap** brings the deck back; that tap never presses a key. iOS doesn't let a web page dim the screen, so the backlight stays at the brightness you set.

### Theme

Four looks. The **Theme** key (Tools) opens a picker; the pick is kept on that phone only. `deck.json` sets the default for phones that haven't picked one.

- **Keycaps Dark:** black case, keys shading from light grey on top to charcoal at the bottom.
- **Keycaps Light:** grey aluminium.
- **Drive:** a car-dashboard look.
  - A **glass dock** on the left shows:
    - the time and the date; a red tag appears under them only when the laptop is offline or its battery is low
    - the song playing (tap to open the player)
    - what you pinned: **Spark** (Claude as a little character: it looks around while Claude works, hops with a red badge when Claude needs you, smiles when done, sleeps when idle; tap it for the dashboard), **Nib** (Codex, an indigo keycap with a `>_` prompt, doing the same for Codex) and any keys
    - below a thin line, the deck's apps that are **open on the laptop**, newest first, as many as fit (tap one to bring it to the front)
    - a button that switches between the **home screen** (your keys as rounded app icons, pages as dots: swipe or tap a dot) and the **dashboard** (the song card, the Claude card and Up next, or the laptop's clock and battery). On the song card a long title scrolls slowly round so you can read all of it; tap the cover or the title for the big player.
  - The **big player** takes its background from the album's colours. It has a scrubber you can drag, shuffle / repeat / like, a volume pop-up and Up next behind the list button.
  - **Music style:** the Theme sheet has **Music → Classic | Full art** while Drive is picked. **Full art** gives the big player the whole screen: the dock slides away and the cover runs from the left edge. Swipe right from the left edge to bring the dock back, swipe left on it to hide it again (each phone remembers). The cover stays sharp to about halfway, then blurs more and more as it melts into the background; the title, scrubber, keys, volume, shuffle, the audio output (tap to switch) and Up next sit on the right. Close it with the round ⌄ button on the cover or a swipe down on the cover. The dashboard's song card gets the same look. Like the theme, each phone keeps its own pick.
  - **Background:** the Theme sheet also has **Background → Moving | Still** for the Full art player. **Moving** (the default) works like Apple Music: copies of the cover turn and drift slowly behind the controls, blurred into a soft wash of its colours, and settle to a stop while the music is paused; a new song's colours fade in over about a second. **Still** is the backdrop that doesn't move. With Reduce Motion on in the phone's settings, the background stays still either way.
  - **Hold the dock** to change it: the items jiggle, **−** takes one off, **+** on a key (or on an open app) pins it, and the bar at the top switches **Open apps** on or off and sets **at most 2, 3 or 4**. **Done** (or the home button) finishes. Up to 4 pinned items.
  - The numpad has flat calculator keys, like Apple's Calculator.
  - The dock is drawn with WebGL. Without it, a frosted dock is drawn instead.
  - On phones with a Dynamic Island or notch, Drive fills the whole screen: the wallpaper runs under the island and into the corners, and the dock moves to the side without the island.
- **Drive Dark:** Drive at night, with a graphite wallpaper and dark glass.

All themes fill the screen edge to edge; keys and cards stay clear of the island, the corners and the home bar.

CapDeck is always landscape: on a phone held upright the deck is drawn sideways, so tip the phone to the left and it's the right way up, even with rotation lock on.

---

## 2. The laptop side

CapDeck has no window. Its orange icon sits in the system tray; **right-click** (or left-click) it for the menu:

| Menu item | What it does |
|---|---|
| Phone link: … | Shows the address the phone uses (greyed out, for reference) |
| **Customize deck…** | Opens the editor for your pages and keys (see §4) |
| **Pair a phone (QR code)…** | Opens a page with a QR code and the phone setup steps |
| Copy phone link | Copies the link with its pairing key |
| Open deck on this PC | Opens the deck in the laptop's browser (handy for testing) |
| Connect / Disconnect Spotify | Optional, for the queue (see §6) |
| Edit buttons (deck.json) | Opens your button file |
| Open data folder | `%APPDATA%\CapDeck` |
| Game mode: Automatic / Always on / Off | Checkmark = the current choice; the same as the Game mode key (see §1) |
| Connect / Disconnect Claude Code | Adds or removes CapDeck's hooks in Claude Code's settings (see §5) |
| Show Claude panel on phone | Checkmark = the phone shows the Claude card. Untick it if you don't use Claude Code: the music player gets the room. By default it's on only if Claude Code is installed on this PC |
| Show Codex panel on phone | The same for the Codex card. By default it's on only if Codex is installed on this PC (a `.codex` folder in your user folder) |
| Start with Windows | Checkmark = starts when you sign in |
| Exit CapDeck | Stops it |

Notifications from the tray icon tell you when `deck.json` reloads or has a mistake.

**Installed copy:** `%LOCALAPPDATA%\Programs\CapDeck\CapDeck.exe` when installed with `install.ps1`, or wherever you unzipped the release.

---

## 3. Setting up a phone

Tray menu → **Pair a phone (QR code)…**, then pick **iPhone** or **Android** on the pairing page for the right steps.

**iPhone**
1. Scan the code with the camera (same Wi-Fi as the laptop) and open the link in **Safari**.
2. **Share → Add to Home Screen**, then open CapDeck from the new icon so it runs full screen.
3. **Settings → Display & Brightness → Auto-Lock → Never**, and keep it on a charger.
4. Optional: **Settings → Accessibility → Guided Access** to keep the phone locked to CapDeck.
5. Turn the phone sideways (if it stays upright, the deck is drawn sideways anyway).

**Android**
1. Scan the code with the camera or Google Lens (same Wi-Fi as the laptop) and open the link in **Chrome**.
2. **⋮ → Add to Home screen**, then open CapDeck from the new icon.
3. Tap the deck once: it goes full screen and turns sideways. Android ends full screen when you leave the app; the next tap brings it back. That tap never presses a key.
4. Keep it on a charger and turn on **Developer options → Stay awake** so the screen stays on. (To show Developer options: **Settings → About phone**, tap **Build number** 7 times.)
5. Optional: **Settings → Security → App pinning** to keep the phone on CapDeck.

The QR code holds a link by IP address, which every phone can open. If the phone can also find the laptop by name (`yourpc.local`, which iPhones can and most Android phones can't), the page moves to the name link before you add it to the home screen, so it keeps working when the router gives the laptop a new address. On Android the home-screen icon keeps the IP link: if the router gives the laptop a new address, scan the QR code again, or give the laptop a fixed address in the router (DHCP reservation). A PC name with an underscore can't be used on the network, so such PCs always use the IP link.

The link contains a **pairing key**. Without it the page loads but can't control anything. To make a new key (for example if someone else got the link), delete the `"key"` line in `%APPDATA%\CapDeck\settings.json`, restart CapDeck and pair again.

When CapDeck is updated, the phone reloads itself the next time it connects.

---

## 4. Changing the keys

### The easy way: Customize deck

Tray → **Customize deck…** opens the editor in your browser (it only works on the laptop itself).

- **Pages:** the tabs at the top. **+ Page** adds one (a page of keys, or a Numpad). Above the keys: rename the page, move it left or right, or delete it (click twice).
- **Keys:** click a key to change it, or an empty slot to add one. In the side panel choose **What it does** (an app from the list of everything installed, a website, a folder or file, a keyboard shortcut you can **Record**, a media key, lock, display off, Mic, Raise hand, Leave, Type on PC, Game mode, Theme), then the **Label**, the **Icon** and the **Colour**. **Remove key** empties the slot.
- **Icon:** **App** (the app's own icon, for app keys), **Symbol** (a glyph or a short text), or **Image**: choose a picture (PNG, JPG, SVG, ICO or WebP) or drop it on the panel. Then set its **Size**, drag it in the Drive preview to move it, pick a **Background** (white, clear, black or any colour) and **Fit inside** or **Fill the tile**. **Reset size and position** puts it back in the middle. Pictures are shrunk to 256 × 256 and kept in `%APPDATA%\CapDeck\icons`.
- **Live info** keys show a live number: CPU (with a short history line), RAM, battery, disk free space, network speed, or a clock. They turn amber, then red, when a number needs attention, and a tap opens Task Manager or the matching Settings page. The laptop only measures while such a key is on screen.
- **Show this page by itself** (under the page name): tick **During a Teams call**, and/or pick apps from **When an app is in front…** (the list shows apps that are open right now; open the app, come back, and pick it). Only one page can be the call page, and an app belongs to one page.
- **Drag** a key onto another slot to move it there; a key already in it swaps places. To move it to **another page**, hold it over that page's tab, or at the left or right side of the deck, for half a second: the page opens and you drop the key where you want it. Dropping it straight on a tab puts it in that page's first free slot (**Full** means there is none). **Esc** puts it back. A Numpad page can't take keys.
- **Dock** (bottom of the side panel, for the Drive look): what's pinned, with ✕ to take it off; **Pin "…" to the dock** for the selected key; **+ Claude** / **+ Codex** to pin them; **Show apps open on the laptop** and **At most**. Changes made on the phone show up here too.
- Every change saves at once and appears on the phone a second later. **Undo** steps back. The previous file is also kept as `deck.json.bak`.

### By hand: `deck.json`

Tray → **Edit buttons (deck.json)**. Save the file and the phone updates within a second. If there's a mistake, a notification says what's wrong and the old keys keep working. Your previous version is kept as `deck.json.bak` whenever CapDeck itself replaces the file.

### Top-level settings

```jsonc
{
  "theme": "dark",                  // "dark", "light", "drive" or "drive-dark"
  "clickSound": true,               // key clicks and the Claude chime
  "coverLookup": "spotify",         // covers from Spotify when it's connected; "off" = only the app's own picture
  "spotifyClientId": "",            // optional, for the queue (§6)
  "gameProcesses": ["FortniteClient-Win64-Shipping"],
  "dock": { "pinned": ["claude", "codex"], "apps": true, "max": 3 },   // Drive's dock (below)
  "pages": [ { "name": "Main", "buttons": [ ... ] } ]
}
```

**dock** (Drive only): `pinned` lists what sits under the song, in order: `"claude"`, `"codex"` or a whole key (same format as on a page, live tiles excepted), at most 4. `apps` shows the deck's app keys that are open on the laptop below them; `max` is how many (1 to 6, as many as fit). Without `"dock"`, Claude and Codex are pinned and open apps are on.

Up to **6 pages** with **12 keys** each (4 × 3). Fewer keys leave empty slots.

A page can show itself: `"duringCall": true` during a Teams call, `"followApps": ["Code", "chrome"]` when one of those apps (process names, as in Task Manager's Details tab without `.exe`) comes to the front.

### A key

```jsonc
{ "label": "Chrome", "icon": "app", "cap": "dark", "action": { ... } }
```

- **label**: text on the key
- **icon**: `app` (the app's real icon), a glyph name, or a short emoji/text. Glyphs: `folder snip desk pulse calc moon lock gear sound volup voldown play terminal globe keys mic video hand leave pad contrast note phones spk`
- **cap**: key colour: `light` (default), `dark` (light theme only), `orange`, `red`
- **image**: your own picture, set by the editor: `{ "file": "u-….png", "size": 1, "x": 0, "y": 0, "bg": "white", "fill": false }`. `file` is a picture in the icons folder, `size` 0.5 to 2, `x` / `y` move it by a percentage of the tile (-50 to 50), `bg` is `white`, `none`, `black` or a `#rrggbb` colour, `fill` covers the whole tile. It replaces `icon` while it's set.

### Actions

| type | Fields | Example |
|---|---|---|
| `app` | `path` or `aumid` (+ `process`) | `{ "type": "app", "path": "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe" }` |
| `open` | `target` | `{ "type": "open", "target": "shell:Downloads" }`, also URLs, `ms-settings:` pages, exe names |
| `keys` | `keys` | `{ "type": "keys", "keys": "Win+Shift+S" }`. Media keys: `PlayPause`, `NextTrack`, `PrevTrack`, `VolumeUp`, `VolumeDown`, `VolumeMute` |
| `system` | `cmd` | `lock` or `displayOff` |
| `mic` | none | Mute/unmute all microphones |
| `teams` | `cmd` | `hand`, `leave`, `mute`, `camera` (Teams shortcuts, during a call) |
| `type` | none | Keyboard sheet |
| `game` | none | Game mode: automatic / on / off |
| `theme` | none | Opens the theme picker on this phone |
| `stat` | `stat` | Live tile: `cpu`, `ram`, `battery`, `disk`, `net`, `clock` |
| `audioOutput` | optional `devices` | Switch speakers/headphones (not in the default layout) |

**Store apps** (Spotify, Teams…) use `aumid`. To find one, run `Get-StartApps` in PowerShell and copy the AppID.

---

## 5. Claude Code integration

The Claude card shows what [Claude Code](https://claude.com/claude-code) is doing. Claude Code reports to CapDeck through **HTTP hooks** in its settings file, `~/.claude/settings.json` (your user folder → `.claude` → `settings.json`).

**The easy way:** tray icon → **Connect Claude Code**, then start a new Claude Code session. CapDeck adds its hooks to that file and leaves everything else in it as it is. It saves the old file as `settings.json.capdeck-backup` first, and doesn't touch a file that isn't valid JSON. **Disconnect Claude Code** in the same menu removes only CapDeck's hooks. If you change CapDeck's port, click Connect again to update them. Until it's connected, the phone's Claude card shows a reminder.

**By hand,** if you prefer: add this to that file, merging with any `hooks` you already have:

```json
{
  "hooks": {
    "UserPromptSubmit": [{ "hooks": [{ "type": "http", "url": "http://127.0.0.1:8787/claude/hook", "timeout": 2 }] }],
    "PreToolUse":       [{ "hooks": [{ "type": "http", "url": "http://127.0.0.1:8787/claude/hook", "timeout": 2 }] }],
    "PostToolUse":      [{ "hooks": [{ "type": "http", "url": "http://127.0.0.1:8787/claude/hook", "timeout": 2 }] }],
    "PermissionRequest":[{ "hooks": [{ "type": "http", "url": "http://127.0.0.1:8787/claude/hook", "timeout": 2 }] }],
    "Notification":     [{ "matcher": "permission_prompt|elicitation_dialog|agent_needs_input",
                           "hooks": [{ "type": "http", "url": "http://127.0.0.1:8787/claude/hook", "timeout": 2 }] }],
    "Stop":             [{ "hooks": [{ "type": "http", "url": "http://127.0.0.1:8787/claude/hook", "timeout": 2 }] }],
    "StopFailure":      [{ "hooks": [{ "type": "http", "url": "http://127.0.0.1:8787/claude/hook", "timeout": 2 }] }],
    "SessionStart":     [{ "hooks": [{ "type": "http", "url": "http://127.0.0.1:8787/claude/hook", "timeout": 2 }] }],
    "SessionEnd":       [{ "hooks": [{ "type": "http", "url": "http://127.0.0.1:8787/claude/hook", "timeout": 2 }] }]
  },
  "statusLine": {
    "type": "command",
    "command": "curl -s -m 1 -X POST -H \"Content-Type: application/json\" --data-binary @- http://127.0.0.1:8787/claude/status || true"
  }
}
```

- The **hooks** drive Working / Needs you / Done, in the terminal and in the VS Code extension.
- The **status line** is optional. In a terminal it also shows a line like `Opus · myproject · 5h 42% · week 18%` at the bottom of Claude Code. Skip it if you already use your own status line.
- If you changed CapDeck's port in `settings.json`, use that port instead of 8787.

**Usage bars:** the VS Code extension doesn't run a status line, so CapDeck reads your plan usage from Anthropic directly, using the access token Claude Code keeps in `~/.claude/.credentials.json`. It only **reads** that token (never refreshes it, never logs it) and only sends it to `api.anthropic.com`. That endpoint isn't documented by Anthropic; if it changes, the bars stay empty and nothing else is affected.

When CapDeck isn't running, Claude Code may show a small hook error note; it's harmless.

---

## 6. Optional: Spotify connection

With your own free Spotify developer app, the big player shows Spotify's **Up next** (tap a song to play it), **shuffle**, **repeat** and a **Liked Songs heart**, and uses Spotify's exact covers. Spotify only allows the controls for **Premium** accounts; the list works either way.

1. At [developer.spotify.com/dashboard](https://developer.spotify.com/dashboard) create an app. Redirect URI: `http://127.0.0.1:8787/spotify/callback` (it must be `127.0.0.1`, not `localhost`). API: **Web API**.
2. Put its **Client ID** in `deck.json` as `"spotifyClientId": "..."`. No secret is needed.
3. Tray → **Connect Spotify**, approve in the browser.

In the Full art player it also adds **Play on** (move the music to your phone, a speaker or a TV) and the **Music** panel (Search, Liked Songs, Playlists); see §2.

CapDeck asks to read what's playing and the queue, control playback, edit Liked Songs and read your playlists. Connected before 1.6? Choose **Connect Spotify** once more to see your playlists. Playlists Spotify makes for you (Discover Weekly, Daily Mix…) and other people's playlists play, but Spotify doesn't let apps list their songs. Disconnect any time from the tray; the login is kept in `%APPDATA%\CapDeck\spotify.json`.

---

## 7. Updating

- **From a release:** close CapDeck (tray → Exit), replace the files with the new zip's, start it again.
- **From source:** in the project folder run `.\install.ps1` (add `-StartWithWindows` to start at sign-in).

Your keys, settings and Claude hooks aren't touched. The phone reloads itself when it reconnects. Only one CapDeck can run at a time.

---

## 8. Troubleshooting

| Problem | Try this |
|---|---|
| Phone says **Laptop offline** | Is the tray icon there? Same Wi-Fi? Is that Wi-Fi set to **Private** in Windows (Settings → Network & internet → Wi-Fi → your network)? CapDeck is only reachable on private networks. Still blocked: Windows Security → Firewall → Allow an app → CapDeck → tick **Private**. |
| Phone says **Pairing key needed** | Pair again from the tray (QR code). |
| Phone looks outdated | Close CapDeck in the phone's app switcher and reopen it. |
| Android phone can't open the link, or stopped connecting | The laptop probably got a new IP address from the router. Scan the QR code again (the old home-screen icon can be removed). A fixed address for the laptop in the router stops this. |
| Keys don't respond, page is dim | The laptop is unreachable; it reconnects by itself within 10 s once it's back. |
| Wrong or missing cover | With Spotify connected, covers come from Spotify and are saved per song; otherwise it's the player's own picture (a video frame while a music video plays). |
| No cover at all, until the player's window is opened | Game mode is on: `capdeck.log` shows **Game mode on**. If no game is running, a full-screen window was taken for one; set it to **Game: off** (Game mode key or tray). |
| Raise hand / Leave do nothing | They only work during a Teams call, and are sent to the front-most Teams window. Make sure the call window isn't minimised. |
| Claude card shows usage but never **Working** | Claude Code isn't reporting to CapDeck yet: tray icon → **Connect Claude Code**, then start a new Claude Code session. |
| Claude card says **Not linked** | It fills in at the next Claude Code action or within seconds of the phone connecting. If it stays, use tray → **Connect Claude Code**. |
| Codex card stays empty | It fills in when Codex next runs on this laptop (it reads Codex's own logs in `~/.codex/sessions`). Codex on another computer or in the cloud can't be seen. |
| Usage bars say **no data yet** | Claude Code may need to refresh its sign-in (just use Claude once). See the log. |
| `deck.json` mistake | The tray notification names the problem; the previous keys stay active. |
| Anything else | Tray → Open data folder → `capdeck.log` |

---

## 9. Files and privacy

| Where | What |
|---|---|
| `%APPDATA%\CapDeck\deck.json` | Your keys and settings |
| `%APPDATA%\CapDeck\settings.json` | Pairing key and port (8787) |
| `%APPDATA%\CapDeck\icons\`, `spotify-covers\` | Cached app icons and Spotify album covers (at most 400; delete the folder any time) |
| `%APPDATA%\CapDeck\spotify.json` | Spotify login (only if you connect it) |
| `%APPDATA%\CapDeck\capdeck.log` | Log |
| `%LOCALAPPDATA%\Programs\CapDeck\` | The installed program |

What leaves the laptop:
- **api.anthropic.com:** Claude Code's access token, to read your plan usage
- Nothing for Codex: its card comes from the log files Codex writes on the laptop, which CapDeck only reads
- **Spotify Web API:** only if you connect Spotify (the queue, the controls and covers)

Everything else stays between the laptop and the phone on your Wi-Fi, protected by the pairing key. The Claude and pairing pages only answer the laptop itself.

---

## 10. Uninstalling

1. Tray → untick **Start with Windows**, then **Exit CapDeck**.
2. Delete the program folder (`%LOCALAPPDATA%\Programs\CapDeck` if you used `install.ps1`) and, if you don't want your settings, `%APPDATA%\CapDeck`.
3. Before exiting: tray → **Disconnect Claude Code** (or remove the `hooks` entries pointing at `127.0.0.1:8787`, and the CapDeck `statusLine` if you added it, from `~/.claude/settings.json`).
4. Optional: remove the CapDeck rules in Windows Defender Firewall → Inbound Rules.
