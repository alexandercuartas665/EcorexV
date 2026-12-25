/* Sugerencias en el enlace publico de una maqueta (ADR-0261). Corre en el marco /mq/{token}: la maqueta va en un iframe
   del mismo enlace y aqui se le inyecta el mismo agente del editor (js/maqueta-agente.js) para elegir un elemento y
   capturarlo. Lo que escriben otros visitantes se pinta SIEMPRE con textContent. Solo ASCII (tildes con escapes). */
(function () {
  'use strict';
  var base = document.body.getAttribute('data-base');
  var entry = document.body.getAttribute('data-entry');
  var api = base + '_ecx/sugerencias';
  var AUTHOR_KEY = 'ecx.mq.autor';
  var MAX_CAPTURE = 1400 * 1024;
  var STATES = { 'pendiente': 'Por revisar', 'en-curso': 'Aceptada, en curso', 'resuelta': 'Resuelta', 'descartada': 'No se har\u00e1' };

  function $(id) { return document.getElementById(id); }
  var frame = $('frame'), panel = $('panel'), form = $('form'), list = $('list');
  var items = [], draft = null, picking = false, pendingHighlight = null, round = 0;

  /* ---------- maqueta ---------- */
  function encodePath(file) { return file.split('/').map(encodeURIComponent).join('/'); }
  function safeFile(file) {
    return !!file && !/[\\?#:]/.test(file) && file.split('/').every(function (p) { return p && p.charAt(0) !== '.'; });
  }
  function win() { try { return frame.contentWindow && frame.contentWindow.document ? frame.contentWindow : null; } catch (e) { return null; } }
  function agent() { var w = win(); return w ? w.__ecxMaquetaAgent || null : null; }
  function currentFile() {
    var w = win();
    if (!w || w.location.pathname.indexOf(base) !== 0) { return ''; }
    try { return decodeURIComponent(w.location.pathname.slice(base.length)); } catch (e) { return ''; }
  }
  function open(file) { frame.src = base + encodePath(file); }

  function withAgent(cb) {
    var w = win();
    if (!w || !w.document.body || !currentFile()) { cb(null); return; }
    if (agent()) { cb(agent()); return; }
    var s = w.document.createElement('script');
    s.src = '/js/maqueta-agente.js?v=2';
    s.onload = function () { cb(agent()); };
    s.onerror = function () { cb(null); };
    w.document.body.appendChild(s);
  }

  frame.addEventListener('load', function () {
    var file = currentFile();
    if (file) { history.replaceState(null, '', '#/' + encodePath(file)); }
    if (picking) { startPick(); }
    if (pendingHighlight) {
      var sel = pendingHighlight;
      pendingHighlight = null;
      withAgent(function (a) { if (a) { setTimeout(function () { a.highlight(sel); }, 200); } });
    }
  });

  /* ---------- elegir que comentar ---------- */
  function setPicking(on) {
    picking = on;
    $('bar').hidden = on;
    $('picking').hidden = !on;
  }

  function startPick() {
    setPicking(true);
    showPanel(false);
    $('tip').textContent = 'Toca lo que quieres cambiar';
    withAgent(function (a) {
      if (!picking) { return; }
      if (!a) { $('tip').textContent = 'En esta pantalla no se puede elegir un elemento'; return; }
      var mine;
      a.pickStart(function (ctx, dataUrl) { shotReady(mine, dataUrl); }, stopPick,
        function (ctx) { mine = compose(ctx); });
    });
  }

  function stopPick() {
    var a = agent();
    if (a) { a.pickStop(); }
    setPicking(false);
  }

  function wholePage() {
    stopPick();
    withAgent(function (a) {
      var mine = compose(a ? a.context() : {});
      if (!a) { shotReady(mine, null); return; }
      a.capture().then(function (url) { shotReady(mine, url); }, function () { shotReady(mine, null); });
    });
  }

  /* ---------- escribir y enviar ---------- */
  function compose(ctx) {
    var el = (ctx && ctx.elemento) || null, w = win();
    setPicking(false);
    draft = {
      id: ++round, waiting: true, capture: null,
      archivo: currentFile(), pantalla: (ctx && ctx.pantalla) || (w ? w.document.title : ''),
      selector: el ? el.selector : null, tag: el ? el.tag : null, textoElemento: el ? el.texto : null,
      ventana: w ? w.innerWidth + 'x' + w.innerHeight : null
    };
    $('target-page').textContent = draft.pantalla || draft.archivo;
    $('target-el').textContent = el ? (el.texto || 'Elemento sin texto') : 'Toda la pantalla';
    $('shot').hidden = true;
    $('shot-state').textContent = 'Preparando la captura...';
    $('err').hidden = true;
    $('done').hidden = true;
    form.hidden = false;
    // Encima, sin encoger la maqueta: la captura debe mostrar lo que el visitante veia.
    panel.classList.add('over');
    showPanel(true);
    $('panel-title').textContent = 'Nueva sugerencia';
    if (!$('author').value) { $('author').value = remembered(); }
    ($('author').value ? $('text') : $('author')).focus();
    // Una pantalla muy pesada puede no terminar nunca la captura: el comentario no la espera.
    var id = draft.id;
    setTimeout(function () { if (draft && draft.id === id && draft.waiting) { shotReady(id, null); } }, 15000);
    return id;
  }

  function shotReady(id, dataUrl) {
    if (!draft || draft.id !== id || !draft.waiting) { return; }
    toJpeg(dataUrl).then(function (jpeg) {
      if (!draft || draft.id !== id || !draft.waiting) { return; }
      draft.waiting = false;
      panel.classList.remove('over');
      draft.capture = jpeg;
      $('shot').hidden = !jpeg;
      if (jpeg) { $('shot').src = jpeg; }
      $('shot-state').textContent = jpeg ? '' : 'Se enviar\u00e1 sin captura.';
    });
  }

  function toJpeg(dataUrl) {
    return new Promise(function (done) {
      if (!dataUrl) { done(null); return; }
      var img = new Image();
      img.onerror = function () { done(null); };
      img.onload = function () {
        var scale = Math.min(1, 1600 / img.width), c = document.createElement('canvas');
        c.width = Math.round(img.width * scale);
        c.height = Math.round(img.height * scale);
        c.getContext('2d').drawImage(img, 0, 0, c.width, c.height);
        var out = [0.8, 0.5, 0.3].map(function (q) { return function () { return c.toDataURL('image/jpeg', q); }; });
        for (var i = 0; i < out.length; i++) {
          var url = out[i]();
          if (url.length * 0.75 < MAX_CAPTURE) { done(url); return; }
        }
        done(null);
      };
      img.src = dataUrl;
    });
  }

  function remembered() { try { return localStorage.getItem(AUTHOR_KEY) || ''; } catch (e) { return ''; } }
  function fail(msg, field) { $('err').textContent = msg; $('err').hidden = false; if (field) { field.focus(); } }

  form.addEventListener('submit', function (e) {
    e.preventDefault();
    if (!draft || $('send').disabled) { return; }
    var author = $('author').value.trim(), text = $('text').value.trim();
    if (!author) { fail('Escribe tu nombre.', $('author')); return; }
    if (!text) { fail('Escribe tu sugerencia.', $('text')); return; }
    $('err').hidden = true;
    $('send').disabled = true;
    $('send').textContent = 'Enviando...';
    request('POST', {
      autor: author, texto: text, archivo: draft.archivo, pantalla: draft.pantalla, selector: draft.selector, tag: draft.tag,
      textoElemento: draft.textoElemento, ventana: draft.ventana, captura: draft.capture ? draft.capture.split(',')[1] : null
    }).then(function (saved) {
      try { localStorage.setItem(AUTHOR_KEY, author); } catch (x) { /* modo privado: no se recuerda */ }
      $('text').value = '';
      closeForm();
      $('done').textContent = 'Gracias, tu sugerencia qued\u00f3 enviada.';
      $('done').hidden = false;
      items.unshift(saved);
      render();
    }, function (msg) { fail(msg); }).then(function () {
      $('send').disabled = false;
      $('send').textContent = 'Enviar';
    });
  });

  function closeForm() {
    draft = null;
    panel.classList.remove('over');
    form.hidden = true;
    $('panel-title').textContent = 'Sugerencias';
  }

  function request(method, body) {
    var opts = { method: method, credentials: 'same-origin', headers: { 'Accept': 'application/json' } };
    if (body) { opts.headers['Content-Type'] = 'application/json'; opts.body = JSON.stringify(body); }
    return fetch(api, opts).then(function (r) {
      return r.json().catch(function () { return {}; }).then(function (data) {
        if (r.ok) { return data; }
        throw data.error || (r.status === 429 ? 'Van muchos env\u00edos seguidos. Espera un minuto e intenta de nuevo.' : 'No se pudo completar. Intenta de nuevo.');
      });
    }, function () { throw 'Sin conexi\u00f3n. Tu texto sigue aqu\u00ed: intenta de nuevo.'; });
  }

  /* ---------- lista ---------- */
  function node(tag, cls, text) {
    var n = document.createElement(tag);
    if (cls) { n.className = cls; }
    if (text) { n.textContent = text; }
    return n;
  }

  function render() {
    list.textContent = '';
    items.forEach(function (s) {
      var li = node('li', 'item'), top = node('div', 'top');
      top.appendChild(node('strong', '', s.author));
      top.appendChild(node('span', 'state ' + (STATES[s.state] ? s.state : ''), STATES[s.state] || s.state));
      li.appendChild(top);
      li.appendChild(node('p', 'body', s.text));
      var foot = node('div', 'foot');
      foot.appendChild(node('span', '', new Date(s.createdAt).toLocaleDateString('es', { day: 'numeric', month: 'short' }) + (s.pageTitle ? ' \u00b7 ' + s.pageTitle : '')));
      if (safeFile(s.file)) {
        var go = node('button', 'link', 'Ver en la maqueta');
        go.type = 'button';
        go.addEventListener('click', function () { goTo(s); });
        foot.appendChild(go);
      }
      li.appendChild(foot);
      list.appendChild(li);
    });
    $('count').textContent = items.length;
    $('count').hidden = items.length === 0;
    $('empty').hidden = items.length > 0;
  }

  function goTo(s) {
    if (window.matchMedia('(max-width: 700px)').matches) { showPanel(false); }
    if (s.file !== currentFile()) { pendingHighlight = s.selector || null; open(s.file); return; }
    if (s.selector) { withAgent(function (a) { if (a) { a.highlight(s.selector); } }); }
  }

  function showPanel(on) {
    panel.hidden = !on;
    $('toggle').setAttribute('aria-expanded', String(on));
  }

  function load() {
    return request('GET').then(function (data) { items = data; render(); }, function (msg) {
      $('empty').textContent = msg;
      $('empty').hidden = false;
    });
  }

  $('start').addEventListener('click', startPick);
  $('cancel').addEventListener('click', stopPick);
  $('whole').addEventListener('click', wholePage);
  $('toggle').addEventListener('click', function () {
    var on = panel.hidden;
    showPanel(on);
    if (on) { load(); }
  });
  $('close').addEventListener('click', function () { showPanel(false); $('toggle').focus(); });
  $('discard').addEventListener('click', closeForm);
  document.addEventListener('keydown', function (e) {
    if (e.key !== 'Escape') { return; }
    if (picking) { stopPick(); } else if (!panel.hidden) { showPanel(false); }
  });

  var asked = '';
  try { asked = decodeURIComponent(location.hash.replace(/^#\/?/, '')); } catch (e) { asked = ''; }
  open(safeFile(asked) ? asked : entry);
  load();
})();
