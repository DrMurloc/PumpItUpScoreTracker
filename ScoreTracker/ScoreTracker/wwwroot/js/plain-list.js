(function () {
    var list = document.querySelector('[data-plain-list]');
    if (!list) return;

    history.scrollRestoration = 'manual';

    function follow() {
        if (list.getClientRects().length === 0) {
            window.removeEventListener('scroll', follow);
            return;
        }
        list.toggleAttribute('data-reading', list.getBoundingClientRect().top < 0);
    }

    window.addEventListener('scroll', follow, { passive: true });
    follow();
})();
