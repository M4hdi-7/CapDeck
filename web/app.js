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
    queue: '<path d="M4 6h12M4 12h12M4 18h8M18 15v6l4-3z"/>'
  };

  function ic(name) {
    var p = GLYPH[name];
    return p ? '<svg viewBox="0 0 24 24" class="ic" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">' + p + '</svg>' : '';
  }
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

  var S = { pages: [], page: +(store('pd.page') || 0), running: {}, conn: 'connecting', host: '', msg: null, clickSound: true, denied: false, theme: store('pd.theme') || 'light' };

  // Theme: "light" (grey aluminium) or "dark" (black case, keys shading darker row by row). deck.json sets it;
  // the Theme key overrides it on this phone. Applied before the first render, so there's no flash.
  function applyTheme(t) {
    S.theme = t === 'dark' ? 'dark' : 'light';
    document.documentElement.className = S.theme === 'dark' ? 'dark' : '';
    store('pd.theme', S.theme);
  }
  var themeOverride = store('pd.themeOverride');
  applyTheme(themeOverride || S.theme);
  var M = { has: false, app: '', icon: '', theme: '', title: '', artist: '', album: '', playing: false, pos: 0, dur: 0, at: 0, art: null, canPrev: false, canNext: false };
  var V = { v: 0.5, target: '', known: false, dragging: null };
  var C = { known: false, inCall: false, muted: false };
  var GM = { active: false, mode: 'auto' };
  var LS = {}, cpuHist = [], viewSent = null; // live tiles: latest numbers from the laptop, CPU history for the sparkline
  var Q = { open: false, loaded: false, spotify: false, configured: false, connected: false, items: [] };
  var stage = $('stage'), ui = $('ui'), ov = $('ov'), txt = $('txt'), xp = $('xp');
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
      applyTheme(store('pd.themeOverride') || m.theme);
      if (S.page >= S.pages.length) S.page = 0;
      renderStatus(); renderTabs(); renderGrid();
    } else if (m.t === 'running') {
      S.running = {};
      (m.ids || []).forEach(function (id) { S.running[id] = 1; });
      renderGrid();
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
      renderGrid(); renderStatus();
    } else if (m.t === 'game') {
      GM.active = !!m.active; GM.mode = m.mode || 'auto';
      renderGrid(); renderStatus();
    } else if (m.t === 'claude') {
      onClaude(m);
      if (R.on) { restCheck(); renderRest(); }
    } else if (m.t === 'queue') {
      Q.loaded = true; Q.spotify = !!m.spotify; Q.configured = !!m.configured; Q.connected = !!m.connected; Q.items = m.items || [];
      Q.control = !!m.control; Q.shuffle = !!m.shuffle; Q.repeat = m.repeat || 'off'; Q.liked = !!m.liked; Q.jumping = -1;
      renderQueue(); renderSpControls();
    } else if (m.t === 'pc') {
      R.pc = m.state || 'on';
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
    if (Q.open && oldTrack !== M.title + '|' + M.artist) send({ t: 'queue' });
    syncTicker();
  }

  function send(obj) {
    if (ws && ws.readyState === 1) { ws.send(JSON.stringify(obj)); return true; }
    return false;
  }

  // ---------- rendering ----------
  function render() {
    ui.innerHTML =
      '<div class="side"><section class="mus" id="mus"></section><section class="cl" id="cl"></section></div>' +
      '<div class="rt"><div class="trow"><div class="isl" id="isl"></div><nav class="tabs" id="tabs"></nav></div><div class="gridwrap"><div class="grid" id="grid"></div></div></div>';
    renderMusic(); renderClaude(); renderStatus(); renderTabs(); renderGrid();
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
    return '<div class="scrub' + (M.has && M.dur > 0 ? ' live' : '') + '"><div class="track"><i class="pbar"></i></div><div class="times"><span class="ppos"></span><span class="prem"></span></div></div>';
  }

  function controlsHtml() {
    return '<div class="mctl"><button data-m="prev" aria-label="Previous"' + (M.has && M.canPrev ? '' : ' disabled') + '>' + ic('prev') + '</button>' +
      '<button class="pp" data-m="toggle" aria-label="Play or pause">' + ic(M.playing ? 'pause' : 'play') + '</button>' +
      '<button data-m="next" aria-label="Next"' + (M.has && M.canNext ? '' : ' disabled') + '>' + ic('next') + '</button></div>' +
      '<div class="mvol"><span class="vt"></span><div class="fader"><div class="slot"><i class="vfill"></i></div><div class="cap"></div></div>' + ic('vhi') + '</div>';
  }

  function renderMusic() {
    stage.className = M.has && M.theme ? 'th-' + M.theme : '';
    var el = $('mus');
    if (!el) return;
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
    Q.open = true; Q.loaded = false;
    renderExpanded();
    xp.hidden = false;
    send({ t: 'queue' });
  }
  function closeExpanded() { Q.open = false; xp.hidden = true; }

  // Big player: the cover's colours glow behind a large cover, the song, the transport and Up next.
  function renderExpanded() {
    var sp = M.theme === 'spotify';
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
      '<button class="xk" data-m="prev" aria-label="Previous"' + (M.has && M.canPrev ? '' : ' disabled') + '>' + ic('prev') + '</button>' +
      '<button class="xk pp" data-m="toggle" aria-label="Play or pause">' + ic(M.playing ? 'pause' : 'play') + '</button>' +
      '<button class="xk" data-m="next" aria-label="Next"' + (M.has && M.canNext ? '' : ' disabled') + '>' + ic('next') + '</button>' +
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
    var src = M.has && M.art;
    var paint = function (c) {
      el.style.background = 'radial-gradient(65% 85% at 8% 0%,' + c[0] + ',transparent 72%),radial-gradient(55% 75% at 38% 100%,' + c[1] +
        ',transparent 72%),radial-gradient(50% 70% at 95% 8%,' + c[2] + ',transparent 72%),#0b0b0c';
    };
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
    var show = !queueShown();
    store('pd.queue', show ? 'on' : 'off');
    xp.classList.toggle('qoff', !show);
    all('[data-qt]').forEach(function (b) { b.classList.toggle('on', show); });
  }

  function renderQueue() {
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
    var show = M.has && M.dur > 0, p = currentPos();
    all('.pbar').forEach(function (b) { b.style.width = show ? (p / M.dur * 100) + '%' : '0'; });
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
    if (prev !== CL.state && (CL.state === 'waiting' || (CL.state === 'done' && prev === 'working'))) chime(CL.state);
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

  function renderClaude() {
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
      return '<button data-p="' + i + '" aria-pressed="' + (i === S.page) + '"' + (i === S.page && AP.auto === i ? ' class="auto"' : '') + '>' + esc(p.name) + '</button>';
    }).join('');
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

  function renderGrid() {
    var el = $('grid');
    if (!el) return;
    var page = S.pages[S.page];
    var off = S.conn !== 'open';
    if (page && page.type === 'numpad') { renderNumpad(el, off); return; }
    el.className = 'grid';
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
      if (b.kind === 'theme') label = S.theme === 'dark' ? 'Dark' : 'Light';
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
    var need = buttons.some(function (b) { return b && b.kind === 'stat' && b.stat !== 'clock'; });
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
  function tileHtml(stat, label) {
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
  setInterval(function () { patchTiles(true); }, 10000);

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
    if (!R.on) { R.on = true; restEl.hidden = false; restEl.className = 'rest'; setTimeout(function () { restEl.className = 'rest in'; }, 20); }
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
    var claude = live && cst !== 'idle'
      ? '<span class="rcl ' + cst + '"><i></i>Claude ' + ({ working: 'working', waiting: 'needs you', done: 'done' }[cst] || cst) + '</span>' : '';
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
      o.type = 'square';
      o.frequency.setValueAtTime(2400, t);
      o.frequency.exponentialRampToValueAtTime(320, t + 0.025);
      g.gain.setValueAtTime(0.05, t);
      g.gain.exponentialRampToValueAtTime(0.0001, t + 0.035);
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
    if (!g.key) return false;
    g.key.classList.remove('pr');
    if (cancelled) return false;
    var vk = g.key.getAttribute('data-vk');
    if (vk) {
      if (!(vk === 'Back' && g.repeated) && !send({ t: 'vk', k: vk })) toast('Laptop offline');
      return true;
    }
    if (g.key.getAttribute('data-kind') === 'type') { if (!g.key.classList.contains('off')) openSheet(); }
    else if (g.key.getAttribute('data-kind') === 'theme') {
      store('pd.themeOverride', S.theme === 'dark' ? 'light' : 'dark');
      applyTheme(store('pd.themeOverride'));
      renderGrid();
    }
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
      var r = scrub.getBoundingClientRect();
      var ms = Math.round(Math.max(0, Math.min(1, (e.clientX - r.left) / r.width)) * M.dur);
      M.pos = ms; M.at = Date.now(); updateProgress();
      send({ t: 'seek', ms: ms });
      return;
    }

    if (closest(target, '[data-x]')) { click(); openExpanded(); return; }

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
        all('[data-m="toggle"]').forEach(function (b) { b.innerHTML = ic(M.playing ? 'pause' : 'play'); });
        // The bars and the source icon follow too; the laptop's answer won't redraw them since nothing "changed".
        all('.src .eq, .src .sico, .src > i').forEach(function (el) { el.classList.toggle('on', M.playing); });
        syncTicker();
      }
      if (!send({ t: 'media', cmd: media })) toast('Laptop offline');
    }
  });

  xp.addEventListener('click', function (e) {
    var row = closest(e.target, '.qi.tap');
    if (!row || Q.jumping >= 0) return;
    var i = +row.getAttribute('data-q');
    Q.jumping = i; click(); renderQueue();
    if (!send({ t: 'sp', cmd: 'skip', v: i + 1 })) { Q.jumping = -1; renderQueue(); }
  });

  document.addEventListener('pointermove', function (e) {
    if (V.dragging) { V.v = faderAt(V.dragging, e.clientX); updateFaders(); sendVolume(false); return; }
    if (G && e.pointerType !== 'touch' && e.pointerId === G.id) gMove(e.clientX, e.clientY);
  });
  function release() {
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
    release();
  });
  document.addEventListener('pointercancel', function (e) {
    if (G && e.pointerType !== 'touch' && e.pointerId === G.id) gEnd(e.clientX, true);
    release();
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
    stage.style.width = w + 'px';
    stage.style.height = h + 'px';
    document.body.classList.toggle('tallscr', h >= 460);
    stage.style.transform = 'translate(-50%,-50%) translate(' + (l - r) / 2 + 'px,' + (t - b) / 2 + 'px) scale(' + scale + ')';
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
