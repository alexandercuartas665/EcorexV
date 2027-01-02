/* =====================================================================
   MAQUETA Precios de Transferencia - VIDA VISUAL (mismo lenguaje del
   modulo de Mantenimientos): anillos que se llenan, reloj en vivo al
   vencimiento y el medidor del rango intercuartil.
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
  function semColor(e) { return e.sem.c === 'rojo' ? 'var(--t-rose)' : e.sem.c === 'amarillo' ? 'var(--t-amber)' : 'var(--t-green)'; }
  function fin(e) { var d = new Date(e.vence.getTime()); d.setHours(23, 59, 59, 0); return d; }
  function reloj(e) {
    var now = new Date(), base = new Date(M.TODAY.getTime()); base.setHours(now.getHours(), now.getMinutes(), now.getSeconds(), 0);
    var s = Math.max(0, Math.round((fin(e) - base) / 1000)), d = Math.floor(s / 86400); s -= d * 86400;
    var hh = Math.floor(s / 3600), mm = Math.floor((s % 3600) / 60), ss = s % 60;
    return '<b>' + d + '</b><i>d</i> ' + ('0' + hh).slice(-2) + ':' + ('0' + mm).slice(-2) + ':' + ('0' + ss).slice(-2);
  }

  /* ---- Pulso del encargo (Resumen de la ficha), igual a PtPulso del real: vencimiento, avance, reloj y compuertas.
     Todas las cifras salen de los datos del encargo. No se muestra en Borrador. ---- */
  function cadena() { return M.ESTADOS.slice(0, M.ESTADOS.indexOf('Entregado') + 1); }
  /* Etapas recorridas hasta la entrega, en porcentaje */
  M.avanceDe = function (e) { var n = cadena().length - 1, k = M.estadoIdx(e); return e.presentado || k >= n ? 100 : Math.floor(Math.max(0, k) * 100 / n); };
  /* Las cuatro compuertas con el nombre, el estado y el motivo que escribe el real */
  M.puntos = function (e) {
    var arr = M.gate(e, 'C-ARR'), am = M.gateAm(e), x = e.ext, emi = M.gate(e, 'C-EMI').ok, imNo = !e.alcance.IM, amOk = !imNo && am.estado === 'Aprobada';
    var falt = M.formsCliente(e).filter(function (k) { return e.forms[k].estado !== 'Aceptado'; });
    function por(id, fch) { return 'La aprob\u00f3 ' + M.user(id).nombre + (fch ? ' el ' + M.fd(M.parseIso(fch)) : ''); }
    return [
      { id: 'C-ARR', n: 'Insumos completos', estado: arr.ok ? 'Aprobada' : 'Pendiente', motivo: arr.ok ? por(e.arrPor, e.arrF) : falt.length ? 'Falta aceptar ' + falt.join(', ') : 'Falta la aprobaci\u00f3n del socio', ok: arr.ok },
      { id: 'C-AM', n: 'Insumos del grupo', estado: imNo ? 'No aplica' : amOk ? 'Aprobada' : 'Pendiente', motivo: imNo ? 'El encargo no lleva informe maestro' : amOk ? por(e.amGate.por, e.amGate.f) : 'Falta la aprobaci\u00f3n del socio', ok: amOk, na: imNo },
      { id: 'C-EXT', n: 'Consulta externa', estado: !x ? 'No aplica' : x.estado === 'Pendiente' ? 'Por decidir' : 'Decidida', motivo: !x ? 'No se ha pedido ninguna consulta' : x.estado === 'Pendiente' ? '1 consulta(s) sin decidir' : '1 consulta(s) decidida(s)', ok: !x || x.estado !== 'Pendiente', na: !x },
      { id: 'C-EMI', n: 'Emisi\u00f3n', estado: emi ? 'Aprobada' : 'Pendiente', motivo: emi ? 'El socio aprob\u00f3 la emisi\u00f3n' : 'Falta la aprobaci\u00f3n del socio', ok: emi }
    ];
  };
  M.pulsoHtml = function (e) {
    if (e.borrador) { return ''; }
    var pres = !!e.presentado || e.etapa === 'Presentado', dias = e.vence ? M.diffDays(e.vence, M.TODAY) : 0, av = M.avanceDe(e), act = M.estadoIdx(e), tono = pres ? 'verde' : e.sem.c;
    var apl = M.formsCliente(e), acep = apl.filter(function (k) { return e.forms[k].estado === 'Aceptado'; }).length, ris = {};
    (e.expediente || []).forEach(function (r) { if (r.estado !== 'Movido') { ris[r.ri || r.nombre] = 1; } });
    var html = '<div class="sec full vv-pulso" id="vv-pulso"><div class="sec-h">' + I('chart') + '<h5>Pulso del encargo</h5></div><div class="vv-grid">';
    if (e.vence) {
      html += '<div class="vv-tile">' + ring(pres ? 1 : Math.max(0, Math.min(1, dias / 180)), semColor(e), pres ? '\u2713' : Math.max(0, dias), pres ? 'present.' : 'd\u00edas') + '<div class="vv-tx"><small>VENCIMIENTO</small><b id="vv-vence">' + M.fd(e.vence) + '</b><span class="vv-sem ' + tono + '">' + (pres ? 'Presentado' : dias < 0 ? 'Venci\u00f3 hace ' + (-dias) + ' d\u00eda(s)' : L.habilesEntre(M.TODAY, e.vence) + ' d\u00eda(s) h\u00e1bil(es)') + '</span></div></div>';
    }
    html += '<div class="vv-tile">' + ring(av / 100, '#7C3AED', av + '%', 'avance') + '<div class="vv-tx"><small>AVANCE DEL ENCARGO</small><b id="vv-avance">' + h(M.encEstado(e)) + '</b><span class="muted">' + acep + ' de ' + apl.length + ' formularios aceptados \u00b7 ' + Object.keys(ris).length + ' archivo(s) en el expediente</span></div></div>';
    if (e.vence && !pres) { html += '<div class="vv-tile"><div class="vv-tx" style="flex:1"><small>TIEMPO PARA EL VENCIMIENTO</small><div class="vv-clock" data-enc="' + e.id + '">' + reloj(e) + '</div><span class="muted">Hasta el final del d\u00eda, hora de Colombia</span></div></div>'; }
    html += '</div><div class="vv-steps" id="vv-steps">' + cadena().map(function (c, i) { return '<div class="vv-st' + (i === act ? ' cur' : i < act ? ' done' : '') + '"><i></i><span>' + h(c) + '</span></div>'; }).join('') + '</div>';
    html += '<h6 style="margin:14px 0 6px">Compuertas (decide una persona)</h6><div class="gate-l" id="vv-puntos">' + M.puntos(e).map(function (c) { return '<div class="gate-it ' + (c.na ? 'na' : c.ok ? 'ok' : 'no') + '" data-gate="' + c.id + '" data-est="' + c.estado + '"><span class="ic">' + (c.na ? '\u2013' : c.ok ? '\u2713' : '!') + '</span><div><b>' + c.id + ' \u00b7 ' + c.n + ': ' + c.estado + '</b><span>' + h(c.motivo) + '</span></div></div>'; }).join('') + '</div></div>';
    return html;
  };

  /* ---- Latido: el reloj del vencimiento, cada segundo ---- */
  setInterval(function () {
    M.$$('.vv-clock[data-enc]').forEach(function (el) { var e = M.enc(el.getAttribute('data-enc')); if (e && e.vence && !e.presentado && e.etapa !== 'Presentado') { el.innerHTML = reloj(e); } });
  }, 1000);
})();
