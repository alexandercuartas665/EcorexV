// Avance AUTOMATICO de lecciones de Formacion (ADR-0202). Mide si el alumno consumio la leccion y avisa a .NET
// (OnLeccionConsumida) una sola vez:
// - Video subido (<video>), YouTube y Vimeo: tiempo REAL reproducido >= ratio (0.9) de la duracion. Solo cuentan
//   avances "normales" entre muestras (<= 2.5 s): adelantar con la barra no suma, retroceder tampoco.
// - Resto (PDF, imagen, texto, wizard, archivo): segundos con la pestana visible >= minimo de la leccion.
// Cada tracker devuelve un id; dispose(id) lo detiene (cambio de leccion o salida de la pagina). Solo ASCII.

const handles = new Map();
let seq = 0;
const MAX_STEP = 2.5;

function newHandle(dotnet, leccionId, ratio) {
    const h = { id: ++seq, dotnet, leccionId, ratio: ratio || 0.9, watched: 0, last: null, dur: 0, fired: false, stopped: false, cleanup: [] };
    handles.set(h.id, h);
    return h;
}

function stop(h) {
    if (!h || h.stopped) { return; }
    h.stopped = true;
    for (const f of h.cleanup) { try { f(); } catch (e) { /* ignorar */ } }
    h.cleanup = [];
    handles.delete(h.id);
}

function fire(h) {
    if (h.fired || h.stopped) { return; }
    h.fired = true;
    try { h.dotnet.invokeMethodAsync('OnLeccionConsumida', h.leccionId).catch(() => { }); } catch (e) { /* circuito cerrado */ }
    stop(h);
}

// Suma el tramo reproducido desde la ultima muestra si es un avance normal de reproduccion.
function sample(h, t, dur) {
    if (h.stopped || typeof t !== 'number' || isNaN(t)) { return; }
    if (typeof dur === 'number' && dur > 0 && isFinite(dur)) { h.dur = dur; }
    if (h.last !== null) {
        const d = t - h.last;
        if (d > 0 && d <= MAX_STEP) { h.watched += d; }
    }
    h.last = t;
    if (h.dur > 0 && h.watched >= h.dur * h.ratio) { fire(h); }
}

export function dispose(id) {
    stop(handles.get(id));
}

// ---- video subido ----
export function trackVideo(el, dotnet, leccionId, ratio) {
    const h = newHandle(dotnet, leccionId, ratio);
    if (!el) { return h.id; }
    const onTime = () => sample(h, el.currentTime, el.duration);
    const onSeeking = () => { h.last = null; };
    const onSeeked = () => { h.last = el.currentTime; };
    const onPause = () => { h.last = null; };
    el.addEventListener('timeupdate', onTime);
    el.addEventListener('seeking', onSeeking);
    el.addEventListener('seeked', onSeeked);
    el.addEventListener('pause', onPause);
    el.addEventListener('ended', onTime);
    h.cleanup.push(() => {
        el.removeEventListener('timeupdate', onTime);
        el.removeEventListener('seeking', onSeeking);
        el.removeEventListener('seeked', onSeeked);
        el.removeEventListener('pause', onPause);
        el.removeEventListener('ended', onTime);
    });
    return h.id;
}

// ---- YouTube (IFrame Player API; el iframe debe llevar enablejsapi=1) ----
let ytReady = null;
function loadYouTube() {
    if (window.YT && window.YT.Player) { return Promise.resolve(window.YT); }
    if (!ytReady) {
        ytReady = new Promise((resolve) => {
            const prev = window.onYouTubeIframeAPIReady;
            window.onYouTubeIframeAPIReady = () => {
                if (typeof prev === 'function') { try { prev(); } catch (e) { /* ignorar */ } }
                resolve(window.YT);
            };
            const s = document.createElement('script');
            s.src = 'https://www.youtube.com/iframe_api';
            s.async = true;
            document.head.appendChild(s);
        });
    }
    return ytReady;
}

export function trackYouTube(iframe, dotnet, leccionId, ratio) {
    const h = newHandle(dotnet, leccionId, ratio);
    if (!iframe) { return h.id; }
    let timer = null;
    const stopPoll = () => { if (timer) { clearInterval(timer); timer = null; } };
    h.cleanup.push(stopPoll);
    loadYouTube().then((YT) => {
        if (h.stopped) { return; }
        let player = null;
        const poll = () => {
            try { sample(h, player.getCurrentTime(), player.getDuration()); } catch (e) { /* reproductor no listo */ }
        };
        player = new YT.Player(iframe, {
            events: {
                onStateChange: (e) => {
                    if (e.data === YT.PlayerState.PLAYING) {
                        try { h.last = player.getCurrentTime(); } catch (err) { h.last = null; }
                        stopPoll();
                        timer = setInterval(poll, 1000);
                    } else {
                        poll();
                        stopPoll();
                        h.last = null;
                    }
                }
            }
        });
        // El iframe lo gestiona Blazor (@key por leccion): no se destruye el player aqui; detener el sondeo basta.
    }).catch(() => { /* sin API: queda el avance manual del editor */ });
    return h.id;
}

// ---- Vimeo (API postMessage del reproductor) ----
export function trackVimeo(iframe, dotnet, leccionId, ratio) {
    const h = newHandle(dotnet, leccionId, ratio);
    if (!iframe) { return h.id; }
    const origin = 'https://player.vimeo.com';
    const post = (method, value) => {
        try {
            const msg = value === undefined ? { method } : { method, value };
            iframe.contentWindow && iframe.contentWindow.postMessage(JSON.stringify(msg), origin);
        } catch (e) { /* ignorar */ }
    };
    const subscribe = () => {
        post('addEventListener', 'timeupdate');
        post('addEventListener', 'pause');
        post('addEventListener', 'seeked');
        post('addEventListener', 'ended');
    };
    const onMsg = (ev) => {
        if (ev.origin !== origin || ev.source !== iframe.contentWindow) { return; }
        let d = ev.data;
        if (typeof d === 'string') { try { d = JSON.parse(d); } catch (e) { return; } }
        if (!d || !d.event) { return; }
        if (d.event === 'ready') { subscribe(); }
        else if (d.event === 'timeupdate' && d.data) { sample(h, d.data.seconds, d.data.duration); }
        else if (d.event === 'seeked' && d.data) { h.last = d.data.seconds; }
        else if (d.event === 'pause') { h.last = null; }
        else if (d.event === 'ended' && d.data) { sample(h, d.data.seconds, d.data.duration); }
    };
    window.addEventListener('message', onMsg);
    iframe.addEventListener('load', subscribe);
    subscribe();
    h.cleanup.push(() => {
        window.removeEventListener('message', onMsg);
        iframe.removeEventListener('load', subscribe);
    });
    return h.id;
}

// ---- tiempo minimo en pantalla (lecciones que no son video) ----
export function trackTimer(dotnet, leccionId, seconds) {
    const h = newHandle(dotnet, leccionId, 1);
    const need = Math.max(1, seconds | 0);
    let acc = 0;
    const t = setInterval(() => {
        if (document.visibilityState === 'visible') {
            acc += 1;
            if (acc >= need) { fire(h); }
        }
    }, 1000);
    h.cleanup.push(() => clearInterval(t));
    return h.id;
}
