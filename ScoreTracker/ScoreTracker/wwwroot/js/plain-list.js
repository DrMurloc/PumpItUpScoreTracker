(function () {
    var list = document.querySelector('[data-plain-list]');
    if (!list) return;

    history.scrollRestoration = 'manual';

    function follow() {
        list.toggleAttribute('data-reading', list.getBoundingClientRect().top < 0);
    }

    function retire() {
        if (list.hasAttribute('data-reading')) return;
        if (!list.parentElement.querySelector('[data-island-ready]')) return;
        list.hidden = true;
        watch.disconnect();
        window.removeEventListener('scroll', follow);
    }

    var watch = new MutationObserver(retire);
    watch.observe(list.parentElement, {
        subtree: true,
        childList: true,
        attributes: true,
        attributeFilter: ['data-island-ready', 'data-reading']
    });
    window.addEventListener('scroll', follow, { passive: true });
    follow();
})();
