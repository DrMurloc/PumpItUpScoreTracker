window.recentPages = (() => {
    const MOST_KEPT = 20;

    const idsIn = list => Array.isArray(list)
        ? [...new Set(list.filter(id => typeof id === 'string'))].slice(0, MOST_KEPT)
        : [];

    function of(viewer) {
        const key = `recent-pages:${viewer ?? 'visitor'}`;
        let hasLeft = false;

        function read() {
            let kept = null;
            try {
                kept = JSON.parse(localStorage.getItem(key));
            } catch {
            }
            return { pages: idsIn(kept?.pages), folders: idsIn(kept?.folders) };
        }

        function write(kept) {
            try {
                localStorage.setItem(key, JSON.stringify(kept));
            } catch {
            }
        }

        function keep(kind, id) {
            if (hasLeft) return;
            const kept = read();
            write({ ...kept, [kind]: idsIn([id, ...kept[kind]]) });
        }

        function forget(kind, id) {
            const kept = read();
            write({ ...kept, [kind]: kept[kind].filter(each => each !== id) });
        }

        function clear() {
            try {
                localStorage.removeItem(key);
            } catch {
            }
        }

        function leave() {
            hasLeft = true;
            clear();
        }

        return { read, keep, forget, clear, leave };
    }

    return { of };
})();
