/* =====================================================================
   MAQUETA Precios de Transferencia - MENU DEL CLIENTE
   El cliente entra al entorno de ECOREX con un menu reducido:
   Mis encargos (inicio, en forms.js), Entregables y Calendario de
   vencimientos. Solo ve lo de su empresa, sin codigos internos.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, L = M.L, h = M.h, I = M.I;

  function estadoPill(est) {
    var c = est === 'Presentada' || est === 'Notificada' ? 't-green' : 't-amber';
    return '<span class="pill ' + c + '">' + h(est) + '</span>';
  }

  /* Entregables: lo que la firma publico en cada encargo; se descarga desde el encargo */
  M.renderCliEnt = function () {
    var encs = M.encVisibles(), html = '';
    var pubs = encs.filter(function (e) { return e.doc && e.doc.pub; }).length;
    html += '<div class="note blue" style="margin-bottom:14px">' + I('download') + '<div>' + (pubs ? pubs + ' encargo(s) con entregables publicados.' : 'La firma todav\u00eda no ha publicado entregables.') + ' Cada descarga usa un enlace temporal de 15 minutos y queda registrada.</div></div>';
    encs.forEach(function (e) {
      var p = e.doc && e.doc.pub;
      html += '<div class="pcard" data-cent="' + e.id + '"><div class="pcard-h"><h3>Precios de transferencia \u00b7 a\u00f1o gravable ' + e.ag + '</h3><span class="sp"></span>' +
        (p ? '<span class="pill t-green">Versi\u00f3n ' + p.v + ' del ' + M.fd(M.parseIso(p.f)) + '</span>' : '<span class="pill">A\u00fan no publicado</span>') + '</div>';
      if (p) {
        html += p.archivos.map(function (a) { return '<div class="obl-row"><span>' + I('file') + ' ' + h(a.n) + '</span></div>'; }).join('');
      } else {
        html += '<div class="muted" style="font-size:12.5px">Aparecen aqu\u00ed cuando la firma termine el an\u00e1lisis y publique el informe y los archivos para presentar.</div>';
      }
      html += '<div style="margin-top:10px"><button class="btn btn-sm' + (p ? ' btn-primary' : '') + '" data-act="openEnc" data-id="' + e.id + '" data-tab="entregables" id="ce-' + e.id + '">' + I('download') + (p ? 'Ver y descargar' : 'Abrir el encargo') + '</button></div></div>';
    });
    M.$('#tab-centreg').innerHTML = html;
  };

  /* Calendario de vencimientos: fechas ante la DIAN de cada obligacion de su empresa */
  M.renderCliCal = function () {
    var encs = M.encVisibles(), filas = [];
    encs.forEach(function (e) {
      ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) {
        if (!e.alcance[k]) { return; }
        var f = k === 'CBC' ? e.venceCbc : e.vence, o = (e.oblEstado || {})[k] || { estado: 'Pendiente' };
        if (!f) { return; }
        filas.push({ e: e, k: k, f: f, est: o.estado });
      });
    });
    filas.sort(function (a, b) { return a.f - b.f; });
    var prox = filas.filter(function (x) { return x.est === 'Pendiente' && x.f >= M.TODAY; })[0];
    var html = '<div class="note blue" style="margin-bottom:14px">' + I('calendar') + '<div>' + (prox ? 'Pr\u00f3ximo vencimiento: <b>' + h(M.OBL_TXT[prox.k]) + '</b> el <b>' + M.fd(prox.f) + '</b> (' + L.habilesEntre(M.TODAY, prox.f) + ' d\u00edas h\u00e1biles).' : 'No tiene vencimientos pendientes.') + ' La fecha la fija la DIAN seg\u00fan el \u00faltimo d\u00edgito del NIT de su empresa.</div></div>';
    html += '<div class="sec"><div class="sec-h">' + I('calendar') + '<h5>Fechas ante la DIAN</h5></div><table class="dt" id="cc-tabla"><thead><tr><th>Fecha l\u00edmite</th><th>Obligaci\u00f3n</th><th>A\u00f1o gravable</th><th>Faltan</th><th>Estado</th></tr></thead><tbody>';
    html += filas.map(function (x) {
      var dh = x.f >= M.TODAY ? L.habilesEntre(M.TODAY, x.f) + ' d\u00edas h\u00e1biles' : '\u2014';
      return '<tr data-cc="' + x.e.id + '-' + x.k + '"><td class="ro"><b>' + M.fd(x.f) + '</b></td><td class="ro">' + h(M.OBL_TXT[x.k]) + '</td><td class="ro">' + x.e.ag + '</td><td class="ro">' + (x.est === 'Pendiente' ? dh : '\u2014') + '</td><td class="ro">' + estadoPill(x.est) + '</td></tr>';
    }).join('');
    html += '</tbody></table></div>';
    M.$('#tab-ccal').innerHTML = html;
  };
})();
