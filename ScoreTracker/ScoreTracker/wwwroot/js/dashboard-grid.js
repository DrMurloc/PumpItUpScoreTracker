window.dashboardGrid = {
    _state: null,

    track: function (eventName) {
        if (window.clarity) window.clarity('event', eventName);
    },

    init: function (board, dotnetRef) {
        this.dispose();
        const state = { board: board, dotnetRef: dotnetRef, onDown: null };
        state.onDown = e => {
            const handle = e.target.closest('.dash-drag-handle');
            if (!handle || e.pointerType === 'touch') return;
            const cell = handle.closest('.dash-cell');
            if (!cell) return;
            e.preventDefault();
            this._start(state, cell, e);
        };
        board.addEventListener('pointerdown', state.onDown);
        this._state = state;
    },

    dispose: function () {
        if (!this._state) return;
        this._state.board.removeEventListener('pointerdown', this._state.onDown);
        this._state = null;
    },

    _cells: function (board) {
        return Array.from(board.querySelectorAll('.dash-cell'));
    },

    _start: function (state, cell, downEvent) {
        const board = state.board;
        const rect = cell.getBoundingClientRect();
        const ghost = cell.cloneNode(true);
        Object.assign(ghost.style, {
            position: 'fixed', left: rect.left + 'px', top: rect.top + 'px',
            width: rect.width + 'px', height: rect.height + 'px',
            opacity: '0.75', pointerEvents: 'none', zIndex: '2000', margin: '0'
        });
        document.body.appendChild(ghost);
        cell.classList.add('dash-dragging');

        const startX = downEvent.clientX;
        const startY = downEvent.clientY;
        let target = null;

        let inEndzone = false;

        const move = e => {
            ghost.style.transform = 'translate(' + (e.clientX - startX) + 'px,' + (e.clientY - startY) + 'px)';
            target = this._targetAt(board, cell, e.clientX, e.clientY);
            const r = board.getBoundingClientRect();
            inEndzone = !target && e.clientX >= r.left && e.clientX <= r.right
                && e.clientY >= r.top && e.clientY <= r.bottom;
            board.classList.toggle('dash-endzone', inEndzone);
            this._cells(board).forEach(c => c.classList.toggle('dash-swap-target', c === target));
        };
        const up = () => {
            document.removeEventListener('pointermove', move);
            document.removeEventListener('pointerup', up);
            ghost.remove();
            cell.classList.remove('dash-dragging');
            board.classList.remove('dash-endzone');
            this._cells(board).forEach(c => c.classList.remove('dash-swap-target'));
            if (target && cell.dataset.widgetId && target.dataset.widgetId)
                state.dotnetRef.invokeMethodAsync('OnWidgetSwapped',
                    cell.dataset.widgetId, target.dataset.widgetId);
            else if (inEndzone && cell.dataset.widgetId)
                state.dotnetRef.invokeMethodAsync('OnWidgetMovedToEnd', cell.dataset.widgetId);
        };
        document.addEventListener('pointermove', move);
        document.addEventListener('pointerup', up);
    },

    _targetAt: function (board, dragged, x, y) {
        for (const el of document.elementsFromPoint(x, y)) {
            if (!el.closest) continue;
            const cell = el.closest('.dash-cell');
            if (cell && cell !== dragged && board.contains(cell)) return cell;
        }
        return null;
    }
};

document.addEventListener('click', function (e) {
    const arrow = e.target.closest && e.target.closest('.dash-strip-arrow');
    if (!arrow) return;
    const wrap = arrow.closest('.dash-strip-wrap');
    const strip = wrap && wrap.querySelector('.dash-card-strip');
    if (!strip) return;
    const direction = arrow.classList.contains('dash-strip-arrow-left') ? -1 : 1;
    strip.scrollBy({ left: direction * strip.clientWidth * 0.8, behavior: 'smooth' });
});
