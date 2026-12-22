(function () {
    'use strict';

    var page = document.querySelector('[data-pc-page]');
    if (!page) return;

    var lang = document.documentElement.lang || undefined;
    var GRADES = ['F', 'D', 'C', 'B', 'A', 'A+', 'AA', 'AA+', 'AAA', 'AAA+', 'S', 'S+', 'SS', 'SS+', 'SSS', 'SSS+'];

    function n0(v) { return Math.round(v).toLocaleString(lang); }
    function n2(v) { return v.toLocaleString(lang, { minimumFractionDigits: 2, maximumFractionDigits: 2 }); }
    function fmt(template) {
        var args = Array.prototype.slice.call(arguments, 1);
        return template.replace(/\{(\d+)\}/g, function (_, i) { return args[+i] === undefined ? '' : args[+i]; });
    }

    var buttons = page.querySelectorAll('[data-pc-type-button]');
    var blocks = page.querySelectorAll('[data-pc-type]');
    function setType(type) {
        blocks.forEach(function (b) { b.hidden = b.getAttribute('data-pc-type') !== type; });
        buttons.forEach(function (b) {
            b.setAttribute('aria-pressed', String(b.getAttribute('data-pc-type-button') === type));
        });
    }
    buttons.forEach(function (b) {
        b.addEventListener('click', function () { setType(b.getAttribute('data-pc-type-button')); });
    });

    var fifty = false;
    var repicks = [];
    var chartsButtons = page.querySelectorAll('[data-pc-charts-button]');
    var chartsLines = page.querySelectorAll('[data-pc-charts]');
    var cellTexts = Array.prototype.map.call(page.querySelectorAll('td[data-fifty]'), function (c) {
        return { cell: c, one: c.textContent, fifty: c.getAttribute('data-fifty') };
    });
    function setCharts(charts) {
        fifty = charts === '50';
        chartsLines.forEach(function (s) { s.hidden = s.getAttribute('data-pc-charts') !== charts; });
        chartsButtons.forEach(function (b) {
            b.setAttribute('aria-pressed', String(b.getAttribute('data-pc-charts-button') === charts));
        });
        cellTexts.forEach(function (t) { t.cell.textContent = fifty ? t.fifty : t.one; });
        repicks.forEach(function (repick) { repick(); });
    }
    chartsButtons.forEach(function (b) {
        b.addEventListener('click', function () { setCharts(b.getAttribute('data-pc-charts-button')); });
    });

    page.querySelectorAll('[data-pc-table]').forEach(function (table) {
        var section = table.closest('section');
        var cap = section ? section.querySelector('[data-pc-contour-cap]') : null;
        var prefix = table.getAttribute('data-pc-prefix') || '';
        var idle = cap ? Array.prototype.slice.call(cap.childNodes) : [];

        function clear() {
            table.querySelectorAll('td.pc-v').forEach(function (c) { c.classList.remove('pc-hit', 'pc-pick', 'pc-far'); });
            if (cap) cap.replaceChildren.apply(cap, idle);
        }

        function piece(tag, text, className) {
            var node = document.createElement(tag);
            if (className) node.className = className;
            node.textContent = text;
            return node;
        }

        function dotted(groups) {
            return groups.reduce(function (nodes, group, i) { return nodes.concat(i ? ' · ' : [], group); }, []);
        }

        function titles(cell) {
            var names = ['data-own-title', 'data-combined-title'].map(function (a) { return cell.getAttribute(a); }).filter(Boolean);
            if (!names.length) return [piece('span', cap.getAttribute('data-t-untitled'), 'pc-muted')];
            return [piece('span', cap.getAttribute('data-t-reaches'), 'pc-reach')]
                .concat(dotted(names.map(function (n) { return piece('span', n, 'pc-eq'); })));
        }

        function pick(cell) {
            var v = Number.parseFloat(cell.getAttribute('data-v'));
            var l0 = Number.parseInt(cell.getAttribute('data-l'), 10);
            var g0 = cell.getAttribute('data-g');
            var eqs = [];
            table.querySelectorAll('tbody tr').forEach(function (tr) {
                var cells = Array.prototype.filter.call(tr.querySelectorAll('td.pc-v'), function (c) { return c.hasAttribute('data-v'); });
                cells.forEach(function (c) { c.classList.remove('pc-hit', 'pc-pick', 'pc-far'); });
                if (!cells.length) return;
                var best = null, bd = Infinity;
                cells.forEach(function (c) {
                    var d = Math.abs(Number.parseFloat(c.getAttribute('data-v')) - v);
                    if (d < bd) { bd = d; best = c; }
                });
                var l = Number.parseInt(best.getAttribute('data-l'), 10);
                if (l === l0) { best.classList.add('pc-pick'); return; }
                var top = Number.parseFloat(cells[cells.length - 1].getAttribute('data-v'));
                var bottom = Number.parseFloat(cells[0].getAttribute('data-v'));
                if (top < v * 0.985 || bottom > v * 1.015) { cells.forEach(function (c) { c.classList.add('pc-far'); }); return; }
                best.classList.add('pc-hit');
                if (Math.abs(l - l0) <= 2 || Math.abs(Number.parseFloat(best.getAttribute('data-v')) - v) / v < 0.004) {
                    eqs.push({ l: l, g: best.getAttribute('data-g'), v: Number.parseFloat(best.getAttribute('data-v')), fifty: best.getAttribute('data-fifty') });
                }
            });
            if (!cap) return;
            eqs.sort(function (a, b) { return b.l - a.l; });
            var on = cap.getAttribute('data-t-on') || '{0} on {1}';
            var list = dotted(eqs.slice(0, 5).map(function (e) {
                return [piece('span', fmt(on, e.g, prefix + e.l), 'pc-eq'), piece('span', fifty ? e.fifty : n0(e.v), 'pc-muted')];
            }));
            if (!list.length) list = [piece('span', cap.getAttribute('data-t-none') || '', 'pc-muted')];
            var worth = fifty ? ' × 50 = ' + cell.getAttribute('data-fifty-exact') : ' = ' + n2(v);
            var clearButton = piece('button', cap.getAttribute('data-t-clear') || 'clear');
            clearButton.type = 'button';
            clearButton.addEventListener('click', clear);
            cap.replaceChildren.apply(cap, [piece('b', prefix + l0 + ' ' + g0 + worth)]
                .concat(fifty ? titles(cell) : [], piece('span', cap.getAttribute('data-t-closest') || ''), list, clearButton));
        }

        table.addEventListener('click', function (e) {
            var cell = e.target.closest('td.pc-v[data-v]');
            if (cell) pick(cell);
        });
        repicks.push(function () {
            var picked = table.querySelector('td.pc-pick');
            if (picked) pick(picked);
        });
    });

    page.querySelectorAll('[data-pc-calc]').forEach(function (form) {
        var block = form.querySelector('[data-pc-constants]');
        if (!block) return;
        var c;
        try { c = JSON.parse(block.textContent); } catch (err) { return; }
        var levelSel = form.querySelector('[data-pc-level]');
        var gradeSel = form.querySelector('[data-pc-grade]');
        var plateSel = form.querySelector('[data-pc-plate]');
        var out = form.querySelector('[data-pc-out]');
        var math = form.querySelector('[data-pc-math]');
        var eq = form.querySelector('[data-pc-eq]');
        var prefix = c.prefix || '';

        function value(level, grade, plate) {
            var base = c.levels[String(level)];
            if (base === undefined) return 0;
            var g = c.grades[grade];
            var p = c.plates[plate === undefined ? 'RG' : plate];
            return c.additive ? base * (g + p) : base * g * p;
        }

        function update() {
            var level = Number.parseInt(levelSel.value, 10);
            var grade = gradeSel.value;
            var plate = plateSel ? plateSel.value : 'RG';
            var v = value(level, grade, plate);
            var base = c.levels[String(level)];
            out.textContent = n2(v);
            if (math) {
                math.innerHTML = c.additive
                    ? '<i class="pc-t-level">' + n0(base) + '</i> × (<i class="pc-t-grade">' + c.grades[grade].toFixed(2) + '</i> + <i class="pc-t-plate">' + c.plates[plate].toFixed(3) + '</i>)' +
                      (c.singlesUp ? ' &nbsp;·&nbsp; ' + fmt(math.getAttribute('data-t-up') || 'Base({0})', level + 1) : '')
                    : '<i class="pc-t-level">' + n0(base) + '</i> × <i class="pc-t-grade">' + c.grades[grade].toFixed(2) + '</i>';
            }
            if (!eq) return;
            var items = [];
            [4, 3, 2, 1, -1, -2].forEach(function (d) {
                var l2 = level + d;
                if (c.levels[String(l2)] === undefined) return;
                var best = null, bd = Infinity;
                GRADES.forEach(function (g2) {
                    var v2 = value(l2, g2, 'RG');
                    var diff = Math.abs(v2 - v);
                    if (diff < bd) { bd = diff; best = { g: g2, v: v2 }; }
                });
                var top = value(l2, 'SSS+', c.additive ? 'PG' : 'RG');
                var bottom = value(l2, 'F', 'RG');
                var name = prefix + l2;
                if (v > top * 1.005) items.push('<span>' + fmt(eq.getAttribute('data-t-cant') || '{0} cannot reach it', '<b>' + name + '</b>', n0(top)) + '</span>');
                else if (v < bottom * 0.995) items.push('<span>' + fmt(eq.getAttribute('data-t-beats') || '{0} beats it at any pass', '<b>' + name + '</b>') + '</span>');
                else items.push('<span>' + fmt(eq.getAttribute('data-t-on') || '{0} on {1}', '<b>' + best.g + '</b>', '<b>' + name + '</b>') + ' <span class="pc-muted">' + n0(best.v) + '</span></span>');
            });
            eq.innerHTML = '<span class="pc-lbl">' + (eq.getAttribute('data-t-label') || '') + '</span>' + items.join('');
        }

        [levelSel, gradeSel, plateSel].forEach(function (s) { if (s) s.addEventListener('change', update); });
        update();
    });
})();
