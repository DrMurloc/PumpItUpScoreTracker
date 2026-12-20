(function () {
    var ref = null;

    window.challengeBoard = {
        register: function (dotNetRef) {
            ref = dotNetRef;
            document.documentElement.setAttribute('data-challenge-ready', '1');
        }
    };

    function applyDensity(button) {
        var value = button.getAttribute('data-den');
        var grid = document.querySelector('#weekly .challenge-grid');
        if (grid) grid.setAttribute('data-density', value);
        var group = button.closest('.challenge-den-group');
        if (group) {
            group.querySelectorAll('[data-den]').forEach(function (b) {
                b.classList.toggle('on', b === button);
            });
        }
        persist('Density__WeeklyCharts', value);
    }

    function persist(key, value) {
        var body = new URLSearchParams();
        body.set('key', key);
        body.set('value', value);
        fetch('/Preferences/Set', {
            method: 'POST',
            credentials: 'same-origin',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
            body: body.toString()
        }).catch(function () { });
    }

    function nameState(mutate) {
        var url = new URL(window.location.href);
        mutate(url.searchParams);
        history.replaceState(null, '', url);
    }

    function applyMonthlyType(button) {
        var value = button.getAttribute('data-mtype');
        var card = button.closest('.challenge-railcard') || document;
        card.querySelectorAll('[data-mtype]').forEach(function (b) {
            b.classList.toggle('on', b === button);
            b.setAttribute('aria-selected', b === button ? 'true' : 'false');
        });
        card.querySelectorAll('[data-mboard]').forEach(function (b) {
            b.hidden = b.getAttribute('data-mboard') !== value;
        });
        nameState(function (q) {
            if (value === 'Combined') q.delete('type');
            else q.set('type', value);
        });
    }

    function toggleShowAll() {
        var grid = document.querySelector('#weekly .challenge-grid');
        if (!grid) return;
        var filtered = grid.classList.toggle('suggested-only');
        nameState(function (q) {
            if (filtered) q.delete('suggested');
            else q.set('suggested', 'all');
        });
    }

    function applyRelevant(input) {
        var grid = document.querySelector('#weekly .challenge-grid');
        if (grid) grid.classList.toggle('relevant-on', input.checked);
        persist('WeeklyCharts__RelevantPlayers', input.checked ? 'true' : 'false');
    }

    document.addEventListener('change', function (e) {
        var relevant = e.target.closest('[data-challenge-relevant]');
        if (relevant) applyRelevant(relevant);
    });

    document.addEventListener('click', function (e) {
        var den = e.target.closest('[data-den]');
        if (den) {
            e.preventDefault();
            applyDensity(den);
            return;
        }
        var mtype = e.target.closest('[data-mtype]');
        if (mtype) {
            e.preventDefault();
            applyMonthlyType(mtype);
            return;
        }
        var showAll = e.target.closest('[data-challenge-showall]');
        if (showAll) {
            e.preventDefault();
            toggleShowAll();
            return;
        }
        var record = e.target.closest('[data-challenge-record]');
        var board = e.target.closest('[data-challenge-board]');
        var monthly = e.target.closest('[data-challenge-monthly]');
        var chart = e.target.closest('[data-challenge-chart]');
        var rotate = e.target.closest('[data-challenge-rotate]');
        if (!record && !board && !monthly && !chart && !rotate) return;
        if (!ref) {
            if (record || board || monthly || rotate) e.preventDefault();
            return;
        }
        e.preventDefault();
        if (record) {
            ref.invokeMethodAsync('OpenRecord', record.getAttribute('data-challenge-record'),
                record.hasAttribute('data-daily'));
        } else if (board) {
            ref.invokeMethodAsync('OpenBoard', board.getAttribute('data-challenge-board'),
                board.hasAttribute('data-daily'));
        } else if (monthly) {
            var active = document.querySelector('.challenge-seg-btn.on[data-mtype]');
            ref.invokeMethodAsync('OpenMonthly', active ? active.getAttribute('data-mtype') : 'Combined');
        } else if (chart) {
            ref.invokeMethodAsync('OpenChart', chart.getAttribute('data-challenge-chart'));
        } else if (rotate) {
            ref.invokeMethodAsync('OpenRotate');
        }
    });

    function announceDock() {
        if (document.querySelector('.page-dock') && window.shell) {
            window.shell.setDockState(true, false);
        }
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', announceDock);
    } else {
        announceDock();
    }
})();
