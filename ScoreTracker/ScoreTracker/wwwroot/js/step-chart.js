document.querySelectorAll('[data-stepchart]').forEach(function (el) { mount(el); });

export async function mount(root) {
    if (!root || root.dataset.scMounted) return;
    root.dataset.scMounted = '1';

    var ready;
    root.stepChartReady = new Promise(function (resolve) { ready = resolve; });

    var chartId = root.getAttribute('data-chart-id');
    var mix = root.getAttribute('data-mix');
    var isPhoenix2 = mix === 'Phoenix2';
    var compact = root.getAttribute('data-compact') === '1';
    if (!chartId || !mix) { ready(null); return; }

    var strings = readStrings(root);
    var payload = await fetchJson('/Charts/StepChart/' + chartId + '?mix=' + encodeURIComponent(mix));
    if (!payload || !payload.rows ||
        (payload.rows.length === 0 && (!payload.holds || payload.holds.length === 0))) {
        var section = (compact ? null : root.closest('section')) || root;
        section.hidden = true;
        ready(null);
        return;
    }

    var css = getComputedStyle(document.documentElement);
    var token = function (name) { return css.getPropertyValue(name).trim() || '#888'; };
    var COL = {
        upper: token('--panel-upper'), lower: token('--panel-lower'), center: token('--panel-center'),
        footL: token('--foot-l'), footR: token('--foot-r'),
        quant: { 4: token('--quant-4'), 8: token('--quant-8'), 12: token('--quant-12'), 16: token('--quant-16') },
        quantOther: token('--quant-other'),
        ink: token('--mix-ink'), inkMuted: token('--mix-ink-muted'), accent: token('--mix-primary'),
        you: token('--step-you'), surfaceMuted: token('--mix-surface-muted'), bg: token('--mix-bg')
    };

    var rows = payload.rows.map(function (r) { return { t: r[0], m: r[1], l: r[2], q: r[3], b: r[4] }; });
    var holds = payload.holds.map(function (h) { return { p: h[0], s: h[1], e: h[2], left: h[3] === 1 }; });
    var segments = payload.segments.map(function (s) {
        return {
            s: s[0], e: s[1], enps: s[2], lvl: s[3] != null ? s[3] : null,
            badges: s[4] || [], pace: s[5] || null
        };
    });
    var ranges = payload.ranges.map(function (r) { return { s: r[0], e: r[1] }; });
    var panels = payload.panels;
    var lastNote = Math.max(
        rows.length ? rows[rows.length - 1].t : 0,
        holds.reduce(function (max, h) { return Math.max(max, h.e); }, 0));
    var firstNote = Math.min(
        rows.length ? rows[0].t : lastNote,
        holds.reduce(function (min, h) { return Math.min(min, h.s); }, lastNote));
    var t0 = Math.max(0, firstNote - 1);
    var duration = lastNote + 2;

    var level = parseInt(root.getAttribute('data-level') || '0', 10);

    var box = ownPart(root, '[data-stepchart-scroll]');
    if (!box) return;
    box.innerHTML = '';
    var inner = document.createElement('div');
    box.appendChild(inner);

    var view = {
        root: root, box: box, rows: rows, holds: holds, segments: segments, ranges: ranges,
        panels: panels, duration: duration, lastNote: lastNote, t0: t0, span: duration - t0,
        level: level, compact: compact,
        meter: payload.meter != null ? payload.meter : null,
        strings: strings, payload: payload, colors: COL,
        isPhoenix2: isPhoenix2, mode: 'arrow', token: token,
        marks: [], markGroups: [], cur: null, pick: null, transientAt: null, pinned: false,
        host: null, panelEl: null, hoverGroup: null, aim: null
    };
    root.stepChartView = view;
    view.measureAvail = function () {
        var viewer = ownPart(root, '.stepchart-viewer');
        if (!viewer || (viewer.clientWidth === 0 && root.closest('dialog'))) return null;
        var minicol = ownPart(root, '.stepchart-minicol');
        var w = viewer.clientWidth;
        if (minicol && minicol.offsetWidth > 0)
            w -= minicol.offsetWidth + (parseFloat(getComputedStyle(viewer).columnGap) || 14);
        w -= box.offsetWidth - box.clientWidth;
        return Math.max(140, Math.floor(w));
    };
    view.availWidth = view.measureAvail();
    applyScale(view);

    try {
        var savedAv = parseInt(window.localStorage.getItem('stepchart-av') || '', 10);
        if (savedAv >= 200 && savedAv <= 900) { view.userAv = savedAv; applyScale(view); }
    } catch (e) { }

    var resizePending = null;
    function remeasure() {
        if (resizePending) return;
        resizePending = requestAnimationFrame(function () {
            resizePending = null;
            var avail = view.measureAvail();
            if (avail == null || Math.abs(avail - (view.availWidth || 0)) < 2) return;
            view.availWidth = avail;
            relayoutStrip(view);
        });
    }

    window.addEventListener('resize', remeasure);
    if (window.ResizeObserver) {
        var viewerEl = ownPart(root, '.stepchart-viewer');
        if (viewerEl) new ResizeObserver(remeasure).observe(viewerEl);
    }
    setTimeout(remeasure, 300);
    setTimeout(remeasure, 1200);

    drawStrip(view);
    initMinimap(view);
    buildChips(view);
    renderLegend(view);
    initModes(view);
    initAv(view);
    bindPinTips(view);
    initComments(view);

    if (root.getAttribute('data-visibility') === 'StepsOnly') {
        var caveat = ownPart(root, '[data-stepchart-caveat]');
        if (caveat) caveat.hidden = false;
    }

    var chipPending = null;
    box.addEventListener('scroll', function () {
        if (chipPending) return;
        chipPending = requestAnimationFrame(function () { chipPending = null; highlightChips(view); });
    });

    if (root.getAttribute('data-visibility') === 'Full') await loadBreaks(view, chartId, mix);

    highlightChips(view);
    ready(view);
}

function ownParts(root, what) {
    return Array.prototype.slice.call(root.querySelectorAll(what)).filter(function (part) {
        return part.closest('[data-stepchart]') === root;
    });
}

function ownPart(root, what) {
    return ownParts(root, what)[0] || null;
}

function applyScale(view) {
    var av = view.userAv || assistVelocity(view.level);
    view.av = av;
    var base = view.compact
        ? { pps: av * 0.47, colW: 30, gutter: 44, railW: 78 }
        : { pps: av * 0.85, colW: view.panels === 10 ? 40 : 46, gutter: 52, railW: 96 };
    var avail = view.availWidth || Infinity;
    var full = base.gutter + base.colW * view.panels + 14 + base.railW;
    view.narrow = avail < full;
    var gutter = view.narrow ? 26 : base.gutter;
    var railW = view.narrow ? 0 : base.railW;
    var pad = view.narrow ? 6 : 14;
    var markLane = view.narrow ? 28 : 0;
    var natural = gutter + base.colW * view.panels + pad + railW + markLane;
    var fit = Math.min(1, avail / natural);
    view.scale = {
        pps: base.pps * fit,
        colW: base.colW * fit,
        gutter: gutter * fit,
        railW: railW * fit,
        gap: pad * fit,
        markLane: markLane * fit,
        arrow: Math.max(8, base.colW * fit - 2),
        font: fit < 1 ? Math.max(7, Math.round(10 * fit)) : 10
    };
    view.stripW = view.scale.colW * view.panels;
    view.railX = view.scale.gutter + view.stripW + view.scale.gap;
    view.width = Math.floor(view.railX + view.scale.railW + view.scale.markLane);
    view.height = Math.ceil(view.span * view.scale.pps) + 24;
    view.yOf = function (t) { return 12 + (t - view.t0) * view.scale.pps; };
    view.box.firstChild.style.width = view.width + 'px';
}

function relayoutStrip(view) {
    if (view.measureAvail) {
        var avail = view.measureAvail();
        if (avail != null) view.availWidth = avail;
    }
    var anchor = view.box.scrollTop / Math.max(1, view.height);
    applyScale(view);
    drawStrip(view);
    layoutPanel(view);
    view.box.scrollTop = anchor * view.height;
    if (view.repaintMinimap) view.repaintMinimap();
    highlightChips(view);
}

function initAv(view) {
    var host = ownPart(view.root, '[data-stepchart-av-value]');
    var buttons = ownParts(view.root, '[data-stepchart-av]');
    if (!host || buttons.length === 0) return;

    function show() {
        host.textContent = 'AV ' + Math.round(view.av);
        buttons.forEach(function (button) {
            if (button.getAttribute('data-stepchart-av') === 'auto')
                button.setAttribute('aria-pressed', view.userAv ? 'false' : 'true');
        });
    }

    function relayout() {
        relayoutStrip(view);
        show();
    }

    buttons.forEach(function (button) {
        var step = button.getAttribute('data-stepchart-av');
        button.addEventListener('click', function () {
            if (step === 'auto') view.userAv = null;
            else view.userAv = Math.max(200, Math.min(900,
                (view.userAv || Math.round(view.av)) + parseInt(step, 10)));
            try {
                if (view.userAv) window.localStorage.setItem('stepchart-av', String(view.userAv));
                else window.localStorage.removeItem('stepchart-av');
            } catch (e) { }
            relayout();
        });
    });

    show();
}

function assistVelocity(level) {
    if (!level || level <= 1) return 300;
    if (level <= 10) return 300 + (level - 1) * (150 / 9);
    if (level <= 16) return 450 + (level - 10) * (150 / 6);
    if (level <= 23) return 600 + (level - 16) * (100 / 7);
    return 700;
}

function readStrings(root) {
    var block = ownPart(root, '[data-stepchart-strings]');
    try { return block ? JSON.parse(block.textContent) : {}; } catch (e) { return {}; }
}

async function fetchJson(url) {
    try {
        var response = await fetch(url, { headers: { Accept: 'application/json' } });
        return response.ok ? await response.json() : null;
    } catch (e) {
        return null;
    }
}

function noteColor(view, row, panel) {
    var lane = panel % 5;
    return lane === 2 ? view.colors.center : (lane === 1 || lane === 3 ? view.colors.upper : view.colors.lower);
}

function holdColor(view, hold) {
    return noteColor(view, null, hold.p);
}

function fmt(t) {
    var m = Math.floor(t / 60), s = Math.floor(t % 60);
    return m + ':' + (s < 10 ? '0' : '') + s;
}

function drawStrip(view) {
    var inner = view.box.firstChild;
    inner.innerHTML = '';
    if (view.tileObserver) view.tileObserver.disconnect();
    var TILE = 3000;
    var dpr = Math.min(window.devicePixelRatio || 1, 1.5);

    var byPlaceholder = new Map();
    for (var k = 0; k * TILE < view.height; k++) {
        var tileH = Math.min(TILE, view.height - k * TILE);
        var placeholder = document.createElement('div');
        placeholder.style.height = tileH + 'px';
        inner.appendChild(placeholder);
        byPlaceholder.set(placeholder, { top: k * TILE, h: tileH, drawn: false, el: placeholder });
    }

    function paint(tile) {
        if (tile.drawn) return;
        tile.drawn = true;
        var canvas = document.createElement('canvas');
        canvas.width = Math.round(view.width * dpr);
        canvas.height = Math.round(tile.h * dpr);
        canvas.style.width = view.width + 'px';
        canvas.style.height = tile.h + 'px';
        tile.el.appendChild(canvas);
        tile.canvas = canvas;
        var ctx = canvas.getContext('2d');
        ctx.scale(dpr, dpr);
        ctx.translate(0, -tile.top);
        drawTile(view, ctx, tile.top, tile.top + tile.h);
    }

    function free(tile) {
        if (!tile.drawn) return;
        tile.drawn = false;
        tile.canvas = null;
        tile.el.innerHTML = '';
    }

    view.repaint = function () {
        byPlaceholder.forEach(function (tile) {
            if (!tile.drawn || !tile.canvas) return;
            var ctx = tile.canvas.getContext('2d');
            ctx.setTransform(1, 0, 0, 1, 0, 0);
            ctx.clearRect(0, 0, tile.canvas.width, tile.canvas.height);
            ctx.scale(dpr, dpr);
            ctx.translate(0, -tile.top);
            drawTile(view, ctx, tile.top, tile.top + tile.h);
        });
    };

    view.tileObserver = new IntersectionObserver(function (entries) {
        entries.forEach(function (entry) {
            var tile = byPlaceholder.get(entry.target);
            if (!tile) return;
            if (entry.isIntersecting) paint(tile); else free(tile);
        });
    }, { root: view.box, rootMargin: '1500px 0px' });
    byPlaceholder.forEach(function (tile) { view.tileObserver.observe(tile.el); });
}

function drawTile(view, ctx, y0, y1) {
    var s = view.scale;
    var tMin = view.t0 + (y0 - 60) / s.pps;
    var tMax = view.t0 + (y1 + 60) / s.pps;

    ctx.fillStyle = 'rgba(255,255,255,.03)';
    ctx.fillRect(s.gutter, y0, view.stripW, y1 - y0);
    ctx.lineWidth = 1;
    [0, view.panels === 10 ? 5 : -1, view.panels].forEach(function (c) {
        if (c < 0) return;
        ctx.strokeStyle = c === 5 ? 'rgba(255,255,255,.16)' : 'rgba(255,255,255,.10)';
        ctx.beginPath();
        ctx.moveTo(s.gutter + c * s.colW + 0.5, y0);
        ctx.lineTo(s.gutter + c * s.colW + 0.5, y1);
        ctx.stroke();
    });

    ctx.font = s.font + 'px monospace';
    ctx.textBaseline = 'middle';
    for (var t = Math.ceil(view.t0 / 5) * 5; t <= view.duration; t += 5) {
        var ry = view.yOf(t);
        if (ry < y0 - 30 || ry > y1 + 30) continue;
        ctx.strokeStyle = 'rgba(255,255,255,.06)';
        ctx.beginPath();
        ctx.moveTo(s.gutter - 4, ry + 0.5);
        ctx.lineTo(view.width - 4, ry + 0.5);
        ctx.stroke();
        ctx.fillStyle = view.colors.inkMuted;
        if (view.narrow) {
            ctx.save();
            ctx.translate(s.gutter * 0.3, ry);
            ctx.rotate(-Math.PI / 2);
            ctx.textAlign = 'center';
            ctx.fillText(fmt(t), 0, 0);
            ctx.restore();
        } else {
            ctx.textAlign = 'right';
            ctx.fillText(fmt(t), s.gutter - 8, ry);
        }
    }

    view.segments.forEach(function (segment) {
        var ry = view.yOf(segment.s);
        if (ry < y0 - 30 || ry > y1 + 30 || segment.s <= 0) return;
        ctx.strokeStyle = view.colors.accent;
        ctx.globalAlpha = 0.35;
        ctx.setLineDash([5, 5]);
        ctx.beginPath();
        ctx.moveTo(s.gutter, ry + 0.5);
        ctx.lineTo(s.gutter + view.stripW, ry + 0.5);
        ctx.stroke();
        ctx.setLineDash([]);
        ctx.globalAlpha = 1;
    });

    drawSecondLines(view, ctx, y0, y1);

    view.holds.forEach(function (hold) {
        if (hold.e < tMin || hold.s > tMax) return;
        var x = s.gutter + hold.p * s.colW + s.colW / 2;
        var hy0 = view.yOf(hold.s);
        var hy1 = view.yOf(hold.e);
        var color = holdColorFor(view, hold);
        ctx.fillStyle = color;
        ctx.globalAlpha = 0.26;
        var bw = s.arrow * 0.55;
        roundRect(ctx, x - bw / 2, hy0, bw, Math.max(hy1 - hy0, 1), bw / 2);
        ctx.fill();
        ctx.globalAlpha = 1;
        ctx.beginPath();
        ctx.arc(x, hy1, s.arrow * 0.2, 0, Math.PI * 2);
        ctx.fill();
        drawArrow(ctx, x, hy0, s.arrow, hold.p, color);
    });

    view.rows.forEach(function (row) {
        if (row.t < tMin || row.t > tMax) return;
        for (var p = 0; p < view.panels; p++) {
            if (!(row.m & (1 << p))) continue;
            drawArrow(ctx, s.gutter + p * s.colW + s.colW / 2, view.yOf(row.t), s.arrow, p,
                rowColorFor(view, row, p));
        }
    });

    drawRail(view, ctx, y0, y1);
    drawMarks(view, ctx, y0, y1);
}

function finishedText(view, n) {
    return n === 1
        ? (view.strings.finishedOne || '1 broken run made it to the end')
        : (view.strings.finishedMany || '{0} broken runs made it to the end')
            .replace('{0}', n);
}

function pinX(view, pin) {
    if (view.narrow) return Math.max(9, view.scale.gutter * 0.72);
    return pin.cause === 'pass'
        ? view.railX + (view.scale.railW >= 90 ? 56 : 44)
        : view.railX + (view.scale.railW >= 90 ? 24 : 18);
}

function drawRail(view, ctx, y0, y1) {
    if (!view.breaks) return;
    if (!view.narrow) {
        ctx.strokeStyle = 'rgba(255,255,255,.12)';
        ctx.lineWidth = 1;
        ctx.beginPath();
        ctx.moveTo(view.railX + 0.5, y0);
        ctx.lineTo(view.railX + 0.5, y1);
        ctx.stroke();
    }

    view.pinMarks.forEach(function (pin) {
        var y = view.yOf(pin.t) + (pin.dy || 0);
        if (y < y0 - 24 || y > y1 + 24) return;
        var big = pin.n > 1;
        var r = big ? 9.5 : 5;
        var px = pinX(view, pin);
        if (!view.narrow) {
            ctx.strokeStyle = pin.color;
            ctx.lineWidth = 1.6;
            ctx.beginPath();
            ctx.moveTo(view.railX, y + 0.5);
            ctx.lineTo(px - r, y + 0.5);
            ctx.stroke();
            ctx.fillStyle = pin.color;
            ctx.beginPath();
            ctx.arc(view.railX, y, 2.6, 0, Math.PI * 2);
            ctx.fill();
        }
        ctx.fillStyle = pin.color;
        ctx.beginPath();
        ctx.arc(px, y, r, 0, Math.PI * 2);
        ctx.fill();
        if (big) {
            ctx.fillStyle = 'rgba(10,10,14,.92)';
            ctx.font = '700 10px sans-serif';
            ctx.textAlign = 'center';
            ctx.textBaseline = 'middle';
            ctx.fillText('\u00d7' + pin.n, px, y + 0.5);
        }
    });

    ctx.strokeStyle = view.colors.you;
    ctx.lineWidth = 2;
    var yourX = view.narrow ? Math.max(9, view.scale.gutter * 0.72) : view.railX;
    view.breaks.yours.forEach(function (t) {
        var y = view.yOf(t);
        if (y < y0 - 12 || y > y1 + 12) return;
        ctx.save();
        ctx.translate(yourX, y);
        ctx.rotate(Math.PI / 4);
        ctx.strokeRect(-4.5, -4.5, 9, 9);
        ctx.restore();
    });
}

async function loadBreaks(view, chartId, mix) {
    var breaks = await fetchJson('/Charts/StepChart/' + chartId + '/Breaks?mix=' + encodeURIComponent(mix));
    if (!breaks || (breaks.total === 0 && !breaks.unplaced && !breaks.finished)) return;

    view.colors.life = view.token('--life-danger');
    view.colors.walk = view.token('--step-walkoff');
    view.colors.pass = view.token('--step-pass');
    view.colors.you = view.token('--step-you');
    view.breaks = breaks;

    view.pinMarks = breaks.pins.map(function (pin) {
        return {
            t: pin.t, n: pin.n, from: pin.from, to: pin.to, cause: pin.cause,
            cmds: pin.cmds || [],
            color: pin.cause === 'pass' ? view.colors.pass
                : pin.cause === 'walk' ? view.colors.walk
                    : view.colors.life
        };
    });

    if (breaks.finished > 0)
        view.pinMarks.push({
            t: view.lastNote, dy: 16, n: breaks.finished, from: view.lastNote, to: view.lastNote,
            cause: 'fin', cmds: [], color: view.colors.inkMuted
        });

    view.drawMinimapPins = function (ctx, yOf, W) {
        view.pinMarks.forEach(function (pin) {
            ctx.fillStyle = pin.color;
            ctx.fillRect(W - 12, yOf(pin.t) + (pin.dy ? 2 : 0) - 1, 10,
                Math.max(2, Math.min(1 + pin.n, 5)));
        });
        ctx.fillStyle = view.colors.you;
        view.breaks.yours.forEach(function (t) {
            ctx.fillRect(W - 5, yOf(t), 4, 2);
        });
    };

    drawStrip(view);
    if (view.repaintMinimap) view.repaintMinimap();
    renderLegend(view);
    bindPinTips(view);
}

function rowColorFor(view, row, panel) {
    if (view.mode === 'foot')
        return (row.l & (1 << panel)) ? view.colors.footL : view.colors.footR;
    return noteColor(view, row, panel);
}

function holdColorFor(view, hold) {
    if (view.mode === 'foot') return hold.left ? view.colors.footL : view.colors.footR;
    return holdColor(view, hold);
}

function initModes(view) {
    var buttons = ownParts(view.root, '[data-stepchart-mode]');
    if (buttons.length === 0) return;

    var saved = null;
    try { saved = window.localStorage.getItem('stepchart-mode'); } catch (e) { }
    if (saved === 'foot') view.mode = saved;

    function apply() {
        buttons.forEach(function (button) {
            button.setAttribute('aria-pressed',
                button.getAttribute('data-stepchart-mode') === view.mode ? 'true' : 'false');
        });
        drawStrip(view);
        renderLegend(view);
    }

    buttons.forEach(function (button) {
        var mode = button.getAttribute('data-stepchart-mode');
        button.addEventListener('click', function () {
            if (view.mode === mode) return;
            view.mode = mode;
            try { window.localStorage.setItem('stepchart-mode', mode); } catch (e) { }
            apply();
        });
    });

    if (view.mode !== 'arrow') apply();
}

var CORNER_SIGNS = { 0: [-1, 1], 1: [-1, -1], 3: [1, -1], 4: [1, 1] };

function drawArrow(ctx, x, y, size, panel, color) {
    var lane = panel % 5;
    ctx.save();
    ctx.translate(x, y);
    ctx.fillStyle = color;
    ctx.strokeStyle = 'rgba(255,255,255,.55)';
    ctx.lineWidth = 1.3;
    var h = size * 0.5 - 0.75;

    if (lane === 2) {
        var k = size * 0.29;
        ctx.beginPath();
        ctx.moveTo(-h + k, -h);
        ctx.lineTo(h - k, -h);
        ctx.lineTo(h, -h + k);
        ctx.lineTo(h, h - k);
        ctx.lineTo(h - k, h);
        ctx.lineTo(-h + k, h);
        ctx.lineTo(-h, h - k);
        ctx.lineTo(-h, -h + k);
        ctx.closePath();
        ctx.fill();
        ctx.stroke();
    } else {
        ctx.scale(CORNER_SIGNS[lane][0], CORNER_SIGNS[lane][1]);
        var u = h * 2;
        var P = function (a, b) { return [h - a * u, h - b * u]; };
        var poly = function (pts) {
            ctx.beginPath();
            pts.forEach(function (p, i) { i ? ctx.lineTo(p[0], p[1]) : ctx.moveTo(p[0], p[1]); });
            ctx.closePath();
            ctx.fill();
            ctx.stroke();
        };
        var l = 0.78, c = 0.20;
        poly([P(0, 0), P(l, 0), P(l - c, c), P(c, c), P(c, l - c), P(0, l)]);
        var rib = function (r0, r1, L) {
            poly([P(r0, r0), P(L - r0, r0), P(L - r1, r1), P(r1, r1), P(r1, L - r1), P(r0, L - r0)]);
        };
        rib(0.28, 0.42, 0.94);
        rib(0.50, 0.64, 1.30);
    }
    ctx.restore();
}

function roundRect(ctx, x, y, w, h, r) {
    ctx.beginPath();
    if (ctx.roundRect) ctx.roundRect(x, y, w, h, r); else ctx.rect(x, y, w, h);
}

function initMinimap(view) {
    var canvas = ownPart(view.root, '[data-stepchart-minimap]');
    if (!canvas) return;

    var W = canvas.clientWidth || 92, H = canvas.clientHeight || 600;
    var dpr = Math.min(window.devicePixelRatio || 1, 2);
    canvas.width = W * dpr;
    canvas.height = H * dpr;
    var ctx = canvas.getContext('2d');
    ctx.scale(dpr, dpr);
    var yOf = function (t) { return ((t - view.t0) / view.span) * (H - 8) + 4; };

    var seconds = Math.max(1, Math.ceil(view.span));
    var density = new Array(seconds).fill(0);
    view.rows.forEach(function (row) {
        density[Math.max(0, Math.min(seconds - 1, Math.floor(row.t - view.t0)))]++;
    });
    var maxDensity = Math.max.apply(null, density.concat([1]));

    var notable = notableOf(view);
    var tierOf = new Array(seconds).fill(null);
    if (notable.threshold != null) {
        var tiers = {
            red: view.token('--diff-underrated'),
            yellow: view.token('--diff-medium'),
            green: view.token('--diff-overrated')
        };
        view.segments.forEach(function (segment) {
            var color = segment === notable.spike ? tiers.red
                : segment.lvl == null ? null
                    : segment.lvl >= notable.threshold ? tiers.yellow
                        : segment.lvl >= notable.threshold - 3 ? tiers.green : null;
            if (!color) return;
            var last = Math.min(seconds, Math.ceil(segment.e - view.t0));
            for (var sec = Math.max(0, Math.floor(segment.s - view.t0)); sec < last; sec++)
                tierOf[sec] = color;
        });
    }

    view.repaintMinimap = function () {
        ctx.clearRect(0, 0, W, H);
        var barMax = Math.max(12, W - 16);
        for (var second = 0; second < seconds; second++) {
            var w = (density[second] / maxDensity) * barMax;
            if (w <= 0) continue;
            ctx.fillStyle = tierOf[second] || 'rgba(255,255,255,.16)';
            ctx.globalAlpha = tierOf[second] ? 0.9 : 1;
            ctx.fillRect(2, yOf(view.t0 + second), w, Math.max(1, (H - 8) / view.span));
        }
        ctx.globalAlpha = 1;
        if (view.drawMinimapPins) view.drawMinimapPins(ctx, yOf, W, H);
        drawMinimapMarks(view, ctx, yOf);
        ctx.strokeStyle = view.colors.accent;
        ctx.lineWidth = 1.5;
        var top = (view.box.scrollTop / view.height) * (H - 8) + 4;
        var viewportH = (view.box.clientHeight / view.height) * (H - 8);
        ctx.strokeRect(1.5, top, W - 3, viewportH);
    };

    var pending = null;
    view.box.addEventListener('scroll', function () {
        if (pending) return;
        pending = requestAnimationFrame(function () { pending = null; view.repaintMinimap(); });
    });
    canvas.addEventListener('click', function (e) {
        var rect = canvas.getBoundingClientRect();
        var fraction = (e.clientY - rect.top - 4) / (rect.height - 8);
        view.box.scrollTo({ top: fraction * view.height - view.box.clientHeight / 2, behavior: motion() });
    });
    view.repaintMinimap();
}

function motion() {
    return window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth';
}

var NotableWindow = 1.5;

function notableOf(view) {
    var peak = null;
    view.segments.forEach(function (segment) {
        if (segment.lvl == null) return;
        if (peak == null || segment.lvl > peak) peak = segment.lvl;
    });

    if (peak == null) return { spike: null, sections: [] };

    var threshold = Math.min(peak, view.meter != null ? view.meter : peak) - NotableWindow;
    var sections = view.segments.filter(function (segment) {
        return (segment.lvl != null && segment.lvl >= threshold) || segment.pace === 'vf';
    });
    var spike = null;
    sections.forEach(function (segment) {
        if (!spike && segment.lvl === peak) spike = segment;
    });
    return { spike: spike, sections: sections, threshold: threshold };
}

function sectionLabel(view, section) {
    var parts = [];
    if (section.badges && section.badges.length) parts.push(section.badges[0]);
    var pace = { vf: view.strings.veryFast || 'Very Fast', f: view.strings.fast || 'Fast',
        s: view.strings.slow || 'Slow', vs: view.strings.verySlow || 'Very Slow' }[section.pace];
    if (pace) parts.push(pace);
    return parts.join(' · ');
}

function buildChips(view) {
    var host = ownPart(view.root, '[data-stepchart-chips]');
    if (!host) return;
    host.innerHTML = '';
    view.chipSpans = [];

    var notable = notableOf(view);
    notable.sections.forEach(function (section) {
        var inner = sectionLabel(view, section);
        var label = section === notable.spike
            ? (inner
                ? (view.strings.spike || 'Difficulty Spike: {0}').replace('{0}', inner)
                : (view.strings.spike || 'Difficulty Spike: {0}').replace('{0}', '').replace(/[:：]\s*$/, ''))
            : inner;
        if (!label) return;
        var chip = addChip(view, host, section === notable.spike ? 'spike' : 'struct', label, section.s);
        view.chipSpans.push({ el: chip, s: section.s, e: section.e });
    });

    highlightChips(view);
}

function highlightChips(view) {
    if (!view.chipSpans) return;
    var top = view.t0 + (view.box.scrollTop - 12) / view.scale.pps;
    var bottom = view.t0 + (view.box.scrollTop + view.box.clientHeight - 12) / view.scale.pps;
    view.chipSpans.forEach(function (span) {
        span.el.classList.toggle('stepchart-chip-active', span.s < bottom && span.e > top);
    });
}

function addChip(view, host, kind, label, t, count) {
    var chip = document.createElement('button');
    chip.type = 'button';
    chip.className = 'stepchart-chip stepchart-chip-' + kind;
    var text = label + (count && count > 1 ? ' ×' + count : '');
    chip.innerHTML = '<i></i>' + escapeHtml(text) + ' <small>' + fmt(t) + '</small>';
    chip.addEventListener('click', function () {
        view.box.scrollTo({ top: Math.max(0, view.yOf(t) - 110), behavior: motion() });
        view.box.focus({ preventScroll: true });
    });
    host.appendChild(chip);
    return chip;
}

function escapeHtml(text) {
    var div = document.createElement('div');
    div.textContent = text;
    return div.innerHTML;
}

function renderLegend(view) {
    var host = ownPart(view.root, '[data-stepchart-legend]');
    if (!host) return;
    host.innerHTML = '';
    if (view.mode === 'foot') {
        legendEntry(host, view.colors.footL, view.strings.leftFoot || 'Left foot');
        legendEntry(host, view.colors.footR, view.strings.rightFoot || 'Right foot');
    } else {
        legendEntry(host, view.colors.upper, view.strings.upper || 'Upper');
        legendEntry(host, view.colors.lower, view.strings.lower || 'Lower');
        legendEntry(host, view.colors.center, view.strings.center || 'Center');
    }

    if (view.breaks && view.breaks.total > 0) {
        if (view.breaks.life > 0) {
            if (view.isPhoenix2) {
                var lifeSpan = legendEntry(host, view.colors.life, '');
                var passImg = document.createElement('img');
                passImg.className = 'stepchart-legend-cmd';
                passImg.src = CommandArtRoot + 'Pass_Plate_G.png';
                passImg.alt = view.strings.passG || 'Pass G';
                lifeSpan.appendChild(passImg);
            } else {
                legendEntry(host, view.colors.life, view.strings.lifeBreak || 'Life Bar Break');
            }
        }
        if (view.breaks.walk > 0)
            legendEntry(host, view.colors.walk, view.strings.walkOff || 'Walk off');
        if (view.breaks.pass > 0)
            legendEntry(host, view.colors.pass, view.strings.stagePass || 'Stage Pass');
        if (view.breaks.yours.length > 0)
            legendEntry(host, view.colors.you, view.strings.yourRuns || 'Your runs');
    }
}

var CommandArtRoot = 'https://piuimages.arroweclip.se/commands/';

function bindPinTips(view) {
    if (view.tipBound) return;
    view.tipBound = true;
    var tip = document.createElement('div');
    tip.className = 'stepchart-tip';
    tip.hidden = true;
    var overlaid = view.root.closest('dialog') !== null;
    if (overlaid) tip.popover = 'manual';
    (overlaid ? view.root : document.body).appendChild(tip);

    function showTip(on) {
        tip.hidden = !on;
        if (overlaid && on !== tip.matches(':popover-open')) tip.togglePopover(on);
    }

    view.box.addEventListener('mousemove', function (e) {
        var rect = view.box.getBoundingClientRect();
        var x = e.clientX - rect.left + view.box.scrollLeft;
        var y = e.clientY - rect.top + view.box.scrollTop;
        var hit = null;
        for (var i = 0; view.pinMarks && i < view.pinMarks.length; i++) {
            var pin = view.pinMarks[i];
            var r = (pin.n > 1 ? 9.5 : 5) + 5;
            var dx = x - pinX(view, pin);
            var dy = y - view.yOf(pin.t) - (pin.dy || 0);
            if (dx * dx + dy * dy <= r * r) { hit = pin; break; }
        }

        if (!hit) {
            var group = hitMark(view, x, y);
            hoverSecond(view, x, y, group == null);
            if (group !== view.hoverGroup) { view.hoverGroup = group; view.repaint(); }
            if (group) {
                tip.innerHTML = markTipHtml(view, group);
                showTip(true);
                tip.style.left = Math.min(e.clientX + 14, window.innerWidth - tip.offsetWidth - 12) + 'px';
                tip.style.top = (e.clientY + 14) + 'px';
                return;
            }
            showTip(false);
            return;
        }
        hoverSecond(view, x, y, false);
        var range = hit.n > 1 && hit.from !== hit.to ? fmt(hit.from) + '\u2013' + fmt(hit.to) : fmt(hit.t);
        var count = hit.n > 1 ? ' \u00d7' + hit.n : '';
        var body;
        if (hit.cause === 'fin') {
            body = '<b>' + escapeHtml(finishedText(view, hit.n)) + '</b>';
        } else if (hit.cause === 'pass' && hit.cmds.length) {
            body = hit.cmds.map(function (cmd) {
                return '<img class="stepchart-tip-cmd" alt="' + escapeHtml(cmd) +
                    '" src="' + CommandArtRoot + encodeURI(cmd) + '.png">';
            }).join('') + escapeHtml(count);
        } else if (hit.cause === 'pass') {
            body = '<b>' + escapeHtml((view.strings.unknownBreak || 'Unknown Break') + count) + '</b>';
        } else if (hit.cause === 'walk') {
            body = '<b>' + escapeHtml((view.strings.walkOff || 'Walk off') + count) + '</b>';
        } else if (view.isPhoenix2) {
            body = '<img class="stepchart-tip-cmd" alt="' + escapeHtml(view.strings.passG || 'Pass G') +
                '" src="' + CommandArtRoot + 'Pass_Plate_G.png">' + escapeHtml(count);
        } else {
            body = '<b>' + escapeHtml((view.strings.lifeBreak || 'Life Bar Break') + count) + '</b>';
        }

        tip.innerHTML = '<div class="stepchart-tip-time">' + range + '</div>' + body;
        showTip(true);
        tip.style.left = Math.min(e.clientX + 14, window.innerWidth - tip.offsetWidth - 12) + 'px';
        tip.style.top = (e.clientY + 14) + 'px';
    });
    view.box.addEventListener('mouseleave', function () {
        showTip(false);
        hoverSecond(view, 0, 0, false);
        if (view.hoverGroup) { view.hoverGroup = null; view.repaint(); }
    });
}

function legendEntry(host, color, label) {
    var span = document.createElement('span');
    span.className = 'stepchart-legend-entry';
    var dot = document.createElement('i');
    dot.style.background = color;
    span.appendChild(dot);
    span.appendChild(document.createTextNode(label));
    host.appendChild(span);
    return span;
}

function commentX(view) {
    if (view.narrow) return view.railX + 9;
    return view.railX + (view.scale.railW >= 90 ? 78 : 64);
}

function regroupMarks(view) {
    var groups = {};
    (view.marks || []).forEach(function (mark) {
        var t = Number(mark.t);
        var key = t.toFixed(3) + (mark.note ? ':n' : '');
        (groups[key] = groups[key] || { t: t, note: !!mark.note, items: [] }).items.push(mark);
    });
    view.markGroups = Object.keys(groups)
        .map(function (key) { return groups[key]; })
        .sort(function (a, b) { return a.t - b.t; });
}

function groupOf(view, id) {
    if (id == null || !view.markGroups) return null;
    for (var i = 0; i < view.markGroups.length; i++) {
        if (view.markGroups[i].items.some(function (mark) { return mark.id === id; })) return view.markGroups[i];
    }
    return null;
}

function currentGroup(view) {
    return groupOf(view, view.cur);
}

function drawSecondLines(view, ctx, y0, y1) {
    var s = view.scale;
    var line = function (t, color, width, alpha) {
        var y = view.yOf(t);
        if (y < y0 - 4 || y > y1 + 4) return;
        ctx.globalAlpha = alpha;
        ctx.fillStyle = color;
        ctx.fillRect(s.gutter, y - width / 2, view.stripW, width);
        ctx.globalAlpha = 1;
    };
    if (view.pick != null) { line(view.pick, view.colors.accent, 1.5, 1); return; }
    if (view.transientAt != null) line(view.transientAt, view.colors.accent, 1, 0.7);
    var current = currentGroup(view);
    if (current) line(current.t, current.note ? view.colors.you : view.colors.accent, 1, 0.6);
}

function drawBubble(ctx, x, y, look) {
    var w = look.big ? 22 : 18, h = look.big ? 16 : 14;
    ctx.save();
    ctx.lineWidth = 1.5;
    ctx.fillStyle = look.fill;
    ctx.strokeStyle = look.stroke;
    roundRect(ctx, x - w / 2, y - h / 2, w, h, 5);
    ctx.fill();
    ctx.stroke();
    ctx.beginPath();
    ctx.moveTo(x - w / 2 + 4, y + h / 2 - 1);
    ctx.lineTo(x - w / 2 + 2, y + h / 2 + 5);
    ctx.lineTo(x - w / 2 + 9, y + h / 2 - 1);
    ctx.closePath();
    ctx.fill();
    ctx.beginPath();
    ctx.moveTo(x - w / 2 + 4, y + h / 2 - 0.2);
    ctx.lineTo(x - w / 2 + 2, y + h / 2 + 5);
    ctx.lineTo(x - w / 2 + 9, y + h / 2 - 0.2);
    ctx.stroke();
    if (look.label) {
        ctx.fillStyle = look.text;
        ctx.font = '700 9.5px sans-serif';
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';
        ctx.fillText(look.label, x, y + 0.5);
    } else {
        ctx.strokeStyle = look.text;
        ctx.lineWidth = 1.4;
        ctx.beginPath();
        ctx.moveTo(x - 5, y - 2);
        ctx.lineTo(x + 5, y - 2);
        ctx.moveTo(x - 5, y + 2);
        ctx.lineTo(x + 2, y + 2);
        ctx.stroke();
    }
    ctx.restore();
}

function drawMarks(view, ctx, y0, y1) {
    if (!view.markGroups || (view.markGroups.length === 0 && view.pick == null)) return;
    var cx = commentX(view);
    var edge = view.scale.gutter + view.stripW;
    var current = view.pick == null ? currentGroup(view) : null;

    view.markGroups.forEach(function (group) {
        var y = view.yOf(group.t);
        if (y < y0 - 30 || y > y1 + 30) return;
        var selected = group === current;
        var hovered = group === view.hoverGroup;
        var stroke = group.note ? view.colors.you
            : selected ? view.colors.accent
                : hovered ? view.colors.ink : view.colors.inkMuted;
        var fill = selected && !group.note ? view.colors.accent : view.colors.surfaceMuted;
        var text = group.note ? view.colors.you : selected ? view.colors.bg : view.colors.ink;
        ctx.globalAlpha = selected ? 0.9 : 0.45;
        ctx.fillStyle = stroke;
        ctx.fillRect(edge, y - 0.5, Math.max(0, cx - 9 - edge), 1);
        ctx.globalAlpha = 1;
        drawBubble(ctx, cx, y, {
            big: group.items.length > 1, fill: fill, stroke: stroke, text: text,
            label: group.items.length > 1 ? '\u00d7' + group.items.length : null
        });
    });

    if (view.pick != null) {
        var py = view.yOf(view.pick);
        if (py >= y0 - 30 && py <= y1 + 30) {
            ctx.fillStyle = view.colors.accent;
            ctx.fillRect(edge, py - 0.75, Math.max(0, cx - 9 - edge), 1.5);
            drawBubble(ctx, cx, py, {
                big: false, fill: view.colors.surfaceMuted, stroke: view.colors.accent,
                text: view.colors.accent, label: '+'
            });
            if (!view.narrow) {
                ctx.fillStyle = view.colors.accent;
                ctx.font = '600 ' + view.scale.font + 'px sans-serif';
                ctx.textAlign = 'right';
                ctx.textBaseline = 'middle';
                ctx.fillText(fmt(view.pick), view.scale.gutter - 8, py - 8);
            }
        }
    }
}

function drawMinimapMarks(view, ctx, yOf) {
    if (!view.markGroups) return;
    var current = view.pick == null ? currentGroup(view) : null;
    view.markGroups.forEach(function (group) {
        var selected = group === current;
        ctx.globalAlpha = selected || group.note ? 1 : 0.7;
        ctx.fillStyle = group.note ? view.colors.you : selected ? view.colors.accent : view.colors.ink;
        ctx.fillRect(0, yOf(group.t) - 1.5, selected ? 5 : 4, 3);
    });
    ctx.globalAlpha = 1;
    if (view.pick != null) {
        ctx.fillStyle = view.colors.accent;
        ctx.fillRect(0, yOf(view.pick) - 1.5, 5, 3);
    }
}

function hitMark(view, x, y) {
    if (!view.markGroups) return null;
    var cx = commentX(view);
    for (var i = view.markGroups.length - 1; i >= 0; i--) {
        var group = view.markGroups[i];
        var r = group.items.length > 1 ? 13 : 11;
        if (Math.abs(x - cx) <= r && Math.abs(y - view.yOf(group.t)) <= r) return group;
    }
    return null;
}

function markTipHtml(view, group) {
    var mark = group.items[0];
    var foot = mark.tally || '';
    if (group.items.length > 1) foot += (foot ? ' \u00b7 ' : '') + '+' + (group.items.length - 1);
    return '<div class="stepchart-tip-time">' + fmt(group.t) + '</div>' +
        '<div class="stepchart-tip-who">' + escapeHtml(mark.who || '') +
        (mark.ago ? '<small>' + escapeHtml(mark.ago) + '</small>' : '') + '</div>' +
        '<div class="stepchart-tip-excerpt">' + escapeHtml(mark.excerpt || '') + '</div>' +
        (foot ? '<div class="stepchart-tip-foot">' + escapeHtml(foot) + '</div>' : '');
}

function snapSecond(view, t) {
    var best = null, bestDistance = 0.12;
    for (var i = 0; i < view.rows.length; i++) {
        var d = Math.abs(view.rows[i].t - t);
        if (d <= bestDistance) { best = view.rows[i].t; bestDistance = d; }
    }
    for (var j = 0; j < view.holds.length; j++) {
        var dh = Math.abs(view.holds[j].s - t);
        if (dh <= bestDistance) { best = view.holds[j].s; bestDistance = dh; }
    }
    if (best != null) return best;
    return Math.max(view.t0, Math.min(view.lastNote, Math.round(t * 20) / 20));
}

function panelHeight(view) {
    return view.panelEl ? view.panelEl.offsetHeight : 0;
}

function layoutPanel(view) {
    var panel = view.panelEl;
    if (panel) {
        var root = view.root;
        var viewer = ownPart(root, '.stepchart-viewer');
        var minicol = ownPart(root, '.stepchart-minicol');
        var box = view.box;
        if (viewer && box.offsetParent) {
            var left = viewer.offsetLeft + box.offsetLeft;
            var right = minicol && minicol.offsetWidth > 0
                ? viewer.offsetLeft + minicol.offsetLeft + minicol.offsetWidth
                : left + box.offsetWidth;
            panel.style.left = left + 'px';
            panel.style.width = (right - left) + 'px';
            panel.style.bottom = (root.offsetHeight - (viewer.offsetTop + box.offsetTop + box.offsetHeight)) + 'px';
            panel.classList.add('sc-panel-placed');
        }
    }
    var inner = view.box.firstChild;
    if (inner) inner.style.paddingBottom = panelHeight(view) + 'px';
}

function viewportCenter(view) {
    return view.tOf(view.box.scrollTop + (view.box.clientHeight - panelHeight(view)) / 2);
}

function centerOn(view, t) {
    view.box.scrollTo({
        top: Math.max(0, view.yOf(t) - (view.box.clientHeight - panelHeight(view)) / 2),
        behavior: motion()
    });
}

function repaintAll(view) {
    if (view.repaint) view.repaint();
    if (view.repaintMinimap) view.repaintMinimap();
}

function followStrip(view, force) {
    if (!view.host || view.pick != null || (view.pinned && !force) || !view.markGroups.length) return;
    var center = view.aim != null ? view.aim : viewportCenter(view);
    var best = null, bestDistance = Infinity;
    view.markGroups.forEach(function (group) {
        var d = Math.abs(group.t - center);
        if (d < bestDistance) { bestDistance = d; best = group; }
    });
    if (!best || best.items.some(function (mark) { return mark.id === view.cur; })) return;
    view.cur = best.items[0].id;
    if (view.aim == null) view.transientAt = null;
    repaintAll(view);
    view.host.invokeMethodAsync('OnFollow', view.cur);
}

function boxPoint(view, e) {
    var rect = view.box.getBoundingClientRect();
    return { x: e.clientX - rect.left + view.box.scrollLeft, y: e.clientY - rect.top + view.box.scrollTop };
}

function pickSecond(view, t) {
    if (!view.host) return;
    view.pick = t;
    view.aim = null;
    view.transientAt = null;
    hoverSecond(view, 0, 0, false);
    repaintAll(view);
    view.host.invokeMethodAsync('OnPick', t);
}

function selectGroup(view, group, tell) {
    view.cur = group.items[0].id;
    view.pinned = true;
    view.aim = null;
    view.transientAt = null;
    centerOn(view, group.t);
    repaintAll(view);
    if (tell && view.host) view.host.invokeMethodAsync('OnSelect', view.cur);
}

function hoverSecond(view, x, y, show) {
    var inner = view.box.firstChild;
    if (!inner) return;
    var el = view.cursorEl;
    if (!el || el.parentNode !== inner) {
        el = document.createElement('div');
        el.className = 'stepchart-second';
        el.innerHTML = '<span></span>';
        inner.style.position = 'relative';
        inner.appendChild(el);
        view.cursorEl = el;
    }
    var inside = show && view.host && view.pick == null
        && x >= view.scale.gutter && x <= view.scale.gutter + view.stripW
        && y < view.box.scrollTop + view.box.clientHeight - panelHeight(view);
    if (!inside) { el.style.display = 'none'; return; }
    el.style.display = 'block';
    el.style.top = y + 'px';
    el.firstChild.textContent = fmt(snapSecond(view, view.tOf(y)));
    el.firstChild.style.left = Math.min(view.railX + 4, view.width - 44) + 'px';
}

function initComments(view) {
    var box = view.box;
    view.tOf = function (y) { return view.t0 + (y - 12) / view.scale.pps; };
    regroupMarks(view);

    box.addEventListener('scroll', function () {
        if (view.followPending) return;
        view.followPending = requestAnimationFrame(function () {
            view.followPending = null;
            followStrip(view, false);
        });
    });
    ['wheel', 'touchmove', 'keydown'].forEach(function (name) {
        box.addEventListener(name, function () { view.pinned = false; view.aim = null; }, { passive: true });
    });

    box.addEventListener('click', function (e) {
        var p = boxPoint(view, e);
        var group = hitMark(view, p.x, p.y);
        if (group) selectGroup(view, group, true);
    });
    box.addEventListener('dblclick', function (e) {
        var p = boxPoint(view, e);
        if (hitMark(view, p.x, p.y)) return;
        pickSecond(view, snapSecond(view, view.tOf(p.y)));
    });
    box.addEventListener('keydown', function (e) {
        if (e.key !== 'Enter' || e.target !== box) return;
        e.preventDefault();
        pickSecond(view, snapSecond(view, viewportCenter(view)));
    });
    var lastTap = null;
    box.addEventListener('pointerup', function (e) {
        if (e.pointerType !== 'touch') return;
        var now = Date.now();
        var p = boxPoint(view, e);
        if (lastTap && now - lastTap.at < 320 && Math.abs(p.y - lastTap.y) < 24 && Math.abs(p.x - lastTap.x) < 24) {
            lastTap = null;
            if (!hitMark(view, p.x, p.y)) pickSecond(view, snapSecond(view, view.tOf(p.y)));
            return;
        }
        lastTap = { at: now, x: p.x, y: p.y };
    });
}

async function viewFor(panelElement) {
    var root = panelElement && panelElement.closest ? panelElement.closest('[data-stepchart]') : null;
    if (!root) return null;
    for (var i = 0; i < 100 && !root.stepChartReady; i++) {
        await new Promise(function (resolve) { setTimeout(resolve, 50); });
    }
    return root.stepChartReady ? await root.stepChartReady : null;
}

export async function bindPanel(panelElement, dotNetReference) {
    var view = await viewFor(panelElement);
    if (!view) return false;
    view.host = dotNetReference;
    view.panelEl = panelElement;
    layoutPanel(view);
    if (window.ResizeObserver) {
        view.panelObserver = new ResizeObserver(function () { layoutPanel(view); });
        view.panelObserver.observe(view.root);
        view.panelObserver.observe(panelElement);
    }
    followStrip(view, true);
    return true;
}

export async function unbindPanel(panelElement) {
    var view = await viewFor(panelElement);
    if (!view) return;
    if (view.panelObserver) { view.panelObserver.disconnect(); view.panelObserver = null; }
    view.host = null;
    view.panelEl = null;
}

export async function setMarks(panelElement, marks) {
    var view = await viewFor(panelElement);
    if (!view) return;
    view.marks = marks || [];
    regroupMarks(view);
    if (view.cur != null && !groupOf(view, view.cur)) view.cur = null;
    layoutPanel(view);
    repaintAll(view);
    followStrip(view, true);
}

export async function selectMark(panelElement, id) {
    var view = await viewFor(panelElement);
    if (!view) return;
    var group = groupOf(view, id);
    if (!group) return;
    view.cur = id;
    view.pinned = true;
    view.aim = null;
    view.transientAt = null;
    view.pick = null;
    centerOn(view, group.t);
    repaintAll(view);
}

export async function selectSecond(panelElement, t) {
    var view = await viewFor(panelElement);
    if (!view) return;
    var group = view.markGroups.filter(function (g) { return Math.abs(g.t - t) < 0.0005; })[0];
    if (group) { selectGroup(view, group, false); return; }
    view.transientAt = t;
    view.pinned = true;
    centerOn(view, t);
    repaintAll(view);
}

export async function bringTo(panelElement, t) {
    var view = await viewFor(panelElement);
    if (!view) return;
    view.aim = t;
    view.transientAt = t;
    view.pinned = true;
    centerOn(view, t);
    repaintAll(view);
    followStrip(view, true);
}

export async function clearPick(panelElement) {
    var view = await viewFor(panelElement);
    if (!view) return;
    view.pick = null;
    layoutPanel(view);
    repaintAll(view);
}
