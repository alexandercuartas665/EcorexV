/* =====================================================================
   MAQUETA Precios de Transferencia - VIDA VISUAL (mismo lenguaje del
   modulo de Mantenimientos): anillos que se llenan, reloj en vivo al
   vencimiento, sparklines que se mueven y el rango intercuartil animado.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, L = M.L, h = M.h, I = M.I;
  var C = 163.36;

  function ring(pct, color, inner, sub) {
    var off = (C * (1 - Math.max(0, Math.min(1, pct)))).toFixed(1);
    return '<div class="vv-ringw"><svg class="vv-ring" viewBox="0 0 64 64"><circle class="bg" cx="32" cy="32" r="26"/><circle class="fg" cx="32" cy="32" r="26" stroke="' + color + '" stroke-dasharray="' + C + '" stroke-dashoffset="' + off + '" style="--c:' + C + '"/></svg><div class="vv-rin"><b>' + inner + '</b>' + (sub ? '<small>' + sub + '</small>' : '') + '</div></div>';
  }
  M.vvRing = ring;
  function seed(s) { var x = 0; for (var i = 0; i < s.length; i++) { x = (x * 31 + s.charCodeAt(i)) % 9973; } return function () { x = (x * 7919 + 13) % 9973; return x / 9973; }; }
  function spark(arr, color, cls) {
    var mx = Math.max.apply(null, arr), mn = Math.min.apply(null, arr), w = 150, hh = 40;
    var pts = arr.map(function (v, i) { return (i * w / (arr.length - 1)).toFixed(1) + ',' + (hh - 4 - (v - mn) / ((mx - mn) || 1) * (hh - 10)).toFixed(1); });
    var last = pts[pts.length - 1].split(',');
    return '<svg class="vv-spark ' + (cls || '') + '" viewBox="0 0 ' + w + ' ' + hh + '" preserveAspectRatio="none"><polyline points="0,' + hh + ' ' + pts.join(' ') + ' ' + w + ',' + hh + '" fill="' + color + '" fill-opacity=".1" stroke="none"/><polyline class="ln" points="' + pts.join(' ') + '" fill="none" stroke="' + color + '" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" pathLength="100"/><circle class="tip" cx="' + last[0] + '" cy="' + last[1] + '" r="3.2" fill="' + color + '"/></svg>';
  }
  var SER = {};
  function serie(e) { if (!SER[e.id]) { var r = seed(e.id), a = []; for (var i = 0; i < 12; i++) { a.push(Math.round(6 + r() * 14 + i * (e.avance || 20) / 60)); } SER[e.id] = a; } return SER[e.id]; }
  function semColor(e) { return e.sem.c === 'rojo' ? 'var(--t-rose)' : e.sem.c === 'amarillo' ? 'var(--t-amber)' : 'var(--t-green)'; }
  function fin(e) { var d = new Date(e.vence.getTime()); d.setHours(23, 59, 59, 0); return d; }
  function reloj(e) {
    var now = new Date(), base = new Date(M.TODAY.getTime()); base.setHours(now.getHours(), now.getMinutes(), now.getSeconds(), 0);
    var s = Math.max(0, Math.round((fin(e) - base) / 1000)), d = Math.floor(s / 86400); s -= d * 86400;
    var hh = Math.floor(s / 3600), mm = Math.floor((s % 3600) / 60), ss = s % 60;
    return '<b>' + d + '</b><i>d</i> ' + ('0' + hh).slice(-2) + ':' + ('0' + mm).slice(-2) + ':' + ('0' + ss).slice(-2);
  }

  /* ---- Pulso del encargo (Resumen de la ficha) ---- */
  M.pulsoHtml = function (e) {
    if (!e.vence) { return ''; }
    var dias = M.diffDays(e.vence, M.TODAY), presentado = e.etapa === 'Presentado', col = M.COLUMNAS.indexOf(e.etapa);
    var fr = presentado ? 1 : Math.max(0, Math.min(1, dias / 180));
    var docs = (e.expediente || []).length, forms = M.formsCliente(e).filter(function (k) { return e.forms[k].estado === 'Aceptado'; }).length;
    var ser = serie(e), tot = ser.reduce(function (a, b) { return a + b; }, 0);
    var html = '<div class="sec full vv-pulso" id="vv-pulso"><div class="sec-h">' + I('activity') + '<h5>Pulso del encargo</h5><span class="vv-live"><i></i>En vivo</span><span class="sp"></span><span class="muted" style="font-size:11.5px">Se actualiza solo. Las horas del equipo son cifras de ejemplo</span></div><div class="vv-grid">';
    html += '<div class="vv-tile" style="animation-delay:0s">' + ring(presentado ? 1 : fr, semColor(e), presentado ? '\u2713' : Math.max(0, dias), presentado ? 'present.' : 'd\u00edas') + '<div class="vv-tx"><small>VENCIMIENTO</small><b>' + M.fd(e.vence) + '</b><span class="vv-sem ' + e.sem.c + '"><i></i>' + h(e.sem.txt) + '</span></div></div>';
    html += '<div class="vv-tile" style="animation-delay:.08s">' + ring((e.avance || 0) / 100, '#7C3AED', (e.avance || 0) + '%', 'avance') + '<div class="vv-tx"><small>AVANCE DEL ENCARGO</small><b>' + h(M.encEstado(e)) + '</b><span class="muted">' + forms + ' de ' + M.formsCliente(e).length + ' formularios aceptados \u00b7 ' + docs + ' archivo(s) RI</span></div></div>';
    html += '<div class="vv-tile" style="animation-delay:.16s"><div class="vv-tx" style="flex:1"><small>TIEMPO PARA EL VENCIMIENTO</small><div class="vv-clock" data-enc="' + e.id + '">' + (presentado ? '<b>Presentado</b>' : reloj(e)) + '</div><span class="muted">Hora de Bogot\u00e1 \u00b7 fecha simulada ' + M.fd(M.TODAY) + '</span></div></div>';
    html += '<div class="vv-tile" style="animation-delay:.24s"><div class="vv-tx" style="flex:1"><small>HORAS DEL EQUIPO \u00b7 12 SEMANAS</small><div style="display:flex;align-items:baseline;gap:8px"><b class="vv-tot" data-enc="' + e.id + '">' + tot + ' h</b><span class="muted">registro de trabajo (simulado)</span></div><div class="vv-sw" data-enc="' + e.id + '">' + spark(ser, 'var(--t-blue)', 'draw') + '</div></div></div>';
    html += '</div><div class="vv-steps">' + M.ESTADOS.map(function (c, i) { var ke = M.estadoIdx(e), st = i < ke ? 'done' : i === ke ? 'cur' : ''; return '<div class="vv-st ' + st + '" style="animation-delay:' + (i * 0.07).toFixed(2) + 's"><i></i><span>' + h(c) + '</span></div>'; }).join('') + '</div></div>';
    return html;
  };

  /* ---- Medidor: donde cae la parte analizada dentro del rango ---- */
  M.vvGauge = function (r, v) {
    if (!r || v == null) { return ''; }
    var lo = r.min, hi = r.max, p = Math.max(0, Math.min(1, (v - lo) / ((hi - lo) || 1))), dentro = v >= r.q1 && v <= r.q3;
    var a1 = Math.max(0, Math.min(1, (r.q1 - lo) / ((hi - lo) || 1))), a3 = Math.max(0, Math.min(1, (r.q3 - lo) / ((hi - lo) || 1)));
    function pt(f, rad) { var ang = Math.PI * (1 - f); return (60 + rad * Math.cos(ang)).toFixed(1) + ',' + (60 - rad * Math.sin(ang)).toFixed(1); }
    var arc = function (f0, f1, cls) { return '<path class="' + cls + '" d="M' + pt(f0, 46) + ' A46,46 0 0 1 ' + pt(f1, 46) + '"/>'; };
    var deg = (p * 180 - 90).toFixed(1);
    return '<div class="vv-gauge" id="vv-gauge"><svg viewBox="0 0 120 70">' + arc(0, 1, 'g-bg') + arc(a1, a3, 'g-iqr') + '<g class="needle" style="--deg:' + deg + 'deg"><line x1="60" y1="60" x2="60" y2="20"/><circle cx="60" cy="60" r="5"/></g></svg><div class="vv-gtx"><small>PARTE ANALIZADA EN EL RANGO</small><b class="' + (dentro ? 'ok' : 'ko') + '">' + M.num(v, 2) + ' % \u00b7 ' + (dentro ? 'dentro del rango' : 'fuera del rango') + '</b><span class="muted">M\u00ednimo ' + M.num(r.min, 2) + ' \u00b7 Q1 ' + M.num(r.q1, 2) + ' \u00b7 mediana ' + M.num(r.med, 2) + ' \u00b7 Q3 ' + M.num(r.q3, 2) + ' \u00b7 m\u00e1ximo ' + M.num(r.max, 2) + '</span></div></div>';
  };

  /* ---- Latido: reloj cada segundo y sparkline cada 3 s ---- */
  var tick = 0;
  setInterval(function () {
    tick++;
    M.$$('.vv-clock[data-enc]').forEach(function (el) { var e = M.enc(el.getAttribute('data-enc')); if (e && e.etapa !== 'Presentado') { el.innerHTML = reloj(e); } });
    if (tick % 3) { return; }
    M.$$('.vv-sw[data-enc]').forEach(function (el) {
      var e = M.enc(el.getAttribute('data-enc')); if (!e) { return; }
      var s = serie(e), r = seed(e.id + tick); s[s.length - 1] = Math.max(2, Math.round(s[s.length - 1] + (r() - 0.45) * 4));
      el.innerHTML = spark(s, 'var(--t-blue)', '');
      var t = M.$('.vv-tot[data-enc="' + e.id + '"]'); if (t) { t.textContent = s.reduce(function (a, b) { return a + b; }, 0) + ' h'; }
    });
  }, 1000);
})();
