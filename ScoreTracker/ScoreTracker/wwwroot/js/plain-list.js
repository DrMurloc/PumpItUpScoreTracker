(function () {
    var list = document.querySelector('[data-plain-list]');
    if (!list) return;

    var givesWayAtEnd = list.hasAttribute('data-gives-way-at-end');
    var place = null;

    history.scrollRestoration = 'manual';

    function follow() {
        var box = list.getBoundingClientRect();
        var scrolledIn = box.top < 0;
        var atEnd = givesWayAtEnd && scrolledIn && box.bottom <= window.innerHeight;
        place = atEnd ? topOfTheScreen() : null;
        list.toggleAttribute('data-reading', scrolledIn && !atEnd);
    }

    function topOfTheScreen() {
        var bar = document.querySelector('.shell-appbar, [data-panel=bar]').getBoundingClientRect().bottom;
        var row = Array.from(list.querySelectorAll('li')).find(li => li.getBoundingClientRect().top >= bar);
        return row && { href: row.querySelector('a').getAttribute('href'), top: row.getBoundingClientRect().top };
    }

    function keepPlace() {
        var live = place && Array.from(list.parentElement.querySelectorAll('[data-island-ready] a'))
            .find(a => a.getAttribute('href') === place.href);
        if (live) window.scrollBy(0, live.getBoundingClientRect().top - place.top);
    }

    function retire() {
        if (list.hasAttribute('data-reading')) return;
        if (!list.parentElement.querySelector('[data-island-ready]')) return;
        list.hidden = true;
        watch.disconnect();
        window.removeEventListener('scroll', follow);
        keepPlace();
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
