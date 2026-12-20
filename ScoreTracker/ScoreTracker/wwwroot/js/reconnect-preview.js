(function () {
    var STATES = [
        ['components-reconnect-show'],
        ['components-reconnect-show', 'components-reconnect-retrying'],
        ['components-reconnect-paused'],
        ['components-reconnect-failed'],
        ['components-reconnect-resume-failed'],
        ['components-reconnect-rejected']
    ];
    var i = -1;

    function modal() { return document.getElementById('components-reconnect-modal'); }

    function clear() {
        var m = modal();
        if (!m) return;
        m.className = '';
        i = -1;
    }

    function next() {
        var m = modal();
        if (!m) { console.warn('[reconnect-preview] no #components-reconnect-modal on this page'); return; }
        i = (i + 1) % STATES.length;
        m.className = STATES[i].join(' ');

        var attempt = document.getElementById('components-reconnect-current-attempt');
        var max = document.getElementById('components-reconnect-max-retries');
        if (attempt) attempt.innerText = '5';
        if (max) max.innerText = '12';

        console.log('[reconnect-preview] ' + (i + 1) + '/' + STATES.length + ' — ' + STATES[i].join(' '));
    }

    document.addEventListener('keydown', function (e) {
        if (!e.ctrlKey || !e.altKey) return;
        var k = (e.key || '').toLowerCase();
        if (k === 'r') { e.preventDefault(); next(); }
        else if (k === 'x') { e.preventDefault(); clear(); }
    });
})();
