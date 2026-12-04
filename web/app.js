/* CapDeck phone client. Plain ES2017 so it runs on iOS 15 Safari without a build step. */
(function () {
  'use strict';

  var GLYPH = {
    play: '<path d="M7 4.5v15l13-7.5z" fill="currentColor" stroke="none"/>',
    pause: '<rect x="6" y="4.5" width="4.2" height="15" rx="1.2" fill="currentColor" stroke="none"/><rect x="13.8" y="4.5" width="4.2" height="15" rx="1.2" fill="currentColor" stroke="none"/>',
    prev: '<path d="M11.5 6.5v11L3 12zM21 6.5v11L12.5 12z" fill="currentColor" stroke="none"/>',
    next: '<path d="M12.5 6.5v11L21 12zM3 6.5v11L11.5 12z" fill="currentColor" stroke="none"/>',
    note: '<path d="M9 18V5l11-2v13"/><circle cx="6.5" cy="18" r="2.5"/><circle cx="17.5" cy="16" r="2.5"/>',
    vlo: '<path d="M11 5L6 9H3v6h3l5 4z" fill="currentColor"/>',
    vhi: '<path d="M11 5L6 9H3v6h3l5 4z" fill="currentColor"/><path d="M15.5 8.5a5 5 0 0 1 0 7M18.5 5.5a9 9 0 0 1 0 13"/>',
    sound: '<path d="M11 5L6 9H3v6h3l5 4z" fill="currentColor"/><path d="M15.5 8.5a5 5 0 0 1 0 7M18.5 5.5a9 9 0 0 1 0 13"/>',
    volup: '<path d="M10 5L5 9H2v6h3l5 4z" fill="currentColor"/><path d="M17 9v6M14 12h6"/>',
    voldown: '<path d="M10 5L5 9H2v6h3l5 4z" fill="currentColor"/><path d="M14 12h6"/>',
    snip: '<path d="M6 2v14a2 2 0 0 0 2 2h14M2 6h14a2 2 0 0 1 2 2v14"/>',
    lock: '<rect x="5" y="11" width="14" height="10" rx="2"/><path d="M8 11V7a4 4 0 0 1 8 0v4"/>',
    moon: '<path d="M20 14.5A8 8 0 1 1 9.5 4a6.5 6.5 0 0 0 10.5 10.5z"/>',
    desk: '<rect x="3" y="4" width="18" height="12" rx="2"/><path d="M8 20h8M12 16v4"/>',
    pulse: '<path d="M3 12h4l3-8 4 16 3-8h4"/>',
    folder: '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
    calc: '<rect x="5" y="3" width="14" height="18" rx="2"/><path d="M8 7h8M8 12h.01M12 12h.01M16 12h.01M8 16h.01M12 16h.01M16 16h.01"/>',
    gear: '<circle cx="12" cy="12" r="3.2"/><path d="M12 2.5v3M12 18.5v3M2.5 12h3M18.5 12h3M5.3 5.3l2.1 2.1M16.6 16.6l2.1 2.1M5.3 18.7l2.1-2.1M16.6 7.4l2.1-2.1"/>',
    globe: '<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3a14 14 0 0 1 0 18M12 3a14 14 0 0 0 0 18"/>',
    terminal: '<rect x="3" y="4" width="18" height="16" rx="2"/><path d="M7 9l3 3-3 3M12 15h5"/>',
    keys: '<rect x="2" y="6" width="20" height="12" rx="2"/><path d="M6 10h.01M10 10h.01M14 10h.01M18 10h.01M7 14h10"/>',
    phones: '<path d="M4 15v-3a8 8 0 0 1 16 0v3"/><rect x="3" y="14" width="4" height="7" rx="1.5"/><rect x="17" y="14" width="4" height="7" rx="1.5"/>',
    spk: '<rect x="5" y="2.5" width="14" height="19" rx="3"/><circle cx="12" cy="14.5" r="3.5"/><path d="M12 7h.01"/>',
    pad: '<rect x="2" y="6" width="20" height="12" rx="6"/><path d="M6 12h4M8 10v4M15 11h.01M18 13h.01"/>',
    contrast: '<circle cx="12" cy="12" r="9"/><path d="M12 3a9 9 0 0 1 0 18z" fill="currentColor"/>',
    mic: '<rect x="9" y="3" width="6" height="11" rx="3"/><path d="M5.5 11a6.5 6.5 0 0 0 13 0M12 17.5V21"/>',
    micoff: '<rect x="9" y="3" width="6" height="11" rx="3"/><path d="M5.5 11a6.5 6.5 0 0 0 13 0M12 17.5V21M4 4l16 16"/>',
    video: '<rect x="3" y="7" width="12" height="10" rx="2"/><path d="M15 11l6-3v8l-6-3z"/>',
    hand: '<path d="M8 13V6.5a1.5 1.5 0 0 1 3 0V11M11 10.5V4.5a1.5 1.5 0 0 1 3 0V11M14 11V6.5a1.5 1.5 0 0 1 3 0V14a6 6 0 0 1-6 6h-.5a6 6 0 0 1-5-2.7L3.6 14a1.5 1.5 0 0 1 2.5-1.6L8 14.5"/>',
    leave: '<path d="M3.5 14.5c4.7-4.7 12.3-4.7 17 0l-2.3 2.3-3.2-1.3v-2.6a9 9 0 0 0-6 0v2.6l-3.2 1.3z" fill="currentColor" stroke="none"/>',
    close: '<path d="M6 6l12 12M18 6L6 18"/>',
    heart: '<path d="M12 20.5s-7.5-4.6-9.3-9.2C1.4 8 3.4 4.5 7 4.5c2 0 3.4 1.1 5 3 1.6-1.9 3-3 5-3 3.6 0 5.6 3.5 4.3 6.8-1.8 4.6-9.3 9.2-9.3 9.2z"/>',
    shuffle: '<path d="M3 7h3c4 0 5 10 9 10h5M17 14l3 3-3 3M3 17h3c1.5 0 2.5-1.4 3.4-3M14 10c.8-1.7 1.8-3 3.5-3H20M17 4l3 3-3 3"/>',
    repeat: '<path d="M4 11V9a3 3 0 0 1 3-3h12M16 3l3 3-3 3M20 13v2a3 3 0 0 1-3 3H5M8 21l-3-3 3-3"/>',
    queue: '<path d="M4 6h12M4 12h12M4 18h8M18 15v6l4-3z"/>',
    back: '<path d="M15 4.5L7.5 12l7.5 7.5" stroke-width="2.8"/>',
    list: '<path d="M9.5 6h11M9.5 12h11M9.5 18h11"/><circle cx="4.5" cy="6" r="1.3" fill="currentColor" stroke="none"/><circle cx="4.5" cy="12" r="1.3" fill="currentColor" stroke="none"/><circle cx="4.5" cy="18" r="1.3" fill="currentColor" stroke="none"/>',
    star: '<path d="M12 3.2l2.6 5.5 6 .8-4.4 4.1 1.1 5.9L12 16.6l-5.3 2.9 1.1-5.9-4.4-4.1 6-.8z" stroke-width="1.6"/>',
    // Drive's transport keys: filled shapes with soft corners drawn into them, like Apple's symbols.
    rplay: '<path d="M7.5 5.2c0-1.1 1.2-1.8 2.2-1.2l10.6 6.8c.9.6.9 1.9 0 2.4L9.7 20c-1 .6-2.2-.1-2.2-1.2z" fill="currentColor" stroke="none"/>',
    rpause: '<path d="M5.2 5.4c0-.9.7-1.6 1.6-1.6h1.8c.9 0 1.6.7 1.6 1.6v13.2c0 .9-.7 1.6-1.6 1.6H6.8c-.9 0-1.6-.7-1.6-1.6zM13.8 5.4c0-.9.7-1.6 1.6-1.6h1.8c.9 0 1.6.7 1.6 1.6v13.2c0 .9-.7 1.6-1.6 1.6h-1.8c-.9 0-1.6-.7-1.6-1.6z" fill="currentColor" stroke="none"/>',
    rprev: '<path d="M21.2 7.2c0-1-1.1-1.6-1.9-1l-6.6 4.8c-.7.5-.7 1.5 0 2l6.6 4.8c.8.6 1.9 0 1.9-1zM11.8 7.2c0-1-1.1-1.6-1.9-1L3.3 11c-.7.5-.7 1.5 0 2l6.6 4.8c.8.6 1.9 0 1.9-1z" fill="currentColor" stroke="none"/>',
    rnext: '<path d="M2.8 7.2c0-1 1.1-1.6 1.9-1l6.6 4.8c.7.5.7 1.5 0 2l-6.6 4.8c-.8.6-1.9 0-1.9-1zM12.2 7.2c0-1 1.1-1.6 1.9-1l6.6 4.8c.7.5.7 1.5 0 2l-6.6 4.8c-.8.6-1.9 0-1.9-1z" fill="currentColor" stroke="none"/>'
  };

  function ic(name) {
    var p = GLYPH[name];
    return p ? '<svg viewBox="0 0 24 24" class="ic" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">' + p + '</svg>' : '';
  }
  // Play, pause, back and skip: Drive draws its own rounded ones.
  function tic(name) { return ic(drive() ? 'r' + name : name); }
  function esc(s) {
    return String(s).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; });
  }
  function $(id) { return document.getElementById(id); }
  function all(sel) { return Array.prototype.slice.call(stage.querySelectorAll(sel)); }
  function closest(el, sel) { return el && el.closest ? el.closest(sel) : null; }
  function store(k, v) { try { if (v === undefined) return localStorage.getItem(k); localStorage.setItem(k, v); } catch (e) { } return null; }
  function fmt(ms) { var s = Math.max(0, Math.floor(ms / 1000)); return Math.floor(s / 60) + ':' + ('0' + (s % 60)).slice(-2); }

  // This page's own version, stamped on the script URL by the laptop.
  var PAGE = (function () { var m = /[?&]v=([^&]+)/.exec((document.currentScript || {}).src || ''); return m ? m[1] : ''; })();

  // The pairing key comes from the link in the tray menu. Keep it so a bare URL still works later.
  var key = new URLSearchParams(location.search).get('k') || '';
  if (key) store('pd.key', key); else key = store('pd.key') || '';

  var S = { pages: [], page: +(store('pd.page') || 0), running: {}, conn: 'connecting', host: '', msg: null, clickSound: true, denied: false,
    theme: store('pd.theme') || 'light', claude: store('pd.claude') !== 'off', bat: null, charging: false };

  // Theme: "light" (grey aluminium), "dark" (black case, keys shading darker row by row), "drive" (glass dock,
  // round icons, the player coloured by the album art) or "drive-dark" (the same at night: dark wallpaper and glass).
  // deck.json sets it; the theme picker overrides it on this phone. Applied before the first render, so there's no
  // flash. Drive has its own layout, so switching to or from it redraws; between Drive and Drive Dark only colours change.
  var THEMES = ['light', 'dark', 'drive', 'drive-dark'];
  function isDrive(t) { return t === 'drive' || t === 'drive-dark'; }
  function applyTheme(t) {
    var was = S.theme;
    S.theme = THEMES.indexOf(t) >= 0 ? t : 'light';
    document.documentElement.className = S.theme === 'light' ? '' : S.theme === 'drive-dark' ? 'drive ddark' : S.theme;
    store('pd.theme', S.theme);
    if (!ui.firstChild) return; // the first call, before anything is drawn (or the glass is set up)
    if (isDrive(was) !== drive()) render();
    else if (drive()) glassDraw();
  }
  function drive() { return isDrive(S.theme); }
  var M = { has: false, app: '', icon: '', theme: '', title: '', artist: '', album: '', playing: false, pos: 0, dur: 0, at: 0, art: null, canPrev: false, canNext: false };
  var V = { v: 0.5, target: '', known: false, dragging: null };
  var C = { known: false, inCall: false, muted: false };
  var GM = { active: false, mode: 'auto' };
  var LS = {}, cpuHist = [], viewSent = null; // live tiles: latest numbers from the laptop, CPU history for the sparkline
  var Q = { open: false, loaded: false, spotify: false, configured: false, connected: false, items: [] };
  var stage = $('stage'), ui = $('ui'), ov = $('ov'), txt = $('txt'), xp = $('xp'), tp = $('tp');
  applyTheme(store('pd.themeOverride') || S.theme);
  var ws = null, retry = 0, retryTimer = 0, msgTimer = 0, ticker = 0, scale = 1;
  var BACKOFF = [500, 1000, 2000, 4000, 8000, 10000];

  // ---------- connection ----------
  function connect() {
    clearTimeout(retryTimer);
    if (!key) { S.conn = 'nokey'; renderStatus(); return; }
    if (ws) { var old = ws; ws = null; try { old.close(); } catch (e) { } }
    if (S.conn !== 'open') { S.conn = 'connecting'; renderStatus(); }
    var sock = new WebSocket((location.protocol === 'https:' ? 'wss://' : 'ws://') + location.host + '/ws?k=' + encodeURIComponent(key));
    ws = sock;
    sock.onopen = function () {
      if (ws !== sock) return;
      retry = 0; S.conn = 'open'; viewSent = null; R.offSince = 0;
      setTimeout(restCheck, 0);
      send({ t: 'hi', text: PAGE || 'unversioned' });
      renderStatus(); renderGrid();
    };
    sock.onmessage = function (e) { if (ws !== sock) return; var m; try { m = JSON.parse(e.data); } catch (x) { return; } onMessage(m); };
    sock.onclose = function () {
      if (ws !== sock) return;
      ws = null;
      if (S.denied) { S.conn = 'denied'; renderStatus(); return; }
      S.conn = 'offline'; renderStatus(); renderGrid();
      if (!R.offSince) { R.offSince = Date.now(); setTimeout(restCheck, 31000); }
      retryTimer = setTimeout(connect, BACKOFF[Math.min(retry++, BACKOFF.length - 1)]);
    };
  }

  // The QR code opens the IP link, which every phone can use. If this phone can also find the laptop by name
  // (iPhones can, most Android phones can't), move to the name link: it keeps working when the router hands
  // the laptop a new IP. Only in the browser: in a home-screen app a different address would open in Safari.
  var nameTried = false;
  function tryName(name) {
    if (nameTried || !name || !key) return;
    nameTried = true;
    if (!/^\d+\.\d+\.\d+\.\d+$/.test(location.hostname)) return; // already on a name
    if (navigator.standalone || (window.matchMedia && matchMedia('(display-mode: standalone)').matches)) return;
    var port = location.port ? ':' + location.port : '';
    var img = new Image(), done = false;
    var timer = setTimeout(function () { done = true; img.src = ''; }, 2000);
    img.onload = function () {
      if (done) return;
      done = true; clearTimeout(timer);
      location.replace('http://' + name + port + '/?k=' + encodeURIComponent(key));
    };
    img.onerror = function () { done = true; clearTimeout(timer); };
    img.src = 'http://' + name + port + '/favicon.png?n=' + Date.now();
  }

  function onMessage(m) {
    if (m.t === 'hello') {
      // CapDeck on the laptop is newer than this page: load the new one.
      if (PAGE && m.web && m.web !== PAGE) { location.reload(); return; }
      S.pages = m.pages || [];
      S.host = m.host || '';
      tryName(m.name);
      S.clickSound = m.clickSound !== false;
      var claude = m.claude !== false, claudeChanged = claude !== S.claude;
      S.claude = claude; store('pd.claude', claude ? 'on' : 'off');
      S.dock = m.dock || null;
      var themeBefore = S.theme;
      applyTheme(store('pd.themeOverride') || m.theme);
      if (S.page >= S.pages.length) S.page = 0;
      // The Claude switch changes the layout; a theme change into or out of Drive has already redrawn everything.
      if (claudeChanged && isDrive(themeBefore) === drive()) render();
      noteOpenApps();
      renderStatus(); renderTabs(); renderGrid(); renderDockApps(); renderDockEdit();
    } else if (m.t === 'running') {
      S.running = {};
      (m.ids || []).forEach(function (id) { S.running[id] = 1; });
      noteOpenApps();
      renderGrid(); renderDockApps();
    } else if (m.t === 'media') {
      onMedia(m);
      if (R.on) { restCheck(); renderRest(); }
    } else if (m.t === 'vol') {
      V.target = m.target || ''; V.known = true;
      if (!V.dragging) V.v = m.v;
      updateFaders();
    } else if (m.t === 'call') {
      var wasInCall = C.inCall;
      C.known = !!m.micKnown; C.inCall = !!m.inCall; C.muted = !!m.muted;
      if (wasInCall !== C.inCall) onCallChange();
      renderGrid(); renderStatus(); renderDockApps();
    } else if (m.t === 'game') {
      GM.active = !!m.active; GM.mode = m.mode || 'auto';
      renderGrid(); renderStatus(); renderDockApps();
    } else if (m.t === 'claude') {
      onClaude(m);
      if (R.on) { restCheck(); renderRest(); }
    } else if (m.t === 'queue') {
      Q.loaded = true; Q.spotify = !!m.spotify; Q.configured = !!m.configured; Q.connected = !!m.connected; Q.items = m.items || [];
      Q.control = !!m.control; Q.shuffle = !!m.shuffle; Q.repeat = m.repeat || 'off'; Q.liked = !!m.liked; Q.jumping = -1;
      renderQueue(); renderSpControls();
    } else if (m.t === 'pc') {
      R.pc = m.state || 'on';
      S.bat = m.bat != null ? m.bat : null; S.charging = !!m.charging;
      dockStatus();
      if (R.pc !== 'on') R.dismissed = '';
      restCheck();
    } else if (m.t === 'focus') {
      onFocus(m.app || '');
    } else if (m.t === 'stats') {
      LS = m;
      if (m.cpu != null) { cpuHist.push(m.cpu); if (cpuHist.length > 24) cpuHist.shift(); }
      patchTiles();
    } else if (m.t === 'toast') {
      toast(m.text);
    } else if (m.t === 'denied') {
      S.denied = true;
    }
  }

  function onMedia(m) {
    var oldTrack = M.title + '|' + M.artist;
    var before = [M.has, M.app, M.icon, M.theme, M.title, M.artist, M.album, M.playing, M.art, M.canPrev, M.canNext, M.dur > 0].join('|');
    M.has = !!m.has;
    M.app = m.app || ''; M.icon = m.icon || ''; M.theme = m.theme || ''; M.title = m.title || ''; M.artist = m.artist || ''; M.album = m.album || '';
    M.playing = !!m.playing; M.pos = m.pos || 0; M.dur = m.dur || 0; M.at = Date.now();
    M.art = m.art || null; M.canPrev = !!m.canPrev; M.canNext = !!m.canNext;
    var after = [M.has, M.app, M.icon, M.theme, M.title, M.artist, M.album, M.playing, M.art, M.canPrev, M.canNext, M.dur > 0].join('|');
    if (before !== after) { renderMusic(); if (Q.open) renderExpanded(); }
    else updateProgress();
    if ((Q.open || dashShown()) && oldTrack !== M.title + '|' + M.artist) send({ t: 'queue' });
    syncTicker();
  }

  function send(obj) {
    if (ws && ws.readyState === 1) { ws.send(JSON.stringify(obj)); return true; }
    return false;
  }

  // ---------- rendering ----------
  function render() {
    if (Q.open) closeExpanded(true);
    ui.style.background = '';
    if (drive()) renderDrive();
    else {
      ui.className = S.claude ? '' : 'nocl';
      ui.innerHTML =
        '<div class="side"><section class="mus" id="mus"></section>' + (S.claude ? '<section class="cl" id="cl"></section>' : '') + '</div>' +
        '<div class="rt"><div class="trow"><div class="isl" id="isl"></div><nav class="tabs" id="tabs"></nav></div><div class="gridwrap"><div class="grid" id="grid"></div></div></div>';
    }
    renderMusic(); renderClaude(); renderStatus(); renderTabs(); renderGrid();
    if (drive()) { renderDockEdit(); renderDockApps(); renderDash(); glassDraw(); }
    else DK.edit = false;
  }

  // ---------- Drive theme: glass dock on the left, then the buttons (home) or the widgets (dashboard) ----------
  var D = { view: store('pd.dview') === 'dash' ? 'dash' : 'home', vol: false, xa: '', dot: null };
  // Animations are skipped when the phone asks for less motion (Settings > Accessibility > Motion).
  function motion() { return !(window.matchMedia && matchMedia('(prefers-reduced-motion: reduce)').matches); }
  function dashShown() { return drive() && D.view === 'dash' && !Q.open; }

  function renderDrive() {
    ui.className = 'drv' + (S.claude ? '' : ' nocl') + (GLS.failed ? ' noglass' : '');
    ui.innerHTML =
      '<nav class="dock" id="dock" aria-label="Dock">' +
      '<div class="dst"><b id="dtime"></b><span class="ddt" id="ddt"></span><span class="dal" id="dal" role="status"></span></div>' +
      '<div class="dapps" id="dapps"></div>' +
      '<i class="dsp"></i><button class="dhm" id="dhm" data-dv="1"></button></nav>' +
      '<div class="dmain"><div class="isl" id="isl"></div><div class="dedb" id="dedb" hidden></div>' +
      '<section class="dview dh" id="dhome"><div class="gridwrap"><div class="grid" id="grid"></div></div><nav class="tabs dots" id="tabs" aria-label="Pages"></nav></section>' +
      '<section class="dview dd" id="ddash"><section class="mus" id="mus"></section><div class="dcol">' +
      (S.claude ? '<section class="cl" id="cl"></section>' : '') + '<section class="dq" id="dq"></section></div></section></div>';
    ui.insertBefore(glassCanvas(), ui.firstChild);
    setView(D.view, true);
  }

  // Home (the buttons) or dashboard (song, Claude, up next), switched with the button at the bottom of the dock.
  // Switching, the icons sink back and fade while the widgets rise in one after another (and the other way round).
  function setView(v, quiet) {
    var was = D.view;
    D.view = v; store('pd.dview', v);
    var home = $('dhome'), dash = $('ddash'), b = $('dhm');
    if (!home) return;
    var inn = v === 'home' ? home : dash, out = v === 'home' ? dash : home;
    home.classList.remove('vin', 'vout'); dash.classList.remove('vin', 'vout');
    clearTimeout(D.vt);
    inn.hidden = false;
    if (!quiet && was !== v && motion() && !Q.open) {
      void inn.offsetWidth;
      out.classList.add('vout'); inn.classList.add('vin');
      D.vt = setTimeout(function () {
        home.hidden = D.view !== 'home'; dash.hidden = D.view !== 'dash';
        home.classList.remove('vin', 'vout'); dash.classList.remove('vin', 'vout');
      }, 760);
    } else out.hidden = true;
    b.setAttribute('aria-label', v === 'home' ? 'Dashboard' : 'Buttons');
    b.innerHTML = v === 'home'
      ? '<svg viewBox="0 0 24 24" class="ic" fill="none" stroke="currentColor" stroke-width="2.1" aria-hidden="true"><rect x="4" y="4" width="16" height="16" rx="4.6"/></svg>'
      : '<svg viewBox="0 0 24 24" class="ic" fill="currentColor" aria-hidden="true"><rect x="3" y="3" width="8" height="8" rx="2.6"/><rect x="13" y="3" width="8" height="8" rx="2.6"/><rect x="3" y="13" width="8" height="8" rx="2.6"/><rect x="13" y="13" width="8" height="8" rx="2.6"/></svg>';
    if (v === 'dash' && !quiet) send({ t: 'queue' });
    if (v === 'dash') { renderDash(); marqueeLoop($('mus')); }
    syncView(S.pages[S.page] ? S.pages[S.page].buttons || [] : []);
  }

  // The dock's top corner: the time and the date, and a word only when something needs a look: the laptop is
  // offline, or its battery is low.
  function dockStatus() {
    var t = $('dtime'), dt = $('ddt'), al = $('dal');
    if (!t) return;
    var d = new Date();
    t.textContent = d.getHours() + ':' + two(d.getMinutes());
    dt.textContent = DAYS[d.getDay()] + ' ' + d.getDate();
    var low = S.conn === 'open' && S.bat != null && S.bat <= 20 && !S.charging;
    var off = S.conn === 'offline' || S.conn === 'denied';
    al.className = 'dal' + (off || low ? ' on' : '');
    al.innerHTML = off ? 'Offline'
      : low ? '<svg viewBox="0 0 25 12" aria-hidden="true"><rect x=".6" y=".6" width="21" height="10.8" rx="3.4" fill="none" stroke="currentColor" stroke-opacity=".5"/>' +
        '<rect x="2.2" y="2.2" width="' + Math.max(1.5, 16.6 * S.bat / 100).toFixed(1) + '" height="7.6" rx="1.9" fill="currentColor"/><rect x="22.6" y="3.8" width="1.8" height="4.4" rx=".9" fill="currentColor" fill-opacity=".5"/></svg>' + S.bat + '%'
      : '';
    al.setAttribute('aria-label', off ? 'Laptop offline' : low ? 'Laptop battery low, ' + S.bat + ' percent' : '');
    var q = $('dq');
    if (q && q.classList.contains('dpc')) renderDashQueue(); // the laptop card shows the link and battery
  }

  // ---------- the dock: now playing, what's pinned (Claude to start with), then apps open on the laptop ----------
  // Hold the dock to change it: − takes a pinned item off, + on a key (or an open app) pins it, Done finishes.
  var DK = { edit: false, hold: null, seen: {}, batch: 0 };
  function dockCfg() {
    if (!S.dock) S.dock = { pinned: ['claude'], apps: true, max: 3 };
    if (!S.dock.pinned) S.dock.pinned = [];
    return S.dock;
  }
  // The same app can sit on two keys (and in the dock): it shows once.
  function appKey(b) { return b.proc || b.img || b.label; }
  function deckKeys() {
    var out = [];
    S.pages.forEach(function (p) { (p.buttons || []).forEach(function (b) { if (b) out.push(b); }); });
    return out;
  }
  // When each app was first seen open, so the newest comes first. Apps found together keep the deck's order.
  function noteOpenApps() {
    var now = {}, batch = ++DK.batch;
    deckKeys().concat(dockCfg().pinned.filter(function (p) { return p && p.id; })).forEach(function (b) {
      if (!b.app || !S.running[b.id]) return;
      var k = appKey(b);
      now[k] = 1;
      if (!DK.seen[k]) DK.seen[k] = batch;
    });
    Object.keys(DK.seen).forEach(function (k) { if (!now[k]) delete DK.seen[k]; });
  }
  function openApps() {
    var cfg = dockCfg();
    if (cfg.apps === false) return [];
    var skip = {}, list = [], n = 0;
    cfg.pinned.forEach(function (p) { if (p && p.app) skip[appKey(p)] = 1; });
    deckKeys().forEach(function (b) {
      if (!b.app || !S.running[b.id]) return;
      var k = appKey(b);
      if (skip[k]) return;
      skip[k] = 1;
      list.push({ b: b, at: DK.seen[k] || 0, n: n++ });
    });
    list.sort(function (a, c) { return c.at - a.at || a.n - c.n; });
    return list.slice(0, cfg.max || 3).map(function (x) { return x.b; });
  }
  // A key already in the dock (pinned keys are copies, so they're matched by what they show).
  function pinnedAs(b) {
    var hit = null;
    dockCfg().pinned.forEach(function (p) {
      if (p && p.id && p.label === b.label && p.img === b.img && p.icon === b.icon && p.kind === b.kind) hit = p.id;
    });
    return hit;
  }
  function dockItem(b, pinned) {
    var f = keyFace(b), run = pinned ? b.app && S.running[b.id] : true;
    return '<button class="dap dki' + (pinned ? ' dpin' : ' dopen') + '" data-dk="' + esc(b.id) + '"' + (b.kind ? ' data-kind="' + esc(b.kind) + '"' : '') +
      ' aria-label="' + esc(b.label) + (pinned ? '' : ', open on the laptop') + '">' +
      '<span class="dic g-' + f.tint + '">' + f.inner + '</span>' + (run ? '<i class="drun"></i>' : '') +
      (DK.edit ? (pinned ? '<i class="dbx" data-unpin="' + esc(b.id) + '" aria-label="Remove ' + esc(b.label) + ' from the dock">−</i>'
        : '<i class="dbx add" aria-label="Pin ' + esc(b.label) + '">+</i>') : '') + '</button>';
  }
  function renderDockApps() {
    var el = $('dapps');
    if (!el) return;
    var cfg = dockCfg(), claude = false, h = '';
    cfg.pinned.forEach(function (p) {
      if (p === 'claude') {
        if (!S.claude) return;
        claude = true;
        h += '<button class="dap dcl" id="dcl" data-dk="claude" aria-label="Claude"></button>';
      } else if (p && p.id) h += dockItem(p, true);
    });
    if (DK.edit && S.claude && !claude) h += '<button class="dap dcl dadd" data-pinc="1" aria-label="Add Claude to the dock">' + spark('idle') + '<i class="dbx add">+</i></button>';
    var apps = openApps();
    if (apps.length) h += '<i class="ddiv" aria-hidden="true"></i>' + apps.map(function (b) { return dockItem(b, false); }).join('');
    // Now playing stays as it is (a new cover image would flash while it loads); the rest is redrawn.
    var np = $('dnp');
    if (!np) { el.innerHTML = '<button class="dap dnp" id="dnp" data-dk="np" aria-label="Now playing"></button>'; np = $('dnp'); }
    while (np.nextSibling) el.removeChild(np.nextSibling);
    np.insertAdjacentHTML('afterend', h);
    // Open apps that don't fit above the home button stay out. On short screens (iPhone 6s, SE) the dock first
    // tightens its spacing, so one more fits.
    var dock = $('dock'), dr = dock.getBoundingClientRect();
    el.classList.remove('tight');
    if (dr.height) {
      var limit = dr.bottom - (9 + 44 + 6) * scale, items = el.querySelectorAll('.dopen');
      if (el.lastElementChild.getBoundingClientRect().bottom > limit) el.classList.add('tight');
      for (var i = items.length - 1; i >= 0 && el.lastElementChild.getBoundingClientRect().bottom > limit; i--) el.removeChild(items[i]);
      if (el.lastElementChild && el.lastElementChild.className === 'ddiv') el.removeChild(el.lastElementChild);
    }
    renderDock();
  }

  function renderDock() {
    dockStatus();
    var np = $('dnp');
    if (np) {
      var art = M.has && M.art ? M.art : '';
      // Only when the cover changes: a new <img> would flash while it loads.
      if (np.getAttribute('data-a') !== art || !np.firstChild) {
        np.innerHTML = art ? '<img src="' + esc(art) + '" alt="">' : ic('note');
        np.setAttribute('data-a', art);
      }
      np.className = 'dap dnp' + (art ? ' img' : '') + (M.has && M.playing ? ' on' : '');
    }
    var c = $('dcl');
    if (c && !c.classList.contains('dadd')) {
      var st = CL.linked ? CL.state : 'idle';
      if (c.getAttribute('data-st') !== st + DK.edit) {
        c.setAttribute('data-st', st + DK.edit);
        c.innerHTML = spark(st) + (DK.edit ? '<i class="dbx" data-unpin="claude" aria-label="Remove Claude from the dock">−</i>' : '');
      }
      c.setAttribute('aria-label', 'Claude: ' + ({ working: 'working', waiting: 'needs you', done: 'done' }[st] || 'resting'));
    }
  }

  function dockEdit(on) {
    if (on && !drive()) return;
    DK.edit = !!on;
    if (on) {
      if (Q.open) closeExpanded();
      if (D.view !== 'home') setView('home');
    }
    ui.classList.toggle('dedit', DK.edit);
    renderDockEdit(); renderDockApps(); renderGrid();
  }
  function renderDockEdit() {
    var b = $('dedb');
    if (!b) return;
    ui.classList.toggle('dedit', DK.edit);
    b.hidden = !DK.edit;
    if (!DK.edit) { b.innerHTML = ''; return; }
    var cfg = dockCfg(), apps = cfg.apps !== false, max = cfg.max || 3;
    b.innerHTML = '<span class="dedt">Tap + to pin a key</span>' +
      '<button class="dtg' + (apps ? ' on' : '') + '" data-dka="1" role="switch" aria-checked="' + apps + '"><span>Open apps</span><i></i></button>' +
      '<span class="dseg' + (apps ? '' : ' off') + '" role="group" aria-label="At most this many open apps">' +
      [2, 3, 4].map(function (n) { return '<button data-dkm="' + n + '"' + (n === max ? ' class="on" aria-pressed="true"' : '') + '>' + n + '</button>'; }).join('') + '</span>' +
      '<button class="ddone" data-dkd="1">Done</button>';
  }
  // Changes go to the laptop, which saves them in deck.json and sends the dock back; until then the phone shows
  // the change itself.
  function dockSend(cmd, id) {
    var cfg = dockCfg(), o = { t: 'dock', cmd: cmd };
    if (id) o.id = id;
    if (cmd === 'apps') { o.on = cfg.apps !== false; o.v = cfg.max || 3; }
    if (!send(o)) { toast('Laptop offline'); return false; }
    click();
    return true;
  }
  function dockPin(b) {
    var cfg = dockCfg(), at = pinnedAs(b);
    if (at) { dockUnpin(at); return; }
    if (cfg.pinned.length >= 4) { toast('The dock is full'); return; }
    if (!dockSend('pin', b.id)) return;
    var copy = {};
    for (var k in b) copy[k] = b[k];
    copy.id = 'd' + cfg.pinned.length;
    cfg.pinned.push(copy);
    renderDockApps(); renderGrid();
  }
  function dockUnpin(id) {
    if (!dockSend('unpin', id)) return;
    var cfg = dockCfg();
    cfg.pinned = cfg.pinned.filter(function (p) { return id === 'claude' ? p !== 'claude' : !(p && p.id === id); });
    renderDockApps(); renderGrid();
  }
  function findKey(id) {
    var hit = null;
    deckKeys().forEach(function (b) { if (b.id === id) hit = b; });
    return hit;
  }

  // Taps on the dock act when the finger lifts; holding it (half a second) starts editing.
  function dockDown(e) {
    clearTimeout(DK.hold && DK.hold.t);
    var h = { id: e.pointerId, x: e.clientX, y: e.clientY, el: e.target, fired: false };
    h.t = setTimeout(function () {
      if (DK.hold !== h) return;
      h.fired = true;
      if (!DK.edit && S.pages.length) { click(); dockEdit(true); }
    }, 500);
    DK.hold = h;
  }
  function dockTap(target) {
    if (closest(target, '[data-dv]')) {
      click();
      if (DK.edit) { dockEdit(false); return; } // the home button also finishes editing
      var to = D.view === 'home' ? 'dash' : 'home';
      // From the big player: switch behind it first (it covers the screen), so the cover flies back to where it
      // lands on the new view: the song card on the dashboard, the dock's thumbnail on home.
      if (Q.open) { setView(to, true); closeExpanded(); } else setView(to);
      return;
    }
    if (DK.edit) {
      var un = closest(target, '[data-unpin]');
      if (un) { dockUnpin(un.getAttribute('data-unpin')); return; }
      if (closest(target, '[data-pinc]')) {
        if (dockCfg().pinned.length >= 4) { toast('The dock is full'); return; }
        if (dockSend('pin', 'claude')) { dockCfg().pinned.unshift('claude'); renderDockApps(); }
        return;
      }
      var op = closest(target, '.dopen');
      if (op) { var k = findKey(op.getAttribute('data-dk')); if (k) dockPin(k); }
      return;
    }
    var it = closest(target, '[data-dk]');
    if (!it) return;
    var id = it.getAttribute('data-dk'), kind = it.getAttribute('data-kind');
    click();
    if (id === 'np') { if (M.has) openExpanded(); return; }
    if (id === 'claude') { if (Q.open) closeExpanded(); setView('dash'); return; }
    if (kind === 'type') { if (S.conn === 'open') openSheet(); else toast('Laptop offline'); return; }
    if (kind === 'theme') { openPicker(); return; }
    if (!send({ t: 'press', id: id })) toast('Laptop offline');
  }

  // Dashboard widgets. The song card takes the album art's colours, like the big player.
  function renderDash() {
    if (!drive()) return;
    var el = $('mus');
    if (el && !(M.has && M.art)) el.style.background = 'linear-gradient(160deg,#2a2a2f,#151518 70%)';
    else if (el) artColors(M.art, function (c) { el.style.background = 'radial-gradient(85% 70% at 10% 0%,' + c[0] + ',transparent 75%),radial-gradient(80% 70% at 100% 100%,' + c[1] + ',transparent 75%),radial-gradient(60% 60% at 100% 0%,' + c[2] + ',transparent 75%),#151518'; });
    renderDashQueue();
  }

  // Up next on the dashboard, or, without Spotify's queue, the laptop at a glance.
  function renderDashQueue() {
    var el = $('dq');
    if (!el) return;
    var n = S.claude ? 2 : 5;
    if (Q.loaded && Q.connected && Q.items.length && M.has) {
      el.className = 'dq';
      el.innerHTML = '<h3>Up next<span>' + esc(M.app || '') + '</span></h3>' + Q.items.slice(0, n).map(function (q, i) {
        return '<div class="qi' + (Q.control ? ' tap' : '') + (Q.jumping === i ? ' hit' : '') + '" data-q="' + i + '">' +
          (q.art ? '<img src="' + esc(q.art) + '" alt="">' : '<i class="qph"></i>') +
          '<div><b>' + esc(q.title) + '</b><span>' + esc(q.artist) + '</span></div><em>' + (q.dur ? fmt(q.dur) : '') + '</em></div>';
      }).join('');
      return;
    }
    var d = new Date();
    el.className = 'dq dpc';
    el.innerHTML = '<h3>' + esc(S.host || 'Laptop') + '<span>' + (S.conn === 'open' ? (R.pc === 'on' ? 'Connected' : R.pc === 'locked' ? 'Locked' : 'Asleep') : 'Offline') + '</span></h3>' +
      '<div class="dpt">' + d.getHours() + ':' + two(d.getMinutes()) + '</div><div class="dpd">' + DAYS_LONG[d.getDay()] + ', ' + d.getDate() + ' ' + MONTHS_LONG[d.getMonth()] + '</div>' +
      (S.bat != null ? '<div class="dpb"><span class="lb"><i style="width:' + S.bat + '%"></i></span><span>' + S.bat + '%' + (S.charging ? ' · charging' : '') + '</span></div>' : '');
  }

  // ---------- Drive: the liquid glass dock ----------
  // One full-screen WebGL canvas behind everything. It paints the wallpaper (or, behind the big player, the album art's
  // colours) and the dock as a piece of glass on top: frosted, bending what's behind it near the rim like a lens,
  // with a little colour fringing and a bright edge where the light hits. It's drawn once per change (layout, view,
  // cover), never per frame, so it costs nothing while the deck sits there. No WebGL: CSS draws a frosted dock instead.
  var GLS = { cv: null, ctx: null, failed: false, raf: 0, mode: 0, anim: 0 };
  var GLASS_FS = [
    'precision highp float;',
    'uniform vec2 uRes;uniform vec4 uDock;uniform float uRad;uniform float uS;uniform float uMode;uniform float uDark;',
    'uniform vec3 uC0;uniform vec3 uC1;uniform vec3 uC2;',
    // The wallpaper: soft cream folds, like draped paper, cooler and darker towards the bottom right.
    'vec3 wall(vec2 uv){',
    '  float w1=sin((uv.x*2.2-uv.y*1.1)*3.2+1.2*sin(uv.y*2.5+uv.x*1.3));',
    '  float w2=sin((uv.x*1.4+uv.y*1.8)*2.6+0.8*sin(uv.x*3.1));',
    '  float f=0.5+0.35*w1+0.2*w2;',
    '  vec3 c=mix(vec3(0.42,0.41,0.47),vec3(0.78,0.73,0.68),smoothstep(0.0,0.6,f));',
    '  c=mix(c,vec3(0.97,0.93,0.87),smoothstep(0.5,1.05,f));',
    '  c+=pow(1.0-abs(w1),6.0)*0.07;',
    '  c*=0.92+0.16*(1.0-uv.y*0.6-uv.x*0.3);',
    '  return mix(c,vec3(0.55,0.6,0.72),0.28*smoothstep(0.55,1.25,uv.x*0.6+uv.y*0.8));}',
    // Drive Dark: the same folds at night, graphite with a cool blue in the shadows and a faint warm light top left.
    'vec3 night(vec2 uv){',
    '  float w1=sin((uv.x*2.2-uv.y*1.1)*3.2+1.2*sin(uv.y*2.5+uv.x*1.3));',
    '  float w2=sin((uv.x*1.4+uv.y*1.8)*2.6+0.8*sin(uv.x*3.1));',
    '  float f=0.5+0.35*w1+0.2*w2;',
    '  vec3 c=mix(vec3(0.035,0.038,0.055),vec3(0.13,0.13,0.16),smoothstep(0.0,0.6,f));',
    '  c=mix(c,vec3(0.27,0.255,0.27),smoothstep(0.55,1.05,f));',
    '  c+=pow(1.0-abs(w1),6.0)*0.035;',
    '  c*=0.85+0.3*(1.0-uv.y*0.6-uv.x*0.3);',
    '  return mix(c,vec3(0.07,0.1,0.19),0.45*smoothstep(0.55,1.25,uv.x*0.6+uv.y*0.8));}',
    // Behind the player: the cover's three colours as soft glows on near-black, like the keycap player's glow.
    'float blob(vec2 uv,vec2 c,vec2 r){return smoothstep(1.0,0.0,length((uv-c)/r));}',
    'vec3 art(vec2 uv){',
    '  vec3 c=vec3(0.043,0.043,0.047);',
    '  c=mix(c,uC0,0.92*blob(uv,vec2(0.08,0.0),vec2(0.75,0.95)));',
    '  c=mix(c,uC1,0.85*blob(uv,vec2(0.38,1.0),vec2(0.65,0.85)));',
    '  c=mix(c,uC2,0.85*blob(uv,vec2(0.95,0.08),vec2(0.6,0.8)));',
    '  return c*mix(0.95,0.7,smoothstep(0.2,0.9,uv.x));}',
    'vec3 paper(vec2 uv){return uDark>0.5?night(uv):wall(uv);}',
    'vec3 bg(vec2 p){vec2 uv=p/uRes;if(uMode<=0.0)return paper(uv);if(uMode>=1.0)return art(uv);return mix(paper(uv),art(uv),uMode);}',
    'float sdr(vec2 p){vec2 c=uDock.xy+uDock.zw*0.5;vec2 q=abs(p-c)-uDock.zw*0.5+uRad;return length(max(q,0.0))+min(max(q.x,q.y),0.0)-uRad;}',
    'void main(){',
    '  vec2 p=vec2(gl_FragCoord.x,uRes.y-gl_FragCoord.y);',
    '  vec3 col=bg(p);',
    '  col*=1.0-mix(0.22,0.4,uMode)*exp(-max(sdr(p-vec2(0.0,4.0*uS)),0.0)/(12.0*uS));',
    '  float d=sdr(p);',
    '  if(d<1.5*uS){',
    '    vec2 e=vec2(1.0,0.0);',
    '    vec2 n=normalize(vec2(sdr(p+e.xy)-sdr(p-e.xy),sdr(p+e.yx)-sdr(p-e.yx))+1e-5);',
    '    float bez=16.0*uS;',
    '    float edge=1.0-clamp(-d/bez,0.0,1.0);',
    '    vec2 c=uDock.xy+uDock.zw*0.5;',
    '    vec2 sp=c+(p-c)*0.92+n*edge*edge*26.0*uS;',
    '    vec3 acc=vec3(0.0);',
    '    for(int i=0;i<12;i++){float a=float(i)*0.5236;float r=(4.0+5.0*mod(float(i),2.0))*uS;acc+=bg(sp+vec2(cos(a),sin(a))*r);}',
    '    acc/=12.0;',
    '    float ca=edge*edge*4.0*uS;',
    '    vec3 g=vec3(mix(acc.r,bg(sp+n*ca).r,edge),acc.g,mix(acc.b,bg(sp-n*ca).b,edge));',
    '    float dk=max(uMode,uDark);',
    '    g=mix(g,mix(vec3(1.0),vec3(0.06),dk),mix(0.3,0.36,uDark*(1.0-uMode)));',
    '    vec2 L=normalize(vec2(-0.55,-0.85));',
    '    g+=pow(max(dot(n,L),0.0),2.0)*smoothstep(bez,0.0,-d)*mix(0.38,0.28,dk);',
    '    g+=pow(max(dot(n,-L),0.0),3.0)*smoothstep(bez*0.5,0.0,-d)*0.16;',
    '    g+=smoothstep(2.0*uS,0.0,-d)*mix(0.22,0.16,dk);',
    '    col=mix(col,g,smoothstep(0.0,1.2*uS,-d));',
    '  }',
    // A touch of noise, so the soft gradients don't band on 8-bit screens.
    '  col+=(fract(sin(dot(p,vec2(12.9898,78.233)))*43758.5453)-0.5)/255.0;',
    '  gl_FragColor=vec4(col,1.0);}'
  ].join('\n');

  function glassInit(cv) {
    var gl = null;
    try { gl = cv.getContext('webgl', { alpha: false, antialias: false, depth: false, stencil: false, powerPreference: 'low-power' }); } catch (e) { }
    if (!gl) return null;
    var hp = gl.getShaderPrecisionFormat && gl.getShaderPrecisionFormat(gl.FRAGMENT_SHADER, gl.HIGH_FLOAT);
    if (!hp || !hp.precision) return null; // the lens maths needs full precision; CSS glass is fine instead
    var mk = function (type, src) {
      var s = gl.createShader(type); gl.shaderSource(s, src); gl.compileShader(s);
      return gl.getShaderParameter(s, gl.COMPILE_STATUS) ? s : null;
    };
    var vs = mk(gl.VERTEX_SHADER, 'attribute vec2 a;void main(){gl_Position=vec4(a,0.0,1.0);}'), fs = mk(gl.FRAGMENT_SHADER, GLASS_FS);
    if (!vs || !fs) return null;
    var pr = gl.createProgram(); gl.attachShader(pr, vs); gl.attachShader(pr, fs); gl.linkProgram(pr);
    if (!gl.getProgramParameter(pr, gl.LINK_STATUS)) return null;
    gl.useProgram(pr);
    gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
    gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 1, -1, -1, 1, 1, 1]), gl.STATIC_DRAW);
    var loc = gl.getAttribLocation(pr, 'a'); gl.enableVertexAttribArray(loc); gl.vertexAttribPointer(loc, 2, gl.FLOAT, false, 0, 0);
    var u = {};
    ['uRes', 'uDock', 'uRad', 'uS', 'uMode', 'uDark', 'uC0', 'uC1', 'uC2'].forEach(function (n) { u[n] = gl.getUniformLocation(pr, n); });
    return { gl: gl, u: u };
  }

  function rgb(s) {
    var m = /(\d+)\D+(\d+)\D+(\d+)/.exec(s || '') || [0, 40, 40, 44];
    return [m[1] / 255, m[2] / 255, m[3] / 255];
  }
  // Wallpaper (0) to album colours (1). Animated, it repaints every frame for those few hundred ms only.
  function glassMode(to, ms) {
    cancelAnimationFrame(GLS.anim); GLS.anim = 0;
    var from = GLS.mode, t0 = 0;
    if (!ms || from === to || !GLS.ctx) { GLS.mode = to; glassDraw(); return; }
    var step = function (now) {
      if (!t0) t0 = now;
      var p = Math.min(1, (now - t0) / ms);
      GLS.mode = from + (to - from) * (1 - Math.pow(1 - p, 3));
      glassPaint();
      GLS.anim = p < 1 ? requestAnimationFrame(step) : 0;
    };
    GLS.anim = requestAnimationFrame(step);
  }
  function glassDraw() {
    if (!drive() || GLS.raf) return;
    GLS.raf = requestAnimationFrame(function () { GLS.raf = 0; glassPaint(); });
  }
  // One canvas (and one WebGL context) for the page's whole life; each Drive render moves it back in place.
  function glassCanvas() {
    if (!GLS.cv) {
      var cv = GLS.cv = document.createElement('canvas');
      cv.className = 'dglass'; cv.setAttribute('aria-hidden', 'true');
      cv.addEventListener('webglcontextlost', function (e) { e.preventDefault(); GLS.ctx = null; });
      cv.addEventListener('webglcontextrestored', function () { GLS.ctx = null; glassDraw(); });
    }
    return GLS.cv;
  }
  function glassPaint() {
    var cv = GLS.cv;
    if (!cv || cv.parentNode !== ui || !drive()) return;
    var art = GLS.mode > 0, cols = art ? (M.has && M.art && glowCache[M.art]) || ['rgb(42,43,48)', 'rgb(27,28,32)', 'rgb(42,43,48)'] : null;
    // CSS draws the same background first (and instead of WebGL, where it's missing).
    ui.style.background = art ? 'radial-gradient(75% 95% at 8% 0%,' + cols[0] + ',transparent 72%),radial-gradient(65% 85% at 38% 100%,' + cols[1] +
      ',transparent 72%),radial-gradient(60% 80% at 95% 8%,' + cols[2] + ',transparent 72%),#0b0b0c' : '';
    var w = stage.offsetWidth, h = stage.offsetHeight;
    var k = Math.min((window.devicePixelRatio || 1) * scale, 3);
    if (w * h * k * k > 2.4e6) k = Math.sqrt(2.4e6 / (w * h));
    var W = Math.round(w * k), H = Math.round(h * k);
    if (cv.width !== W || cv.height !== H) { cv.width = W; cv.height = H; }
    if (!GLS.ctx && !GLS.failed) { GLS.ctx = glassInit(cv); if (!GLS.ctx) GLS.failed = true; }
    ui.classList.toggle('noglass', !GLS.ctx);
    if (!GLS.ctx) return;
    var g = GLS.ctx.gl, u = GLS.ctx.u;
    g.viewport(0, 0, W, H);
    g.uniform2f(u.uRes, W, H);
    var dk = GLS.dock || [6, 6, 62, h - 12, 26];
    g.uniform4f(u.uDock, dk[0] * k, dk[1] * k, dk[2] * k, dk[3] * k);
    g.uniform1f(u.uRad, dk[4] * k);
    g.uniform1f(u.uS, k);
    g.uniform1f(u.uMode, GLS.mode);
    g.uniform1f(u.uDark, S.theme === 'drive-dark' ? 1 : 0);
    var c = cols || ['', '', ''];
    g.uniform3fv(u.uC0, rgb(c[0])); g.uniform3fv(u.uC1, rgb(c[1])); g.uniform3fv(u.uC2, rgb(c[2]));
    g.drawArrays(g.TRIANGLE_STRIP, 0, 4);
  }

  function artHtml(cls) {
    return M.has && M.art ? '<div class="' + cls + '"><img src="' + esc(M.art) + '" alt=""></div>' : '<div class="' + cls + ' off">' + ic('note') + '</div>';
  }

  function srcHtml() {
    // The playing app's own icon (Spotify, Brave...), faded while paused; a dot when there's no icon.
    var mark = M.has && M.icon ? '<img class="sico' + (M.playing ? ' on' : '') + '" src="' + esc(M.icon) + '" alt="">'
      : '<i' + (M.playing ? ' class="on"' : '') + '></i>';
    return '<div class="src">' + mark + '<span>' + esc(M.has ? M.app : 'Music') + '</span>' +
      '<span class="eq' + (M.playing ? ' on' : '') + '"><i></i><i></i><i></i><i></i></span></div>';
  }

  function scrubHtml() {
    return '<div class="scrub' + (M.has && M.dur > 0 ? ' live' : '') + '"><div class="track"><i class="pbar"></i><i class="knob"></i></div><div class="times"><span class="ppos"></span><span class="prem"></span></div></div>';
  }

  // Drive: the song card on the dashboard. The cover in the middle, the title and artist centred under it, the time
  // either side of the bar, then the keys and the volume. Tap the cover or the title for the big player.
  function renderDriveMusic(el) {
    var title = M.has ? (M.title || 'Unknown title') : 'Not Playing';
    var sub = M.has ? (M.artist || M.album) : 'Play something on the laptop';
    var live = M.has && M.dur > 0;
    el.className = 'mus' + (M.has ? '' : ' idle');
    el.innerHTML =
      (M.has ? '<div class="msrc" aria-label="' + esc(M.app) + (M.playing ? ', playing' : ', paused') + '">' +
        (M.icon ? '<img class="sico' + (M.playing ? ' on' : '') + '" src="' + esc(M.icon) + '" alt="">' : '') +
        '<span class="eq' + (M.playing ? ' on' : '') + '"><i></i><i></i><i></i><i></i></span></div>' : '') +
      '<div class="mhero" data-x="1">' + artHtml('art') + '</div>' +
      '<div class="mtx" data-x="1"><div class="mt">' + esc(title) + '</div><div class="ma">' + esc(sub) + '</div></div>' +
      '<div class="mpr"><span class="ppos"></span><div class="scrub' + (live ? ' live' : '') + '"><div class="track"><i class="pbar"></i><i class="knob"></i></div></div><span class="prem"></span></div>' +
      '<div class="mctl"><button data-m="prev" aria-label="Previous"' + (M.has && M.canPrev ? '' : ' disabled') + '>' + tic('prev') + '</button>' +
      '<button class="pp" data-m="toggle" aria-label="Play or pause">' + tic(M.playing ? 'pause' : 'play') + '</button>' +
      '<button data-m="next" aria-label="Next"' + (M.has && M.canNext ? '' : ' disabled') + '>' + tic('next') + '</button></div>' +
      '<div class="mvol">' + ic('vlo') + '<div class="fader"><div class="slot"><i class="vfill"></i></div><div class="cap"></div></div>' + ic('vhi') + '</div>';
    updateProgress(); updateFaders();
    marqueeLoop(el);
    renderDock();
    renderDash();
  }

  // Drive: a title too long for its line waits a moment, then slides slowly left until the rest has shown and comes
  // round again after a gap, like Apple Music. The edges fade. Only measured while the card is on screen.
  function marqueeLoop(root) {
    if (!root || calm) return;
    var els = root.querySelectorAll('.mt,.ma');
    for (var i = 0; i < els.length; i++) {
      var el = els[i];
      if (el.classList.contains('mql') || !el.clientWidth || !el.animate) continue;
      if (el.scrollWidth - el.clientWidth <= 2) continue;
      var text = el.innerHTML;
      el.classList.add('mql');
      el.innerHTML = '<span><i>' + text + '</i><i aria-hidden="true">' + text + '</i></span>';
      var w = el.firstChild.firstChild.offsetWidth, wait = 3000, ms = w / 30 * 1000; // about 30 px a second
      el.firstChild.animate([
        { transform: 'translateX(0)', offset: 0 }, { transform: 'translateX(0)', offset: wait / (wait + ms) },
        { transform: 'translateX(' + -w + 'px)', offset: 1 }
      ], { duration: wait + ms, iterations: Infinity });
    }
  }

  function controlsHtml() {
    return '<div class="mctl"><button data-m="prev" aria-label="Previous"' + (M.has && M.canPrev ? '' : ' disabled') + '>' + tic('prev') + '</button>' +
      '<button class="pp" data-m="toggle" aria-label="Play or pause">' + tic(M.playing ? 'pause' : 'play') + '</button>' +
      '<button data-m="next" aria-label="Next"' + (M.has && M.canNext ? '' : ' disabled') + '>' + tic('next') + '</button></div>' +
      '<div class="mvol"><span class="vt"></span><div class="fader"><div class="slot"><i class="vfill"></i></div><div class="cap"></div></div>' + ic('vhi') + '</div>';
  }

  function renderMusic() {
    stage.className = M.has && M.theme ? 'th-' + M.theme : '';
    var el = $('mus');
    if (!el) return;
    if (drive()) { renderDriveMusic(el); return; }
    var title = M.has ? (M.title || 'Unknown title') : 'Nothing playing';
    var sub = M.has ? (M.artist || M.album) : 'Play something in Spotify';
    el.innerHTML =
      '<div class="disp"><div class="mtop" data-x="1">' + artHtml('art') + '<div class="mside">' + srcHtml() +
      '<div class="mt">' + esc(title) + '</div><div class="ma">' + esc(sub) + '</div></div></div>' + scrubHtml() + '</div>' + controlsHtml();
    updateProgress(); updateFaders();
    marquee(el);
  }

  // A title or artist too long for the player slides slowly to its end and back, so all of it can be read.
  var calm = window.matchMedia && matchMedia('(prefers-reduced-motion: reduce)').matches;
  function marquee(root) {
    if (!root || calm) return;
    var els = root.querySelectorAll('.mt,.ma');
    for (var i = 0; i < els.length; i++) {
      var el = els[i], over = el.scrollWidth - el.clientWidth;
      if (over <= 2 || !el.animate) continue;
      el.classList.add('mq');
      el.innerHTML = '<span>' + el.innerHTML + '</span>';
      var dist = -(over + 6), ms = 7000 + over * 45;
      el.firstChild.animate([
        { transform: 'translateX(0)', offset: 0 }, { transform: 'translateX(0)', offset: 0.2 },
        { transform: 'translateX(' + dist + 'px)', offset: 0.5 }, { transform: 'translateX(' + dist + 'px)', offset: 0.7 },
        { transform: 'translateX(0)', offset: 1 }
      ], { duration: ms, iterations: Infinity, easing: 'ease-in-out' });
    }
  }

  // ---------- expanded player ----------
  function openExpanded() {
    if (!M.has) return;
    // Drive: where the cover starts from, the song card on the dashboard or the dock's thumbnail.
    var anim = drive() && motion() && xp.hidden, src = null;
    var se = anim && artSpot();
    if (se) src = se.getBoundingClientRect();
    Q.open = true; Q.loaded = false; Q.dq = false; D.vol = false;
    clearTimeout(D.xt);
    D.xa = anim ? 'enter' : '';
    renderExpanded();
    xp.hidden = false;
    if (drive()) {
      if (anim) {
        // The cover grows into place, the album's colours wash in, then the title and keys fade up.
        flyArt(xp.querySelector('.xart'), src, true, se);
        void xp.offsetWidth;
        D.xa = ''; xp.classList.remove('enter');
        glassMode(1, 420);
      } else { glassMode(1, 0); }
    }
    send({ t: 'queue' });
  }
  // instant: no animation (a re-render, a theme change).
  function closeExpanded(instant) {
    Q.open = false; D.vol = false;
    if (!drive()) { xp.hidden = true; return; }
    clearTimeout(D.xt);
    ui.classList.remove('dxp');
    renderDash();
    if (instant === true || !motion() || xp.hidden) {
      D.xa = ''; xp.hidden = true; xp.classList.remove('leave', 'enter'); glassMode(0, 0); artShow();
      return;
    }
    // The reverse: the keys fade, the cover flies back to where it came from, the wallpaper returns.
    D.xa = 'leave'; xp.classList.add('leave');
    var te = artSpot();
    flyArt(xp.querySelector('.xart'), te && te.getBoundingClientRect(), false, te);
    glassMode(0, 380);
    D.xt = setTimeout(function () { D.xa = ''; if (!Q.open) { xp.hidden = true; xp.classList.remove('leave'); } artShow(); }, 360);
  }
  // Where the big cover flies from and back to: the song card when the dashboard shows, else the dock's thumbnail.
  function artSpot() {
    var a = D.view === 'dash' && document.querySelector('#mus .art');
    return a || $('dnp');
  }
  // While the cover flies, the small copy it leaves or lands on is hidden, so there's only ever one cover.
  var artHid = null;
  function artHide(el) { artShow(); if (el) { artHid = el; el.style.visibility = 'hidden'; } }
  function artShow() { if (artHid) { artHid.style.visibility = ''; artHid = null; } }
  // Moves el between the rectangle r (screen pixels) and its own place: from r into place (into) or back out to r.
  // spot is the small cover at r: hidden for the flight, shown again when the big one has left it or landed on it.
  // The corners scale with the cover, so the radius is set to land on the small cover's own radius.
  function flyArt(el, r, into, spot) {
    if (!el || !r || !r.width) return;
    el.style.transform = ''; el.style.transition = 'none';
    var t = el.getBoundingClientRect();
    if (!t.width) return;
    var k = r.width / t.width;
    var tr = 'translate(' + ((r.left - t.left) / scale).toFixed(2) + 'px,' + ((r.top - t.top) / scale).toFixed(2) + 'px) scale(' + k.toFixed(4) + ')';
    var rad = spot ? parseFloat(getComputedStyle(spot).borderTopLeftRadius) || 0 : 0;
    var small = (rad / k).toFixed(1) + 'px';
    el.style.transformOrigin = '0 0';
    // The dock stays on screen beside the player, so its thumbnail stays too: the cover leaves it and lands on it.
    artHide(spot && spot.id !== 'dnp' ? spot : null);
    if (into) {
      el.style.transform = tr; el.style.borderRadius = small;
      void el.offsetWidth;
      el.style.transition = 'transform .46s cubic-bezier(.3,.7,.2,1),border-radius .46s cubic-bezier(.3,.7,.2,1)';
      el.style.transform = ''; el.style.borderRadius = '';
      setTimeout(function () { el.style.transition = ''; el.style.transformOrigin = ''; artShow(); }, 480);
    } else {
      void el.offsetWidth;
      el.style.transition = 'transform .34s cubic-bezier(.4,0,.2,1),border-radius .34s cubic-bezier(.4,0,.2,1)';
      el.style.transform = tr; el.style.borderRadius = small;
    }
  }

  // Drive: the big player beside the dock. The background is drawn by the glass shader in the album art's colours.
  function renderDrivePlayer(sp) {
    ui.classList.add('dxp');
    xp.className = 'xp dpx' + (Q.dq ? ' qon' : '') + (D.vol ? ' von' : '') + (D.xa ? ' ' + D.xa : '');
    var album = M.album && M.album !== M.title ? M.album : '';
    xp.innerHTML =
      '<div class="dpw">' +
      '<div class="dtop"><button class="gl dbk" data-xclose="1" aria-label="Back">' + ic('back') + '</button>' +
      '<div class="gl dcap"><button data-xv="1" class="' + (D.vol ? 'on' : '') + '" aria-label="Volume">' + ic('sound') + '</button>' +
      '<button data-qt="1" class="xqk' + (Q.dq ? ' on' : '') + '" aria-label="Up next">' + ic('list') + '</button></div></div>' +
      '<div class="dinfo"><div class="xt">' + esc(M.title || 'Unknown title') + '</div><div class="xa">' + esc(M.artist) + '</div>' +
      (album ? '<div class="xal">' + esc(album) + '</div>' : '') +
      '<div class="dtr"><button data-m="prev" aria-label="Previous"' + (M.has && M.canPrev ? '' : ' disabled') + '>' + tic('prev') + '</button>' +
      '<button class="pp" data-m="toggle" aria-label="Play or pause">' + tic(M.playing ? 'pause' : 'play') + '</button>' +
      '<button data-m="next" aria-label="Next"' + (M.has && M.canNext ? '' : ' disabled') + '>' + tic('next') + '</button></div></div>' +
      artHtml('xart') +
      '<div class="xsc">' + scrubHtml() + '</div>' +
      '<div class="dbar">' + (sp
        ? '<button data-sp="shuffle" aria-label="Shuffle">' + ic('shuffle') + '</button>' +
          '<button data-sp="repeat" aria-label="Repeat">' + ic('repeat') + '<em>1</em></button>' +
          '<button data-sp="like" class="dstar" aria-label="Favourite">' + ic('star') + '</button>'
        : srcHtml()) + '</div></div>' +
      '<div class="gl dvpop" aria-label="Volume">' + ic('vlo') + '<div class="fader"><div class="slot"><i class="vfill"></i></div><div class="cap"></div></div>' + ic('vhi') + '</div>' +
      '<div class="xq dqp"><h3>Up next<span id="qhint"></span></h3><div class="qlist" id="qlist"></div></div>';
    renderQueue(); renderSpControls(); updateProgress(); updateFaders();
    marquee(xp.querySelector('.dinfo'));
    artColors(M.has && M.art, function () { glassDraw(); });
  }

  // Big player: the cover's colours glow behind a large cover, the song, the transport and Up next.
  function renderExpanded() {
    var sp = M.theme === 'spotify';
    if (drive()) { renderDrivePlayer(sp); return; }
    xp.className = 'xp' + (queueShown() ? '' : ' qoff');
    xp.innerHTML =
      '<div class="xglow" id="xglow"></div><div class="xshade"></div>' +
      '<div class="xwrap"><div class="xlc">' + artHtml('xart') +
      '<div class="xkeys"><button class="xk xclose" data-xclose="1" aria-label="Close">' + ic('close') + '</button><i class="sp"></i>' +
      (sp ? '<button class="xk xheart" data-sp="like" aria-label="Like">' + ic('heart') + '</button>' : '') +
      '<button class="xk xqk' + (queueShown() ? ' on' : '') + '" data-qt="1" aria-label="Show or hide Up next">' + ic('queue') + '</button></div>' +
      '<div class="xinfo">' + srcHtml() + '<div class="xt">' + esc(M.title || 'Unknown title') + '</div><div class="xa">' + esc(M.artist) + '</div>' +
      '<div class="xal">' + esc(M.album && M.album !== M.title ? M.album : '') + '</div></div>' +
      '<button class="xnext" id="xnext" data-qt="1" aria-label="Show Up next" hidden></button>' +
      '<div class="xsc">' + scrubHtml() + '</div>' +
      '<div class="xctl">' +
      (sp ? '<button class="xk xs" data-sp="shuffle" aria-label="Shuffle">' + ic('shuffle') + '</button>' : '') +
      '<button class="xk" data-m="prev" aria-label="Previous"' + (M.has && M.canPrev ? '' : ' disabled') + '>' + tic('prev') + '</button>' +
      '<button class="xk pp" data-m="toggle" aria-label="Play or pause">' + tic(M.playing ? 'pause' : 'play') + '</button>' +
      '<button class="xk" data-m="next" aria-label="Next"' + (M.has && M.canNext ? '' : ' disabled') + '>' + tic('next') + '</button>' +
      (sp ? '<button class="xk xs" data-sp="repeat" aria-label="Repeat">' + ic('repeat') + '<em>1</em></button>' : '') +
      '</div></div>' +
      '<div class="xq"><h3>Up next<span id="qhint"></span></h3><div class="qlist" id="qlist"></div></div></div>';
    glow();
    renderQueue(); renderSpControls(); updateProgress();
  }

  // Shuffle, repeat and heart follow what Spotify reports; greyed out until Spotify allows control.
  function renderSpControls() {
    var on = { shuffle: Q.shuffle, repeat: Q.repeat && Q.repeat !== 'off', like: Q.liked };
    all('[data-sp]').forEach(function (b) {
      var k = b.getAttribute('data-sp');
      b.disabled = !Q.control;
      b.classList.toggle('on', !!on[k]);
      if (k === 'repeat') b.classList.toggle('one', Q.repeat === 'track');
    });
  }

  // The cover's colours, sampled once per cover from a tiny copy of it.
  var glowCache = {};
  function glow() {
    var el = $('xglow');
    if (!el) return;
    artColors(M.has && M.art, function (c) {
      el.style.background = 'radial-gradient(65% 85% at 8% 0%,' + c[0] + ',transparent 72%),radial-gradient(55% 75% at 38% 100%,' + c[1] +
        ',transparent 72%),radial-gradient(50% 70% at 95% 8%,' + c[2] + ',transparent 72%),#0b0b0c';
    });
  }

  // Three colours from the cover (top left, bottom, top right). paint() runs at once with a stand-in (cached colours,
  // or greys while the cover loads) and again when the real ones are ready, if that cover is still playing.
  function artColors(src, paint) {
    var accent = getComputedStyle(stage).getPropertyValue('--acc').trim() || '#ff8a1f';
    if (!src) { paint(['#2a2b30', accent, '#1b1c20']); return; }
    if (glowCache[src]) { paint(glowCache[src]); return; }
    paint(['#2a2b30', '#1b1c20', '#2a2b30']);
    var img = new Image();
    img.onload = function () {
      try {
        var cv = document.createElement('canvas'); cv.width = cv.height = 12;
        var cx = cv.getContext('2d'); cx.drawImage(img, 0, 0, 12, 12);
        var d = cx.getImageData(0, 0, 12, 12).data;
        var avg = function (x0, y0, x1, y1) {
          var r = 0, g = 0, b = 0, n = 0;
          // Leave out near-white and near-black pixels (borders, paper, shadows): they'd turn the glow grey.
          for (var pass = 0; pass < 2 && !n; pass++)
            for (var y = y0; y < y1; y++) for (var x = x0; x < x1; x++) {
              var i = (y * 12 + x) * 4, lum = 0.3 * d[i] + 0.59 * d[i + 1] + 0.11 * d[i + 2];
              if (pass === 0 && (lum > 225 || lum < 20)) continue;
              r += d[i]; g += d[i + 1]; b += d[i + 2]; n++;
            }
          r /= n; g /= n; b /= n;
          // Richer colour (push each channel away from the grey), then lift very dark areas and keep it from turning white.
          var m = (r + g + b) / 3; r = m + (r - m) * 1.5; g = m + (g - m) * 1.5; b = m + (b - m) * 1.5;
          r = Math.max(0, r); g = Math.max(0, g); b = Math.max(0, b);
          var l = 0.3 * r + 0.59 * g + 0.11 * b, k = l < 60 ? 60 / Math.max(l, 1) : l > 190 ? 190 / l : 1;
          return 'rgb(' + Math.round(Math.min(255, r * k)) + ',' + Math.round(Math.min(255, g * k)) + ',' + Math.round(Math.min(255, b * k)) + ')';
        };
        // Sample inside the edges: many covers have a white or black border.
        glowCache[src] = [avg(1, 1, 6, 6), avg(3, 6, 9, 11), avg(6, 1, 11, 6)];
        if (M.art === src) paint(glowCache[src]);
      } catch (e) { }
    };
    img.src = src;
  }

  // Up next can be hidden to give the song the whole screen; the choice is kept on this phone.
  function queueShown() { return store('pd.queue') !== 'off'; }
  function toggleQueue() {
    if (drive()) {
      // Drive: Up next slides in over the cover; the volume pop-up closes so the two never overlap.
      Q.dq = !Q.dq; D.vol = false;
      xp.classList.toggle('qon', Q.dq); xp.classList.remove('von');
      all('[data-qt]').forEach(function (b) { b.classList.toggle('on', Q.dq); });
      all('[data-xv]').forEach(function (b) { b.classList.remove('on'); });
      return;
    }
    var show = !queueShown();
    store('pd.queue', show ? 'on' : 'off');
    xp.classList.toggle('qoff', !show);
    all('[data-qt]').forEach(function (b) { b.classList.toggle('on', show); });
  }

  function renderQueue() {
    renderDashQueue();
    var nx = $('xnext');
    if (nx) {
      var q0 = Q.loaded && Q.items && Q.items[0];
      nx.hidden = !q0;
      nx.innerHTML = q0 ? (q0.art ? '<img src="' + esc(q0.art) + '" alt="">' : '<i class="qph"></i>') +
        '<div><small>Up next</small><b>' + esc(q0.title) + (q0.artist ? ' · ' + esc(q0.artist) : '') + '</b></div>' + ic('queue') : '';
    }
    var el = $('qlist');
    if (!el) return;
    var hint = $('qhint');
    if (hint) hint.textContent = Q.control && Q.items.length ? 'tap to play' : '';
    var note = function (t) { el.innerHTML = '<p class="qnote">' + t + '</p>'; };
    if (!Q.loaded) return note('Loading…');
    if (!Q.spotify) return note('Up next shows when Spotify is playing.');
    if (!Q.configured) return note('To see the queue, connect Spotify: create a free app at developer.spotify.com, put its Client ID in deck.json as "spotifyClientId", then choose Connect Spotify in the tray menu.');
    if (!Q.connected) return note('Choose <b>Connect Spotify</b> in the CapDeck tray menu on the laptop to see what\'s up next.');
    if (!Q.items.length) return note('Nothing queued.');
    el.innerHTML = (Q.control ? '' : '<p class="qnote">Choose <b>Connect Spotify</b> in the tray menu once more to play songs from here, shuffle and like.</p>') +
      Q.items.map(function (q, i) {
        return '<div class="qi' + (Q.control ? ' tap' : '') + (Q.jumping === i ? ' hit' : '') + '" data-q="' + i + '"><span class="qn">' + (i + 1) + '</span>' +
          (q.art ? '<img src="' + esc(q.art) + '" alt="">' : '<i class="qph"></i>') +
          '<div><b>' + esc(q.title) + '</b><span>' + esc(q.artist) + '</span></div><em>' + (q.dur ? fmt(q.dur) : '') + '</em></div>';
      }).join('');
  }

  function currentPos() {
    var p = M.pos + (M.playing ? Date.now() - M.at : 0);
    return M.dur > 0 ? Math.min(p, M.dur) : p;
  }

  function updateProgress() {
    var show = M.has && M.dur > 0, p = SK ? SK.ms : currentPos();
    var pct = show ? Math.min(100, p / M.dur * 100) + '%' : '0';
    all('.pbar').forEach(function (b) { b.style.width = pct; });
    all('.knob').forEach(function (k) { k.style.left = pct; });
    all('.ppos').forEach(function (t) { t.textContent = show ? fmt(p) : ''; });
    all('.prem').forEach(function (t) { t.textContent = show ? '-' + fmt(M.dur - p) : ''; });
  }

  // The progress bar advances on the phone's own clock; the laptop only reports jumps.
  function syncTicker() {
    clearInterval(ticker);
    if (M.has && M.playing && M.dur > 0) ticker = setInterval(updateProgress, 1000);
  }

  function updateFaders() {
    all('.fader').forEach(function (f) {
      f.className = 'fader' + (V.known ? '' : ' off');
      f.querySelector('.cap').style.left = 'calc(7px + (100% - 14px) * ' + V.v + ')';
      f.querySelector('.vfill').style.width = (V.v * 100) + '%';
    });
    all('.vt').forEach(function (t) { t.textContent = V.known ? V.target : ''; });
  }

  // ---------- Claude card ----------
  var CL = { linked: false, hooks: true, state: 'idle', project: '', detail: '', since: 0, lastRun: 0, sessions: 0, working: 0, h5: null, wk: null };
  var claudeTicker = 0;

  function onClaude(m) {
    var prev = CL.state;
    CL.linked = !!m.linked; CL.hooks = m.hooks !== false; CL.sessions = m.sessions || 0; CL.working = m.working || 0;
    CL.state = m.state || 'idle'; CL.project = m.project || ''; CL.detail = m.detail || '';
    CL.since = Date.now() - (m.ago || 0); CL.lastRun = m.lastRun || 0;
    CL.h5 = m.h5 || null; CL.wk = m.wk || null;
    if (S.claude && prev !== CL.state && (CL.state === 'waiting' || (CL.state === 'done' && prev === 'working'))) chime(CL.state);
    renderClaude();
  }

  function resetText(ms) {
    if (!ms) return '';
    var d = new Date(ms), now = new Date();
    var time = d.toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' });
    if (d - now < 20 * 3600 * 1000 && d.getDate() === now.getDate()) return 'resets ' + time;
    return 'resets ' + d.toLocaleDateString([], { weekday: 'short' }) + ' ' + time;
  }

  function usageRow(label, u) {
    var pct = u ? Math.max(0, Math.min(100, u.pct)) : 0;
    return '<div><div class="u-l"><span><b>' + label + '</b> ' + (u ? Math.round(pct) + '%' : '--') + '</span><span>' + (u ? resetText(u.reset) : 'no data yet') + '</span></div>' +
      '<div class="track' + (pct >= 80 ? ' hot' : '') + '"><i style="width:' + pct + '%"></i></div></div>';
  }

  // Drive: two usage rings (the 5-hour window outside, the week inside) with Claude's mark in the middle; beside them
  // a pill with the state and its timer, what Claude is doing, and the two numbers with when they reset.
  // Spark: Claude as a little character. Working: looks around while its spark spins. Needs you: hops, with a red
  // badge. Done: happy eyes and a green tick. Resting: asleep, the colour faded. The two body gradients are defined
  // once, in a hidden SVG at the end of the page.
  function spark(st, nobadge) {
    var m = { working: 'work', waiting: 'wait', done: 'done' }[st] || 'idle';
    var idle = m === 'idle', wait = m === 'wait', done = m === 'done';
    var face = done
      ? '<g fill="none" stroke="#2a160b" stroke-width="4.2" stroke-linecap="round"><path d="M33 57Q39 49 45 57"/><path d="M55 57Q61 49 67 57"/><path d="M44 70Q50 75 56 70" stroke-width="3.4"/></g>'
      : idle
        ? '<g fill="none" stroke="#3a2416" stroke-width="3.8" stroke-linecap="round"><path d="M34 58Q39 61.5 44 58"/><path d="M56 58Q61 61.5 66 58"/></g>'
        : '<g class="eyes" fill="#2a160b"><rect x="34" y="' + (wait ? 46 : 49) + '" width="10" height="' + (wait ? 20 : 17) + '" rx="5"/><rect x="56" y="' + (wait ? 46 : 49) + '" width="10" height="' + (wait ? 20 : 17) + '" rx="5"/>' +
          '<circle cx="41" cy="' + (wait ? 51 : 53.5) + '" r="1.9" fill="#fff"/><circle cx="63" cy="' + (wait ? 51 : 53.5) + '" r="1.9" fill="#fff"/></g>';
    var badge = nobadge ? ''
      : wait ? '<g class="badge"><circle cx="87" cy="22" r="11.5" fill="#ff3b30" stroke="#fff" stroke-width="2.5"/><rect x="85.3" y="14.5" width="3.4" height="9.5" rx="1.7" fill="#fff"/><circle cx="87" cy="28" r="1.9" fill="#fff"/></g>'
        : done ? '<g><circle cx="87" cy="22" r="11.5" fill="#34c759" stroke="#fff" stroke-width="2.5"/><path d="M81.5 22.5l3.8 3.8 7-7.5" fill="none" stroke="#fff" stroke-width="3" stroke-linecap="round" stroke-linejoin="round"/></g>'
          : idle ? '<g class="zz" font-family="-apple-system,BlinkMacSystemFont,sans-serif" font-weight="800"><text class="z1" x="80" y="26" font-size="15">z</text><text class="z2" x="90" y="14" font-size="11">z</text></g>' : '';
    return '<svg class="spk ' + m + '" viewBox="-6 -6 112 112" aria-hidden="true"><g class="bodyg">' +
      '<ellipse cx="50" cy="94" rx="28" ry="4.5" fill="rgba(0,0,0,.18)"/>' +
      '<rect x="13" y="24" width="74" height="66" rx="31" fill="url(#' + (idle ? 'spkI' : 'spkA') + ')"/>' +
      '<ellipse cx="35" cy="37" rx="15" ry="8" fill="#fff" opacity=".38" transform="rotate(-22 35 37)"/>' +
      '<path class="spark" d="M50 2C51.6 9.4 53.6 11.4 61 13C53.6 14.6 51.6 16.6 50 24C48.4 16.6 46.4 14.6 39 13C46.4 11.4 48.4 9.4 50 2Z" fill="' + (idle ? '#d9c2b0' : done ? '#fff0b8' : '#ffe2a3') + '"/>' +
      '<ellipse cx="29" cy="68" rx="6.5" ry="3.6" fill="#ff5a4f" opacity=".32"/><ellipse cx="71" cy="68" rx="6.5" ry="3.6" fill="#ff5a4f" opacity=".32"/>' +
      face + '</g>' + badge + '</svg>';
  }
  (function () {
    var d = document.createElement('div');
    d.setAttribute('aria-hidden', 'true');
    d.style.cssText = 'position:absolute;width:0;height:0;overflow:hidden';
    d.innerHTML = '<svg width="0" height="0"><defs>' +
      '<radialGradient id="spkA" cx="34%" cy="26%" r="85%"><stop offset="0" stop-color="#ffc98a"/><stop offset=".45" stop-color="#ff9a3d"/><stop offset="1" stop-color="#e45f1a"/></radialGradient>' +
      '<radialGradient id="spkI" cx="34%" cy="26%" r="85%"><stop offset="0" stop-color="#e9c9ae"/><stop offset=".45" stop-color="#c99c7c"/><stop offset="1" stop-color="#9c7158"/></radialGradient>' +
      '</defs></svg>';
    document.body.appendChild(d);
  })();
  function shortReset(ms) {
    if (!ms) return '';
    var d = new Date(ms);
    return d - Date.now() < 20 * 3600 * 1000 ? d.toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' }) : DAYS[d.getDay()];
  }
  function renderDriveClaude(el, st, sub, hint) {
    var ring = function (r, u, cls) {
      var c = 2 * Math.PI * r, p = u ? Math.max(0, Math.min(100, u.pct)) : 0;
      return '<circle class="rt ' + cls + '" cx="60" cy="60" r="' + r + '"/>' +
        (p > 0 ? '<circle class="rv ' + cls + (p >= 80 ? ' hot' : '') + '" cx="60" cy="60" r="' + r + '" stroke-dasharray="' + (c * p / 100).toFixed(1) + ' ' + c.toFixed(1) + '" transform="rotate(-90 60 60)"/>' : '');
    };
    var pct = function (u) { return u ? Math.round(u.pct) + '%' : '--'; };
    var label = CL.linked ? { working: 'Working', waiting: 'Needs you', done: 'Done', idle: 'Idle' }[st] : 'Not linked';
    el.className = 'cl st-' + st;
    el.innerHTML = '<div class="rgw"><svg class="rings" viewBox="0 0 120 120" role="img" aria-label="Usage: 5-hour ' + pct(CL.h5) + ', week ' + pct(CL.wk) + '">' +
      ring(52, CL.h5, 'r5') + ring(36, CL.wk, 'rw') + '</svg><span class="clm">' + spark(CL.linked ? st : 'idle', true) + '</span></div>' +
      '<div class="clx"><span class="clp"><i></i>' + label + '<span class="tm" id="ctm"></span></span>' +
      '<div class="cl-s' + (hint ? ' hint' : '') + '">' + esc(sub) + '</div><i class="clr"></i>' +
      '<div class="leg"><i class="r5"></i><span>5-hour <b>' + pct(CL.h5) + '</b></span><em>' + shortReset(CL.h5 && CL.h5.reset) + '</em>' +
      '<i class="rw"></i><span>Week <b>' + pct(CL.wk) + '</b></span><em>' + shortReset(CL.wk && CL.wk.reset) + '</em></div></div>';
  }

  function renderClaude() {
    if (drive()) renderDock();
    var el = $('cl');
    if (!el) return;
    var labels = { working: 'Working', waiting: 'Needs you', done: 'Done', idle: 'Idle' };
    var st = CL.linked ? CL.state : 'idle';
    var sub;
    var hint = !CL.hooks && CL.sessions === 0;
    if (hint) sub = 'For live status: tray icon → Connect Claude Code';
    else if (!CL.linked) sub = 'Waiting for Claude Code hooks';
    else if (CL.state === 'done' && CL.lastRun > 0) sub = (CL.project ? CL.project + ' · ' : '') + 'finished in ' + fmt(CL.lastRun);
    else sub = [CL.project, CL.detail].filter(Boolean).join(' · ') || 'Ready';
    if (CL.working > 1) sub += ' · ' + CL.working + ' sessions';
    if (drive()) {
      renderDriveClaude(el, st, hint ? 'Connect Claude Code from the tray menu' : sub, hint);
      updateClaudeTimer();
      clearInterval(claudeTicker);
      if (CL.linked && (CL.state === 'working' || CL.state === 'waiting' || CL.state === 'done')) claudeTicker = setInterval(updateClaudeTimer, 1000);
      return;
    }
    el.className = 'cl st-' + st;
    // The buddy is only replaced when the state changes, so its animation doesn't restart on every tool call.
    var old = el.querySelector('.bud'), keep = old && old.getAttribute('data-st') === st ? old : null;
    el.innerHTML = '<div class="cl-h"><span>Claude</span><span class="st">' + (CL.linked ? labels[st] : 'Not linked') + '</span><span class="tm" id="ctm"></span></div>' +
      '<div class="cl-mid"><i class="budslot"></i><div class="cl-s' + (hint ? ' hint' : '') + '">' + esc(sub) + '</div></div>' +
      '<div class="use">' + usageRow('5-hour', CL.h5) + usageRow('Week', CL.wk) + '</div>';
    var slot = el.querySelector('.budslot');
    slot.parentNode.replaceChild(keep || buddy(st), slot);
    updateClaudeTimer();
    clearInterval(claudeTicker);
    if (CL.linked && (CL.state === 'working' || CL.state === 'waiting' || CL.state === 'done')) claudeTicker = setInterval(updateClaudeTimer, 1000);
  }

  // Claude's buddy: a little keycap with a face that acts out the state (original art, drawn here, no images).
  var BUD_FACE = {
    working: '<g class="eyes"><circle class="eye" cx="18" cy="21" r="2.6"/><circle class="eye" cx="30" cy="21" r="2.6"/></g><path class="mouth" d="M20.5 28h7"/>',
    waiting: '<circle class="eye" cx="18" cy="20" r="3"/><circle class="eye" cx="30" cy="20" r="3"/><ellipse class="eye" cx="24" cy="28.5" rx="2.6" ry="3"/>',
    done: '<path class="mouth" d="M15 22q3-4 6 0M27 22q3-4 6 0"/><path class="mouth" d="M19 27q5 5 10 0"/><circle class="cheek" cx="13.5" cy="27" r="2.4"/><circle class="cheek" cx="34.5" cy="27" r="2.4"/>',
    idle: '<path class="mouth" d="M15 22h6M27 22h6"/><path class="mouth" d="M21.5 28.5q2.5 1.6 5 0"/>'
  };
  var BUD_EXTRA = {
    working: '<g class="dots"><circle cx="38" cy="5" r="1.8"/><circle cx="42.5" cy="5" r="1.8"/><circle cx="47" cy="5" r="1.8"/></g>',
    waiting: '<g class="bang"><rect x="38" y="0" width="5" height="10" rx="2.5"/><circle cx="40.5" cy="13.5" r="2.4"/></g>',
    done: '<path class="spark" d="M41 1l1.4 3.6L46 6l-3.6 1.4L41 11l-1.4-3.6L36 6l3.6-1.4z"/><path class="spark s2" d="M3 6l1 2.4 2.4 1-2.4 1-1 2.4-1-2.4L-.4 9.4 2 8.4z"/>',
    idle: '<text class="z" x="38" y="9">z</text>'
  };
  function buddy(st) {
    var box = document.createElement('div');
    box.innerHTML = '<svg class="bud" data-st="' + st + '" viewBox="0 0 48 48" aria-hidden="true"><ellipse class="bglow" cx="24" cy="44" rx="15" ry="3"/>' +
      '<g class="body"><rect class="bside" x="6" y="12" width="36" height="32" rx="9"/><rect class="btop" x="6" y="8" width="36" height="30" rx="9"/>' +
      '<rect class="bhl" x="11" y="10.5" width="20" height="2.4" rx="1.2"/>' + BUD_FACE[st] + '</g>' + BUD_EXTRA[st] + '</svg>';
    return box.firstChild;
  }

  function updateClaudeTimer() {
    var t = $('ctm');
    if (!t) return;
    var e = Date.now() - CL.since;
    if (!CL.linked) t.textContent = '';
    else if (CL.state === 'working' || CL.state === 'waiting') t.textContent = fmt(e);
    else if (CL.state === 'done') t.textContent = e < 60000 ? 'now' : Math.floor(e / 60000) < 60 ? Math.floor(e / 60000) + 'm ago' : Math.floor(e / 3600000) + 'h ago';
    else t.textContent = '';
  }

  // A soft two-note chime: rising when Claude finishes, two quick high notes when it needs you.
  function chime(kind) {
    if (!S.clickSound || !AC) return;
    try {
      var notes = kind === 'waiting' ? [[880, 0], [880, 0.16]] : [[660, 0], [990, 0.12]];
      notes.forEach(function (n) {
        var t = AC.currentTime + n[1], o = AC.createOscillator(), g = AC.createGain();
        o.type = 'sine'; o.frequency.setValueAtTime(n[0], t);
        g.gain.setValueAtTime(0.0001, t); g.gain.exponentialRampToValueAtTime(0.12, t + 0.01); g.gain.exponentialRampToValueAtTime(0.0001, t + 0.22);
        o.connect(g); g.connect(AC.destination); o.start(t); o.stop(t + 0.25);
      });
    } catch (e) { }
  }

  function renderStatus() {
    var el = $('isl');
    if (!el) return;
    var state, title, sub;
    if (S.msg) { state = 'ok'; title = S.msg; sub = ''; }
    else if (S.conn === 'open' && C.inCall) { state = C.muted ? 'bad' : 'ok'; title = 'Teams call'; sub = C.muted ? 'Mic muted' : 'Mic on'; }
    else if (S.conn === 'open' && GM.active) { state = 'game'; title = 'Game mode'; sub = 'Covers and app checks paused'; }
    else if (S.conn === 'open') { state = 'ok'; title = 'Connected'; sub = S.host + (C.known && C.muted ? ' · mic muted' : ''); }
    else if (S.conn === 'connecting') { state = 'wait'; title = 'Connecting'; sub = location.host; }
    else if (S.conn === 'denied' || S.conn === 'nokey') { state = 'bad'; title = 'Pairing key needed'; sub = 'Open the phone link from the tray menu'; }
    else { state = 'bad'; title = 'Laptop offline'; sub = 'Retrying'; }
    // Drive: the time and the link to the laptop live in the dock, so the pill only appears when there's news.
    if (drive()) { dockStatus(); if (title === 'Connected') state += ' quiet'; }
    el.className = 'isl ' + state;
    el.innerHTML = '<span class="sled"></span><span class="it"><span>' + esc(title) + '</span>' + (sub ? '<small>' + esc(sub) + '</small>' : '') + '</span>';
  }

  function toast(text) {
    S.msg = text; renderStatus();
    clearTimeout(msgTimer);
    msgTimer = setTimeout(function () { S.msg = null; renderStatus(); }, 1500);
  }

  // When the tabs scroll, the edge with more tabs behind it fades out.
  function tabFade() {
    var el = $('tabs');
    if (!el) return;
    el.classList.toggle('more-r', el.scrollLeft + el.clientWidth < el.scrollWidth - 2);
    el.classList.toggle('more-l', el.scrollLeft > 2);
  }
  function renderTabs() {
    var el = $('tabs');
    if (!el) return;
    el.hidden = S.pages.length < 2;
    setTimeout(function () { var on = el.querySelector('[aria-pressed=true]'); if (on && el.scrollWidth > el.clientWidth) on.scrollIntoView({ block: 'nearest', inline: 'nearest' }); tabFade(); }, 0);
    if (!el.onscroll) el.onscroll = tabFade;
    el.innerHTML = S.pages.map(function (p, i) {
      // Drive: page dots, each one still a button with the page's name for VoiceOver.
      if (drive()) return '<button data-p="' + i + '" aria-pressed="' + (i === S.page) + '" aria-label="' + esc(p.name) + '"><i></i></button>';
      return '<button data-p="' + i + '" aria-pressed="' + (i === S.page) + '"' + (i === S.page && AP.auto === i ? ' class="auto"' : '') + '>' + esc(p.name) + '</button>';
    }).join('') + (drive() ? '<span class="dind" aria-hidden="true"></span>' : '');
    if (drive()) dotTo(el.querySelector('.dind'));
  }
  // The dark dot: 7 px dots in 20 px buttons, centred in the row. It stretches over both pages, then lets go of the old one.
  function dotTo(ind) {
    var n = S.pages.length, a = D.dot == null || D.dot >= n ? S.page : D.dot, b = S.page;
    var x = function (i) { return 'calc(50% - ' + (n * 10) + 'px + ' + (i * 20 + 6.5) + 'px)'; };
    D.dot = b;
    ind.style.left = x(a);
    if (a === b || !motion()) { ind.style.left = x(b); return; }
    void ind.offsetWidth;
    ind.style.transition = 'left .15s ease-out,width .15s ease-out';
    ind.style.left = x(Math.min(a, b)); ind.style.width = (Math.abs(b - a) * 20 + 7) + 'px';
    setTimeout(function () { ind.style.left = x(b); ind.style.width = '7px'; }, 150);
  }

  function face(b) {
    if (b.kind === 'audiooutput') return ic('spk');
    if (b.kind === 'mic') return ic(C.muted ? 'micoff' : 'mic');
    if (b.img) return '<img class="ai" src="' + esc(b.img) + '" alt="">';
    if (b.icon && GLYPH[b.icon]) return ic(b.icon);
    if (b.icon) return '<span class="em">' + esc(b.icon) + '</span>';
    return '<span class="em">' + esc((b.label || '?').charAt(0)) + '</span>';
  }

  // Numpad page: [key, label, column, row, extra classes]. Laid out like a keyboard numpad, tall + and Enter.
  var NUMPAD = [
    ['/', '/', 1, 1, 'nr1'], ['*', '*', 2, 1, 'nr1'], ['-', '−', 3, 1, 'nr1'], ['Back', '⌫', 4, 1, 'nr1'],
    ['7', '7', 1, 2, 'nr2'], ['8', '8', 2, 2, 'nr2'], ['9', '9', 3, 2, 'nr2'], ['+', '+', 4, 2, 'nr2 tall'],
    ['4', '4', 1, 3, 'nr2'], ['5', '5', 2, 3, 'nr2'], ['6', '6', 3, 3, 'nr2'],
    ['1', '1', 1, 4, 'nr3'], ['2', '2', 2, 4, 'nr3'], ['3', '3', 3, 4, 'nr3'], ['Enter', 'Enter', 4, 4, 'cap-orange tall'],
    ['0', '0', 1, 5, 'nr4 wide'], ['.', '.', 3, 5, 'nr4']
  ];

  function renderNumpad(el, off) {
    el.className = 'grid np';
    el.innerHTML = NUMPAD.map(function (n) {
      var tall = n[4].indexOf('tall') >= 0, wide = n[4].indexOf('wide') >= 0;
      var pos = 'grid-column:' + n[2] + (wide ? ' / span 2' : '') + ';grid-row:' + n[3] + (tall ? ' / span 2' : '');
      return '<button class="t nk ' + n[4].replace(/tall|wide/g, '') + (off ? ' off' : '') + '" data-vk="' + n[0] + '" style="' + pos + '">' + n[1] + '</button>';
    }).join('');
  }

  // Drive: each system glyph gets its own colour, like the icons in iPhone Settings.
  var TINT = { lock: 'or', moon: 'in', desk: 'pu', folder: 'bl', snip: 'pk', keys: 'gr', globe: 'bl', terminal: 'dk', calc: 'gr', gear: 'gr',
    mic: 'gn', micoff: 'rd', video: 'gn', hand: 'yl', leave: 'rd', contrast: 'dk', pad: 'pu', phones: 'te', spk: 'te', sound: 'pk',
    volup: 'pk', voldown: 'pk', vhi: 'pk', vlo: 'pk', pulse: 'rd', play: 'rd', pause: 'rd', prev: 'pk', next: 'pk', note: 'rd', heart: 'pk',
    shuffle: 'pk', repeat: 'pk', queue: 'pk', star: 'yl' };
  var CAP_TINT = { orange: 'or', red: 'rd', dark: 'dk' };

  // A key's icon in Drive: the app's own icon on a white tile, or a glyph on its colour.
  function keyFace(b) {
    var tint, inner;
    var glyph = b.kind === 'mic' ? (C.muted ? 'micoff' : 'mic') : b.kind === 'audiooutput' ? 'spk' : (b.icon && GLYPH[b.icon] ? b.icon : '');
    if (b.img) { tint = 'app'; inner = '<img class="ai" src="' + esc(b.img) + '" alt="">'; }
    else if (glyph) { tint = TINT[glyph] || 'gr'; inner = ic(glyph); }
    else { tint = 'wh'; inner = '<span class="em">' + esc(b.icon || (b.label || '?').charAt(0)) + '</span>'; }
    if (b.cap && CAP_TINT[b.cap] && tint !== 'app') tint = CAP_TINT[b.cap];
    if (b.kind === 'mic' && C.known) tint = C.muted ? 'rd' : 'gn';
    if (b.kind === 'game') tint = GM.active ? 'yl' : 'gr';
    return { tint: tint, inner: inner };
  }

  function driveKey(b, off) {
    var label = b.label, dot = '', badge = '';
    if (b.kind === 'stat') {
      return '<button class="t dk' + (off ? ' off' : '') + tileLevel(b.stat) + ' lt" data-b="' + esc(b.id) + '" data-kind="stat" data-stat="' + esc(b.stat) + '" data-l="' + esc(b.label) + '">' + tileHtml(b.stat, b.label) + '</button>';
    }
    var f = keyFace(b), tint = f.tint, inner = f.inner;
    if (DK.edit) badge = pinnedAs(b) ? '<i class="dbx in" aria-label="In the dock">✓</i>' : '<i class="dbx add" aria-label="Pin to the dock">+</i>';
    if (b.kind === 'mic' && C.known) label = C.muted ? 'Muted' : 'Mic on';
    if (b.kind === 'game') label = GM.mode === 'on' ? 'Game: on' : 'Game: auto';
    if (b.kind === 'theme') label = THEME_NAMES[S.theme];
    if (b.app && S.running[b.id]) dot = '<i class="run" aria-label="running"></i>';
    var dis = b.kind === 'teams' && C.known && !C.inCall;
    return '<button class="t dk' + (off ? ' off' : '') + (dis ? ' dis' : '') + '" data-b="' + esc(b.id) + '"' + (b.kind ? ' data-kind="' + esc(b.kind) + '"' : '') + '>' +
      '<span class="dic g-' + tint + '">' + inner + badge + '</span><span class="lbl">' + dot + '<span>' + esc(label) + '</span></span></button>';
  }

  function renderGrid() {
    var el = $('grid');
    if (!el) return;
    var page = S.pages[S.page];
    var off = S.conn !== 'open';
    if (page && page.type === 'numpad') { renderNumpad(el, off); return; }
    el.className = 'grid';
    if (drive()) {
      var bs = page ? page.buttons : [], h = '';
      for (var j = 0; j < 12; j++) h += bs[j] ? driveKey(bs[j], off) : '<div class="t empty"></div>';
      el.innerHTML = h;
      syncView(bs);
      return;
    }
    var buttons = page ? page.buttons : [];
    var html = '';
    for (var i = 0; i < 12; i++) {
      var b = buttons[i];
      if (!b) { html += '<div class="t empty"></div>'; continue; }
      // In the dark theme each row has its own shade, like the keyboard, so "dark" caps follow the row instead.
      var cap = b.cap && !(S.theme === 'dark' && b.cap === 'dark') ? ' cap-' + esc(b.cap) : '';
      var cls = 't' + cap + (off ? ' off' : '');
      var label = b.label, led = '';
      if (b.app) led = '<i class="kled' + (S.running[b.id] ? ' g' : '') + '"></i>';
      if (b.kind === 'mic') {
        led = '<i class="kled' + (C.muted ? ' r' : '') + '"></i>';
        if (C.known) label = C.muted ? 'Muted' : 'Mic on';
        if (C.muted) cls += ' on red';
      }
      if (b.kind === 'teams' && C.known && !C.inCall) cls += ' dis';
      if (b.kind === 'stat') {
        html += '<button class="' + cls + ' lt' + tileLevel(b.stat) + '" data-b="' + esc(b.id) + '" data-kind="stat" data-stat="' + esc(b.stat) + '" data-l="' + esc(b.label) + '">' + tileHtml(b.stat, b.label) + '</button>';
        continue;
      }
      if (b.kind === 'theme') label = THEME_NAMES[S.theme];
      if (b.kind === 'game') {
        label = GM.mode === 'on' ? 'Game: on' : 'Game: auto';
        led = '<i class="kled' + (GM.active ? ' a' : '') + '"></i>';
        if (GM.active) cls += ' on amber';
      }
      html += '<button class="' + cls + '" data-b="' + esc(b.id) + '"' + (b.kind ? ' data-kind="' + esc(b.kind) + '"' : '') + '>' +
        led + face(b) + '<span class="lbl">' + esc(label) + '</span></button>';
    }
    el.innerHTML = html;
    syncView(buttons);
  }

  // ---------- live tiles ----------
  // The laptop only measures while the page on screen has a tile that needs it (the clock runs here).
  function syncView(buttons) {
    if (S.conn !== 'open') return;
    var need = !(drive() && D.view === 'dash') && buttons.some(function (b) { return b && b.kind === 'stat' && b.stat !== 'clock'; });
    if (need === viewSent) return;
    if (send({ t: 'view', on: need })) viewSent = need;
  }
  var DAYS = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'], MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
  function two(n) { return (n < 10 ? '0' : '') + n; }
  function rate(b) {
    if (b == null) return ['–', ''];
    if (b < 1048576) return [String(Math.round(b / 1024)), 'KB/s'];
    var mb = b / 1048576;
    return [mb < 10 ? mb.toFixed(1) : String(Math.round(mb)), 'MB/s'];
  }
  function bar(pct) { return '<span class="lb"><i style="width:' + Math.max(0, Math.min(100, pct)).toFixed(0) + '%"></i></span>'; }
  // ' warn' (amber) or ' hot' (red) when a number needs attention.
  function tileLevel(stat) {
    var p = null;
    if (stat === 'cpu') p = LS.cpu;
    else if (stat === 'ram' && LS.ramTotal) p = 100 * LS.ramUsed / LS.ramTotal;
    else if (stat === 'disk' && LS.diskTotal) p = 100 - 100 * LS.diskFree / LS.diskTotal;
    else if (stat === 'battery' && LS.bat != null && !LS.charging) p = 100 - LS.bat;
    if (p == null) return '';
    // Windows keeps RAM busy on purpose, so it only warns when it's really full.
    var warn = stat === 'ram' ? 85 : 80, hot = stat === 'ram' ? 95 : 90;
    return p >= hot ? ' hot' : p >= warn ? ' warn' : '';
  }
  var STAT_NAMES = { cpu: 'CPU', ram: 'RAM', battery: 'Battery', disk: 'Disk', net: 'Network', clock: 'Clock' };

  // Drive: a live tile is a small dark widget, with a ring for anything that's a share of a whole.
  function driveTile(stat, label) {
    var val = '–', unit = '', pct = null, d;
    if (stat === 'clock') { d = new Date(); val = d.getHours() + ':' + two(d.getMinutes()); unit = DAYS[d.getDay()] + ' ' + d.getDate(); }
    else if (stat === 'cpu' && LS.cpu != null) { val = LS.cpu + '%'; pct = LS.cpu; }
    else if (stat === 'ram' && LS.ramUsed != null) { val = LS.ramUsed.toFixed(1); unit = 'GB'; pct = LS.ramTotal ? 100 * LS.ramUsed / LS.ramTotal : null; }
    else if (stat === 'battery' && LS.bat != null) { val = LS.bat + '%'; pct = LS.bat; if (LS.charging) unit = 'charging'; }
    else if (stat === 'battery' && LS.t) unit = 'none';
    else if (stat === 'disk' && LS.diskFree != null) { val = String(Math.round(LS.diskFree)); unit = 'GB free'; pct = LS.diskTotal ? 100 - 100 * LS.diskFree / LS.diskTotal : null; }
    else if (stat === 'net' && LS.down != null) { var r = rate(LS.down); val = r[0]; unit = r[1] + ' ↓'; }
    var ring = '';
    if (pct != null) {
      var c = 2 * Math.PI * 25, p = Math.max(0, Math.min(100, pct));
      ring = '<svg class="ring" viewBox="0 0 60 60" aria-hidden="true"><circle cx="30" cy="30" r="25"/><circle class="rv" cx="30" cy="30" r="25" stroke-dasharray="' + (c * p / 100).toFixed(1) + ' ' + c.toFixed(1) + '" transform="rotate(-90 30 30)"/></svg>';
    }
    return '<span class="dic dstt' + (ring ? ' rg' : '') + '">' + ring + '<b>' + val + '</b>' + (unit ? '<small>' + esc(unit) + '</small>' : '') + '</span>' +
      '<span class="lbl"><span>' + esc(label || STAT_NAMES[stat] || stat) + '</span></span>';
  }

  function tileHtml(stat, label) {
    if (drive()) return driveTile(stat, label);
    var head = '<span class="ll"><span>' + esc(label || STAT_NAMES[stat] || stat) + '</span>', val = '', foot = '';
    if (stat === 'clock') {
      var d = new Date();
      val = two(d.getHours()) + ':' + two(d.getMinutes());
      foot = '<span class="ls">' + DAYS[d.getDay()] + ' ' + d.getDate() + ' ' + MONTHS[d.getMonth()] + '</span>';
    } else if (stat === 'cpu') {
      val = LS.cpu == null ? '–' : LS.cpu + '<small>%</small>';
      var n = cpuHist.length, pts = cpuHist.map(function (v, i) { return (100 - (n - 1 - i) * 100 / 23).toFixed(1) + ',' + (15 - v * 0.14).toFixed(1); }).join(' ');
      foot = '<svg class="sp" viewBox="0 0 100 16" preserveAspectRatio="none">' + (cpuHist.length > 1 ? '<polyline points="' + pts + '"/>' : '') + '</svg>';
    } else if (stat === 'ram') {
      val = LS.ramUsed == null ? '–' : LS.ramUsed.toFixed(1) + '<small>/ ' + Math.round(LS.ramTotal) + ' GB</small>';
      foot = bar(LS.ramTotal ? 100 * LS.ramUsed / LS.ramTotal : 0);
    } else if (stat === 'battery') {
      if (LS.bat == null) { val = '–'; foot = '<span class="ls">' + (LS.t ? 'No battery' : '') + '</span>'; }
      else { val = LS.bat + '<small>%</small>'; foot = bar(LS.bat); if (LS.charging) head += '<span>⚡</span>'; }
    } else if (stat === 'disk') {
      head += '<span>free</span>';
      val = LS.diskFree == null ? '–' : Math.round(LS.diskFree) + '<small>GB</small>';
      foot = bar(LS.diskTotal ? 100 - 100 * LS.diskFree / LS.diskTotal : 0);
    } else if (stat === 'net') {
      var dn = rate(LS.down), up = rate(LS.up);
      head += '<span>↓</span>';
      val = dn[0] + '<small>' + dn[1] + '</small>';
      foot = '<span class="ls">↑ ' + up[0] + ' ' + up[1] + '</span>';
    }
    return head + '</span><span class="lv">' + val + '</span>' + foot;
  }
  // Updates tiles in place, so a finger already on a key isn't disturbed.
  function patchTiles(clockOnly) {
    var els = document.querySelectorAll('.t.lt');
    for (var i = 0; i < els.length; i++) {
      var el = els[i], stat = el.getAttribute('data-stat');
      if (clockOnly && stat !== 'clock') continue;
      el.innerHTML = tileHtml(stat, el.getAttribute('data-l'));
      el.className = el.className.replace(/ (warn|hot)\b/g, '') + tileLevel(stat);
    }
  }
  setInterval(function () { patchTiles(true); dockStatus(); if (dashShown()) renderDashQueue(); }, 10000);

  // ---------- rest screen ----------
  // A big keycap clock when the laptop is locked, asleep or unreachable, or nobody has touched the phone for
  // 10 minutes with nothing playing. One tap brings the deck back (that tap never presses a key).
  var R = { on: false, why: '', pc: 'on', lastTouch: Date.now(), offSince: 0, timer: 0 };
  var restEl = $('rest');
  var IDLE_MS = 10 * 60 * 1000;
  function noteTouch() { R.lastTouch = Date.now(); }
  document.addEventListener('touchstart', noteTouch, true);
  document.addEventListener('mousedown', noteTouch, true);

  function restShow(why) {
    R.why = why;
    var base = drive() ? 'rest drv' : 'rest';
    if (!R.on) { R.on = true; restEl.hidden = false; restEl.className = base; setTimeout(function () { restEl.className = base + ' in'; }, 20); }
    renderRest();
    clearInterval(R.timer);
    R.timer = setInterval(renderRest, 15000);
  }
  function restHide() {
    if (!R.on) return;
    R.on = false; R.why = '';
    clearInterval(R.timer);
    restEl.hidden = true;
    noteTouch();
  }
  // Called when something changes (laptop state, connection, music, Claude) and every 30 s.
  function restCheck() {
    var off = S.conn !== 'open' && R.offSince > 0; // R.offSince: when the connection dropped
    var laptop = S.conn === 'open' && R.pc !== 'on' ? R.pc : off && R.offSince && Date.now() - R.offSince > 30000 ? 'offline' : '';
    var idle = Date.now() - R.lastTouch > IDLE_MS && !(M.has && M.playing) && !C.inCall && CL.state !== 'waiting';
    if (R.on) {
      // Wake by itself when the reason goes away: unlocked, back online, music started, Claude asks something.
      if (R.why === 'idle' ? !idle : !laptop) restHide();
      else if (laptop && R.why !== laptop) restShow(laptop);
      return;
    }
    if (laptop && laptop !== R.dismissed) restShow(laptop);
    else if (idle) restShow('idle');
    if (!laptop) R.dismissed = '';
  }
  setInterval(restCheck, 30000);

  function renderRest() {
    if (!R.on) return;
    var d = new Date(), hh = two(d.getHours()), mm = two(d.getMinutes());
    var why = { locked: [ic('lock'), 'Laptop locked'], asleep: [ic('moon'), 'Laptop asleep'], offline: ['', 'Laptop offline · retrying'] }[R.why];
    var live = S.conn === 'open'; // offline: the song and Claude's state would be stale
    var cst = CL.linked ? CL.state : 'idle';
    // Drift a few points each minute so nothing sits in the same place for hours.
    var m = d.getHours() * 60 + d.getMinutes(), dx = ((m * 7) % 9) - 4, dy = ((m * 5) % 7) - 3;
    var song = live && M.has && M.title
      ? '<div class="rnp">' + (M.art ? '<img src="' + esc(M.art) + '" alt="">' : '') + '<div><b>' + esc(M.title) + '</b><span>' + esc(M.artist || M.album || '') + '</span></div></div>'
      : '<span></span>';
    var claude = live && S.claude && cst !== 'idle'
      ? '<span class="rcl ' + cst + '"><i></i>Claude ' + ({ working: 'working', waiting: 'needs you', done: 'done' }[cst] || cst) + '</span>' : '';
    if (drive()) {
      // Drive: a lock-screen clock, big and rounded, on the album art's colours when something's playing.
      restEl.style.background = '';
      if (live && M.has && M.art) artColors(M.art, function (c) {
        restEl.style.background = 'radial-gradient(80% 100% at 15% 0%,' + c[0] + ',transparent 70%),radial-gradient(70% 90% at 85% 100%,' + c[1] + ',transparent 70%),#050506';
      });
      restEl.innerHTML = '<div class="rin" style="transform:translate(' + dx + 'px,' + dy + 'px)">' +
        '<div class="rdate">' + DAYS_LONG[d.getDay()] + ', ' + d.getDate() + ' ' + MONTHS_LONG[d.getMonth()] + '</div>' +
        '<div class="rbig">' + d.getHours() + ':' + mm + '</div>' +
        (why ? '<div class="rwhy">' + why[0] + esc(why[1]) + '</div>' : '<div class="rwhy"></div>') +
        '<div class="rbot">' + song + claude + '</div></div>';
      return;
    }
    restEl.style.background = '';
    restEl.innerHTML = '<div class="rin" style="transform:translate(' + dx + 'px,' + dy + 'px)">' +
      '<div class="rtop"><span class="rdate">' + DAYS_LONG[d.getDay()] + ' ' + d.getDate() + ' ' + MONTHS_LONG[d.getMonth()] + '</span>' +
      (why ? '<span class="rwhy">' + why[0] + esc(why[1]) + '</span>' : '') + '</div>' +
      '<div class="rkc"><b class="ka">' + hh[0] + '</b><b class="kb">' + hh[1] + '</b><span class="rcol"><i></i><i></i></span><b class="kc">' + mm[0] + '</b><b class="kd">' + mm[1] + '</b></div>' +
      '<div class="rbot">' + song + claude + '</div></div>';
  }
  var DAYS_LONG = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
  var MONTHS_LONG = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'];

  function restTap(e) {
    e.preventDefault(); e.stopPropagation();
    if (R.why !== 'idle') R.dismissed = R.why; // stay on the deck until the laptop's state changes again
    restHide();
  }
  restEl.addEventListener('touchend', restTap);
  restEl.addEventListener('mouseup', function (e) { if (!e.sourceCapabilities || !e.sourceCapabilities.firesTouchEvents) restTap(e); });
  restEl.addEventListener('touchstart', function (e) { e.preventDefault(); }, { passive: false });

  // ---------- automatic pages ----------
  // A page can show itself during a Teams call ("call") or when an app comes to the front on the laptop ("apps").
  // Only changes move the phone, so a page you pick by hand stays until the next change.
  var AP = { app: '', beforeCall: -1, auto: -1 };
  function pageFor(test) { for (var i = 0; i < S.pages.length; i++) if (test(S.pages[i])) return i; return -1; }
  function autoGo(n) {
    if (n < 0 || n >= S.pages.length) return;
    if (n !== S.page) switchPage(n, n > S.page ? 1 : -1);
    AP.auto = n;
    renderTabs();
  }
  function onCallChange() {
    var callPage = pageFor(function (p) { return p.call; });
    if (callPage < 0) return;
    if (C.inCall) {
      AP.beforeCall = S.page === callPage ? -1 : S.page;
      autoGo(callPage);
    } else if (S.page === callPage && AP.auto === callPage) {
      // Back to where you were, unless the app in front has its own page.
      var appPage = appPageFor(AP.app);
      if (appPage >= 0) autoGo(appPage);
      else if (AP.beforeCall >= 0) { switchPage(AP.beforeCall, AP.beforeCall > S.page ? 1 : -1); AP.auto = -1; renderTabs(); }
      AP.beforeCall = -1;
    }
  }
  function appPageFor(app) {
    app = (app || '').toLowerCase();
    if (!app) return -1;
    return pageFor(function (p) { return p.apps && p.apps.some(function (a) { return a.toLowerCase() === app; }); });
  }
  function onFocus(app) {
    if (app === AP.app) return;
    AP.app = app;
    if (GM.active) return;
    if (C.inCall && pageFor(function (p) { return p.call; }) >= 0) return; // a call beats an app
    var n = appPageFor(app);
    if (n >= 0) autoGo(n);
  }

  // ---------- pages ----------
  function switchPage(n, dir) {
    AP.auto = -1; // a page picked by hand; autoGo marks its own switches afterwards
    if (n < 0 || n >= S.pages.length || n === S.page) { springBack(); return; }
    S.page = n;
    store('pd.page', String(n));
    renderTabs();
    if (drive()) { toast(S.pages[n].name); if (D.view !== 'home') setView('home'); }
    var g = $('grid');
    g.style.transition = 'transform .12s ease-in, opacity .12s ease-in';
    g.style.transform = 'translateX(' + (-dir * 70) + 'px)';
    g.style.opacity = '0';
    setTimeout(function () {
      renderGrid();
      g.style.transition = 'none';
      g.style.transform = 'translateX(' + (dir * 70) + 'px)';
      void g.offsetWidth;
      g.style.transition = 'transform .2s ease-out, opacity .2s ease-out';
      g.style.transform = '';
      g.style.opacity = '';
    }, 120);
  }
  function springBack() {
    var g = $('grid');
    if (!g) return;
    g.style.transition = 'transform .2s ease-out';
    g.style.transform = '';
  }

  // ---------- sound ----------
  var AC = null;
  function unlockAudio() {
    if (!S.clickSound) return;
    try {
      if (!AC) AC = new (window.AudioContext || window.webkitAudioContext)();
      if (AC.state === 'suspended') AC.resume();
    } catch (e) { }
  }
  function click() {
    if (!S.clickSound || !AC) return;
    try {
      var t = AC.currentTime, o = AC.createOscillator(), g = AC.createGain();
      if (drive()) {
        // Drive: a soft glassy tick instead of a keyboard click.
        o.type = 'sine';
        o.frequency.setValueAtTime(1600, t);
        o.frequency.exponentialRampToValueAtTime(900, t + 0.02);
        g.gain.setValueAtTime(0.06, t);
        g.gain.exponentialRampToValueAtTime(0.0001, t + 0.03);
      } else {
        o.type = 'square';
        o.frequency.setValueAtTime(2400, t);
        o.frequency.exponentialRampToValueAtTime(320, t + 0.025);
        g.gain.setValueAtTime(0.05, t);
        g.gain.exponentialRampToValueAtTime(0.0001, t + 0.035);
      }
      o.connect(g); g.connect(AC.destination);
      o.start(t); o.stop(t + 0.04);
    } catch (e) { }
  }

  // ---------- volume fader ----------
  var volLastSent = 0, volTimer = 0;
  function faderAt(f, x) {
    var r = f.getBoundingClientRect();
    var inset = 7 * (r.width / f.offsetWidth); // the cap's half-width, in screen pixels
    return Math.max(0, Math.min(1, (x - r.left - inset) / (r.width - 2 * inset)));
  }
  function sendVolume(final) {
    clearTimeout(volTimer);
    var wait = 60 - (Date.now() - volLastSent);
    if (final || wait <= 0) { volLastSent = Date.now(); send({ t: 'vol', v: Math.round(V.v * 1000) / 1000 }); }
    else volTimer = setTimeout(function () { sendVolume(true); }, wait);
  }

  // ---------- theme picker ----------
  // The Theme key opens it. Each phone keeps its own pick; the look changes behind the sheet as you tap.
  var THEME_NAMES = { light: 'Keycaps Light', dark: 'Keycaps Dark', drive: 'Drive', 'drive-dark': 'Drive Dark' };
  var THEME_SUBS = { light: 'Grey aluminium', dark: 'Keys shade row by row', drive: 'Glass dock, album-art colours', 'drive-dark': 'The same, for night' };
  function openPicker() {
    tp.innerHTML = '<div class="tps" role="dialog" aria-label="Theme"><div class="tph"><h2>Theme</h2><button data-tpx="1">Done</button></div><div class="tpc">' +
      THEMES.map(function (t) {
        var mini = isDrive(t)
          ? '<i class="pdk"></i><span class="pgd">' + new Array(13).join('<i></i>') + '</span>'
          : '<i class="ppl"></i><span class="pgd">' + new Array(13).join('<i></i>') + '</span>';
        return '<button class="tpo' + (t === S.theme ? ' on' : '') + '" data-theme="' + t + '" aria-pressed="' + (t === S.theme) + '">' +
          '<span class="pv pv-' + t + '">' + mini + '</span><b>' + THEME_NAMES[t] + '</b><small>' + THEME_SUBS[t] + '</small></button>';
      }).join('') + '</div><p>Each phone remembers its own pick.</p></div>';
    tp.hidden = false;
  }
  function closePicker() { tp.hidden = true; }
  function pickTheme(t) {
    store('pd.themeOverride', t);
    applyTheme(t);
    renderGrid();
    all('.tpo').forEach(function (b) { var on = b.getAttribute('data-theme') === t; b.classList.toggle('on', on); b.setAttribute('aria-pressed', on); });
  }

  // ---------- keyboard sheet ----------
  txt.value = store('pd.draft') || '';
  txt.addEventListener('input', function () { store('pd.draft', txt.value); });

  function openSheet() {
    ov.hidden = false;
    txt.focus(); // must run inside a touch handler, or iOS won't show the keyboard
  }
  function closeSheet() {
    txt.blur();
    ov.hidden = true;
  }
  function sendText(mode) {
    var text = txt.value;
    if (!text) { toast('Nothing to send'); return; }
    if (!send({ t: 'type', cmd: mode, text: text })) { toast('Laptop offline'); return; }
    txt.value = ''; store('pd.draft', '');
    closeSheet();
  }

  // ---------- grid gestures: tap a key, or swipe sideways to change page ----------
  // Keys act when the finger lifts, so a swipe never presses one. On the phone this runs on touch events,
  // which iOS 15 handles more reliably than pointer events for swipes; the mouse uses pointer events.
  var G = null;

  function gStart(id, x, y, target) {
    var k = closest(target, 'button.t');
    G = { id: id, x: x, y: y, key: k && !k.disabled ? k : null, swiping: false, repeat: 0, repeated: false };
    unlockAudio();
    if (G.key) { G.key.classList.add('pr'); click(); }
    // Numpad backspace repeats while held.
    if (G.key && G.key.getAttribute('data-vk') === 'Back') {
      var g = G;
      g.repeat = setTimeout(function tick() {
        if (G !== g || g.swiping) return;
        g.repeated = true;
        send({ t: 'vk', k: 'Back' });
        g.repeat = setTimeout(tick, 70);
      }, 400);
    }
  }
  function gMove(x, y) {
    var dx = (x - G.x) / scale, dy = (y - G.y) / scale;
    if (!G.swiping && Math.abs(dx) > 10 && Math.abs(dx) > Math.abs(dy)) {
      G.swiping = true;
      if (G.key) G.key.classList.remove('pr');
    }
    if (G.swiping) {
      var atEdge = (dx > 0 && S.page === 0) || (dx < 0 && S.page === S.pages.length - 1);
      var g = $('grid');
      g.style.transition = 'none';
      g.style.transform = 'translateX(' + (atEdge ? dx * 0.2 : dx * 0.6) + 'px)';
    }
  }
  /** Returns true if a key was activated. */
  function gEnd(x, cancelled) {
    var g = G;
    G = null;
    if (!g) return false;
    clearTimeout(g.repeat);
    if (g.swiping) {
      var dx = (x - g.x) / scale;
      if (!cancelled && Math.abs(dx) > 45) switchPage(S.page + (dx < 0 ? 1 : -1), dx < 0 ? 1 : -1);
      else springBack();
      return false;
    }
    if (!g.key) { if (DK.edit && !cancelled) dockEdit(false); return false; }
    g.key.classList.remove('pr');
    if (cancelled) return false;
    if (DK.edit) {
      var pk = findKey(g.key.getAttribute('data-b'));
      if (pk && pk.kind !== 'stat') dockPin(pk);
      return true;
    }
    var vk = g.key.getAttribute('data-vk');
    if (vk) {
      if (!(vk === 'Back' && g.repeated) && !send({ t: 'vk', k: vk })) toast('Laptop offline');
      return true;
    }
    if (g.key.getAttribute('data-kind') === 'type') { if (!g.key.classList.contains('off')) openSheet(); }
    else if (g.key.getAttribute('data-kind') === 'theme') openPicker();
    else if (!send({ t: 'press', id: g.key.getAttribute('data-b') })) toast('Laptop offline');
    return true;
  }
  function touchById(list, id) { for (var i = 0; i < list.length; i++) if (list[i].identifier === id) return list[i]; return null; }

  ui.addEventListener('touchstart', function (e) {
    if (G || !closest(e.target, '.gridwrap')) return;
    var t = e.changedTouches[0];
    gStart(t.identifier, t.clientX, t.clientY, e.target);
  }, { passive: true });
  document.addEventListener('touchmove', function (e) {
    if (G) { var t = touchById(e.changedTouches, G.id); if (t) gMove(t.clientX, t.clientY); }
    // Stop iOS from scrolling or bouncing the page, except in the text box and the queue list.
    if (e.target !== txt && !closest(e.target, '.qlist') && !closest(e.target, '.tabs')) e.preventDefault();
  }, { passive: false });
  document.addEventListener('touchend', function (e) {
    if (!G) return;
    var t = touchById(e.changedTouches, G.id);
    if (!t) return;
    gEnd(t.clientX, false);
    e.preventDefault(); // no delayed click afterwards; it could land on a sheet that just opened
  }, { passive: false });
  document.addEventListener('touchcancel', function (e) {
    if (G && touchById(e.changedTouches, G.id)) gEnd(G.x, true);
  });

  // ---------- everything else ----------
  stage.addEventListener('pointerdown', function (e) {
    var target = e.target;
    unlockAudio();

    if (closest(target, '.gridwrap')) {
      if (e.pointerType !== 'touch') gStart(e.pointerId, e.clientX, e.clientY, target); // touch goes through touchstart
      return;
    }
    if (target === txt) return;
    if (target === ov) { closeSheet(); return; }
    var sheetKey = closest(target, '[data-s]');
    if (sheetKey) {
      e.preventDefault(); // keep the textarea focused until we decide
      sheetKey.classList.add('pr'); click();
      var s = sheetKey.getAttribute('data-s');
      if (s === 'close') closeSheet(); else sendText(s);
      return;
    }

    var fader = closest(target, '.fader');
    if (fader && V.known) {
      V.dragging = fader;
      V.v = faderAt(fader, e.clientX); updateFaders(); sendVolume(false);
      return;
    }

    var scrub = closest(target, '.scrub');
    if (scrub && M.has && M.dur > 0) {
      // Drag to scrub; the song jumps once, when the finger lifts.
      SK = { track: scrub.querySelector('.track'), ms: 0 };
      scrub.classList.add('drag');
      seekMove(e.clientX);
      return;
    }

    if (closest(target, '.dock')) { dockDown(e); return; }
    if (closest(target, '[data-dkd]')) { click(); dockEdit(false); return; }
    if (closest(target, '[data-dka]')) {
      var dc = dockCfg(); dc.apps = dc.apps === false;
      if (dockSend('apps')) { renderDockEdit(); renderDockApps(); } else dc.apps = !dc.apps;
      return;
    }
    var dkm = closest(target, '[data-dkm]');
    if (dkm) {
      var dc2 = dockCfg(), was = dc2.max; dc2.max = +dkm.getAttribute('data-dkm');
      if (dockSend('apps')) { renderDockEdit(); renderDockApps(); } else dc2.max = was;
      return;
    }
    if (DK.edit && closest(target, '.dmain') && !closest(target, '.dedb')) { dockEdit(false); return; }
    if (closest(target, '[data-x]')) { click(); openExpanded(); return; }
    if (closest(target, '[data-xv]')) {
      click();
      D.vol = !D.vol; Q.dq = false;
      xp.classList.toggle('von', D.vol); xp.classList.remove('qon');
      all('[data-xv]').forEach(function (b) { b.classList.toggle('on', D.vol); });
      all('[data-qt]').forEach(function (b) { b.classList.remove('on'); });
      return;
    }
    if (target === tp || closest(target, '[data-tpx]')) { click(); closePicker(); return; }
    var pick = closest(target, '[data-theme]');
    if (pick) { click(); pickTheme(pick.getAttribute('data-theme')); return; }

    var t = closest(target, 'button');
    if (!t || t.disabled) return;
    if (t.hasAttribute('data-qt')) { t.classList.add('pr'); click(); toggleQueue(); return; }
    if (t.hasAttribute('data-xclose')) { t.classList.add('pr'); click(); closeExpanded(); return; }
    if (t.hasAttribute('data-p')) {
      // Switch when the finger lifts without moving, so scrolling the tab row doesn't change the page.
      tabTap = { tab: t, id: e.pointerId, x: e.clientX };
      return;
    }
    var spk = t.getAttribute('data-sp');
    if (spk) {
      t.classList.add('pr'); click();
      // Change it on screen right away; Spotify's answer corrects it a moment later.
      if (spk === 'shuffle') { Q.shuffle = !Q.shuffle; send({ t: 'sp', cmd: 'shuffle', on: Q.shuffle }); }
      else if (spk === 'repeat') { Q.repeat = Q.repeat === 'off' ? 'context' : Q.repeat === 'context' ? 'track' : 'off'; send({ t: 'sp', cmd: 'repeat', text: Q.repeat }); }
      else if (spk === 'like') { Q.liked = !Q.liked; send({ t: 'sp', cmd: 'like', on: Q.liked }); }
      renderSpControls();
      return;
    }
    var media = t.getAttribute('data-m');
    if (media) {
      t.classList.add('pr'); click();
      if (media === 'toggle' && M.has) {
        // Flip the icon right away; the laptop confirms a moment later.
        M.pos = currentPos(); M.at = Date.now(); M.playing = !M.playing;
        all('[data-m="toggle"]').forEach(function (b) { b.innerHTML = tic(M.playing ? 'pause' : 'play'); });
        // The bars and the source icon follow too; the laptop's answer won't redraw them since nothing "changed".
        all('.src .eq, .src .sico, .src > i').forEach(function (el) { el.classList.toggle('on', M.playing); });
        syncTicker();
      }
      if (!send({ t: 'media', cmd: media })) toast('Laptop offline');
    }
  });

  function queueTap(e) {
    var row = closest(e.target, '.qi.tap');
    if (!row || Q.jumping >= 0) return;
    var i = +row.getAttribute('data-q');
    Q.jumping = i; click(); renderQueue();
    if (!send({ t: 'sp', cmd: 'skip', v: i + 1 })) { Q.jumping = -1; renderQueue(); }
  }
  xp.addEventListener('click', queueTap);
  ui.addEventListener('click', queueTap);

  // ---------- seek bar ----------
  var SK = null;
  function seekMove(x) {
    var r = SK.track.getBoundingClientRect();
    SK.ms = Math.round(Math.max(0, Math.min(1, (x - r.left) / r.width)) * M.dur);
    updateProgress();
  }
  function seekEnd(cancelled) {
    var sk = SK;
    SK = null;
    all('.scrub.drag').forEach(function (s) { s.classList.remove('drag'); });
    if (!sk) return;
    if (!cancelled && M.has && M.dur > 0) { M.pos = sk.ms; M.at = Date.now(); send({ t: 'seek', ms: sk.ms }); }
    updateProgress();
  }

  document.addEventListener('pointermove', function (e) {
    if (SK) { seekMove(e.clientX); return; }
    if (V.dragging) { V.v = faderAt(V.dragging, e.clientX); updateFaders(); sendVolume(false); return; }
    if (G && e.pointerType !== 'touch' && e.pointerId === G.id) gMove(e.clientX, e.clientY);
    var h = DK.hold;
    if (h && e.pointerId === h.id && Math.abs(e.clientX - h.x) + Math.abs(e.clientY - h.y) > 12 * scale) { clearTimeout(h.t); DK.hold = null; }
  });
  function release(cancelled) {
    if (SK) seekEnd(cancelled === true);
    all('.pr').forEach(function (b) { b.classList.remove('pr'); });
    if (V.dragging) { V.dragging = null; sendVolume(true); }
  }
  var tabTap = null;
  document.addEventListener('pointerup', function (e) {
    if (tabTap && e.pointerId === tabTap.id) {
      var tt = tabTap; tabTap = null;
      if (Math.abs(e.clientX - tt.x) < 10 && closest(e.target, '[data-p]') === tt.tab) {
        var n = +tt.tab.getAttribute('data-p');
        click();
        switchPage(n, n > S.page ? 1 : -1);
      }
    }
    if (G && e.pointerType !== 'touch' && e.pointerId === G.id) gEnd(e.clientX, false);
    var h = DK.hold;
    if (h && e.pointerId === h.id) { clearTimeout(h.t); DK.hold = null; if (!h.fired) dockTap(h.el); }
    release();
  });
  document.addEventListener('pointercancel', function (e) {
    if (G && e.pointerType !== 'touch' && e.pointerId === G.id) gEnd(e.clientX, true);
    if (DK.hold && e.pointerId === DK.hold.id) { clearTimeout(DK.hold.t); DK.hold = null; }
    release(true);
  });

  // A cover that fails to load falls back to the note glyph instead of a broken image.
  stage.addEventListener('error', function (e) {
    var img = e.target;
    if (!img || img.tagName !== 'IMG') return;
    var box = img.parentNode;
    if (box && (box.className === 'art' || box.className === 'xart')) { box.className += ' off'; box.innerHTML = ic('note'); }
    else img.style.visibility = 'hidden';
  }, true);

  // ---------- layout ----------
  // The layout is designed at 667 x 375 points (iPhone 6s). Other screen shapes stretch it instead of showing empty
  // bands: up to 1000 points wide (tall phones, or Android with Chrome's address bar showing), or 600 tall (iPads,
  // foldables). The notch, Dynamic Island and home-bar areas are left free.
  var safe = document.createElement('div');
  safe.style.cssText = 'position:fixed;left:0;top:0;visibility:hidden;pointer-events:none;' +
    'padding:env(safe-area-inset-top) env(safe-area-inset-right) env(safe-area-inset-bottom) env(safe-area-inset-left)';
  document.body.appendChild(safe);
  function fit() {
    var cs = getComputedStyle(safe);
    var l = parseFloat(cs.paddingLeft) || 0, r = parseFloat(cs.paddingRight) || 0, t = parseFloat(cs.paddingTop) || 0, b = parseFloat(cs.paddingBottom) || 0;
    var W = window.innerWidth - l - r, H = window.innerHeight - t - b;
    // Wider than the iPhone 6s: a wider layout. Taller (tablets): a taller one, so keys and cards fill the screen.
    var w = Math.round(Math.max(667, Math.min(1000, 375 * W / H)));
    var h = Math.round(Math.max(375, Math.min(600, 667 * H / W)));
    scale = Math.min(W / w, H / h);
    // The stage itself fills the screen; the w x h layout box sits inside the safe areas, centred in what's left.
    var SW = window.innerWidth / scale, SH = window.innerHeight / scale;
    var pl = (W / scale - w) / 2, pt = (H / scale - h) / 2;
    var sl = l / scale, sr = r / scale, st = t / scale, sb = b / scale;
    var box = { it: st + pt, il: sl + pl, ir: SW - sl - pl - w, ib: SH - st - pt - h };
    // Drive: a phone with a notch or Dynamic Island reports the same safe gap on both sides in landscape, but only one
    // side has the island (window.orientation 90: the top of the phone is on the left). The dock moves out into the
    // free side, 12 points from the edge and rounded like the screen's corners; the cards widen into the space it left.
    var notch = sl > 20 || sr > 20, islL = notch && window.orientation === 90, islR = notch && window.orientation === -90;
    var dkl = notch ? (islL ? box.il : pl + 12) : box.il + 6;
    var dkt = notch ? 12 : box.it + 6, dkb = notch ? 12 : box.ib + 6;
    var dmr = notch && islL ? pl + 14 : box.ir;
    if (notch && !islL && !islR) dkl = box.il; // no orientation (Android): keep clear of both sides
    var vars = { it: box.it, ir: box.ir, ib: box.ib, il: box.il, dkl: dkl, dkt: dkt, dkb: dkb, dkr: notch ? 31 : 26,
      dml: dkl + 68, dmr: dmr, dmt: box.it, dmb: box.ib };
    for (var n in vars) stage.style.setProperty('--' + n, vars[n].toFixed(2) + 'px');
    GLS.dock = [dkl, dkt, 62, SH - dkt - dkb, notch ? 31 : 26];
    stage.style.width = SW + 'px';
    stage.style.height = SH + 'px';
    document.body.classList.toggle('tallscr', h >= 460);
    document.body.classList.toggle('widescr', SW - vars.dml - dmr >= 686);
    stage.style.transform = 'translate(-50%,-50%) scale(' + scale + ')';
    glassDraw();
    if (drive()) { renderDockApps(); renderMusic(); } // as many open apps as the dock's new height holds; the title's scroll
  }
  window.addEventListener('resize', fit);
  window.addEventListener('orientationchange', function () { setTimeout(fit, 250); });

  // ---------- Android: full screen on the first tap ----------
  // Android only opens a home-screen site full screen when it's on https, and CapDeck is plain http on the Wi-Fi.
  // So a hint covers the deck until a tap: the tap goes full screen and locks landscape, and never presses a key.
  // Leaving the app ends full screen; the hint comes back for the next tap.
  var fs = $('fs'), fsOff = false;
  var fsWanted = /Android/i.test(navigator.userAgent) && !!document.documentElement.requestFullscreen &&
    !(window.matchMedia && matchMedia('(display-mode: fullscreen)').matches);
  function fsShow() { fs.hidden = fsOff || !fsWanted || !!document.fullscreenElement; }
  fs.addEventListener('click', function () {
    var p;
    try { p = document.documentElement.requestFullscreen({ navigationUI: 'hide' }); } catch (e) { p = null; }
    if (!p || !p.then) { fsOff = true; fsShow(); return; }
    p.then(function () {
      if (screen.orientation && screen.orientation.lock) screen.orientation.lock('landscape').catch(function () { });
    }, function () { fsOff = true; fsShow(); }); // the phone said no: don't keep asking
    fs.hidden = true;
  });
  document.addEventListener('fullscreenchange', function () { fsShow(); setTimeout(fit, 100); });
  fsShow();
  document.addEventListener('visibilitychange', function () {
    if (document.visibilityState !== 'visible') { clearInterval(ticker); return; }
    syncTicker();
    if (!ws || ws.readyState > 1) { retry = 0; connect(); }
  });

  render();
  fit();
  connect();
})();
