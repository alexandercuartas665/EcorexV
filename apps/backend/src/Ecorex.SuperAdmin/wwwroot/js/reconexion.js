// Reconexion de la pagina (ADR-0275).
// Al volver de una pausa larga (pestana dormida, equipo suspendido, red a medias) Blazor se reconecta solo, pero:
//  - si un intento falla muestra la franja amarilla #blazor-error-ui y no la quita aunque despues se reconecte;
//  - tras 30 intentos se rinde y deja la pagina muerta.
// Aqui la franja se calla mientras se reconecta, se reintenta sin limite y, si la pagina ya no se puede recuperar,
// se recarga sola. Un error real con la persona trabajando se sigue mostrando.
(function () {
    'use strict';
    var raiz = document.documentElement, CLAVE = 'ecx.reconexion.recarga';
    var caida = false, rendido = false, reintento = 0, tardio = 0, vigia = 0, pendientes = new Map();

    function modal() { return document.getElementById('components-reconnect-modal'); }
    function franja() { return document.getElementById('blazor-error-ui'); }
    function franjaVisible() { var f = franja(); return !!f && f.style.display === 'block'; }
    function ocultarFranja() { var f = franja(); if (f) { f.style.display = 'none'; } }

    function pintar(estado) {
        var m = modal(); if (!m) { return; }
        m.setAttribute('data-estado', estado);
        m.querySelector('.ecx-reconexion-txt').textContent = estado === 'sin-red'
            ? 'Sin conexi\u00f3n. Se reintenta solo al volver la red.' : 'Reconectando...';
    }

    // Una recarga cada 20 s como maximo: si el servidor falla de verdad, no queda recargando en circulo.
    function recargar() {
        var antes = 0;
        try { antes = +sessionStorage.getItem(CLAVE) || 0; } catch (e) { }
        if (Date.now() - antes < 20000) { return false; }
        try { sessionStorage.setItem(CLAVE, String(Date.now())); } catch (e) { }
        location.reload();
        return true;
    }

    function cayo() {
        if (caida) { return; }
        caida = true;
        raiz.classList.add('ecx-reconectando');
        // Un corte de un instante no merece aviso.
        clearTimeout(tardio);
        tardio = setTimeout(function () { if (caida) { pintar('reconectando'); } }, 1200);
    }

    function volvio() {
        caida = false; rendido = false;
        clearTimeout(tardio); clearTimeout(reintento);
        ocultarFranja();
        raiz.classList.remove('ecx-reconectando');
        pintar('');
        reenviar();
        vigilar();
    }

    // Lo que se escribio durante el corte no llego al servidor: se le avisa ahora, con el valor actual del campo.
    function reenviar() {
        var lista = Array.from(pendientes); pendientes.clear();
        lista.forEach(function (p) {
            if (!p[0].isConnected) { return; }
            p[1].forEach(function (tipo) { p[0].dispatchEvent(new Event(tipo, { bubbles: true })); });
        });
    }

    // Sin conexion Blazor no puede atender eventos (y uno enviado a medias rompe la pagina): se retienen aqui.
    function retener(ev) {
        if (!caida) { return; }
        var m = modal(); if (m && m.contains(ev.target)) { return; }
        ev.stopImmediatePropagation();
        if (ev.type === 'input' || ev.type === 'change') {
            if (!pendientes.has(ev.target)) { pendientes.set(ev.target, new Set()); }
            pendientes.get(ev.target).add(ev.type);
        } else if (ev.type === 'click' || ev.type === 'submit') { ev.preventDefault(); }
    }
    ['input', 'change', 'click', 'submit', 'mousedown', 'keydown'].forEach(function (t) { window.addEventListener(t, retener, true); });

    // Blazor se rindio: se sigue intentando cada 15 s, al volver a la pestana y al volver la red.
    async function reintentar() {
        clearTimeout(reintento);
        if (!caida) { return; }
        pintar('reconectando');
        try {
            if (await Blazor.reconnect() || await Blazor.resumeCircuit()) { volvio(); return; }
            // El servidor respondio y ya no tiene la pagina: se carga de nuevo.
            if (recargar()) { return; }
        } catch (e) { /* sigue sin red */ }
        seguir();
    }
    function seguir() { pintar('sin-red'); clearTimeout(reintento); reintento = setTimeout(reintentar, 15000); }

    function estado(ev) {
        var s = ev.detail && ev.detail.state;
        rendido = s === 'failed' || s === 'resume-failed';
        if (s === 'show') { cayo(); }
        else if (s === 'hide') { volvio(); }
        else if (rendido) { cayo(); seguir(); }
        else if (s === 'rejected') { cayo(); rendido = true; if (!recargar()) { seguir(); } }
    }

    // Si la franja sale en los segundos siguientes a volver, es de la pausa y no de lo que hizo la persona: se recarga.
    // En otro momento es un error real y se deja a la vista.
    function vigilar() {
        clearInterval(vigia);
        var veces = 0;
        vigia = setInterval(function () {
            if (!caida && franjaVisible()) { clearInterval(vigia); recargar(); }
            else if (++veces >= 5) { clearInterval(vigia); }
        }, 1000);
    }

    function despierta() {
        if (document.visibilityState !== 'visible') { return; }
        if (caida && rendido) { reintentar(); }
        else if (!caida && franjaVisible()) { recargar(); } // se dano mientras nadie la miraba
        else { vigilar(); }
    }

    document.addEventListener('visibilitychange', despierta);
    window.addEventListener('online', despierta);

    var m = modal();
    if (m) {
        m.addEventListener('components-reconnect-state-changed', estado);
        m.querySelector('.ecx-reconexion-btn').addEventListener('click', function () { rendido ? reintentar() : location.reload(); });
    }
    window.ecxReconexion = { estado: function () { return { caida: caida, rendido: rendido, franja: franjaVisible() }; } };
})();
