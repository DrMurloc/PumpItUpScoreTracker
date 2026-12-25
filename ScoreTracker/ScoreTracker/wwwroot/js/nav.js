(function () {
    var MARGIN = 8;
    var openMenu = null;

    function el(target, selector) {
        return target && target.closest ? target.closest(selector) : null;
    }

    function positionMenu(menu) {
        var panel = menu.querySelector('[data-menu-panel]');
        if (!panel) return;
        panel.style.left = '';
        var overflow = panel.getBoundingClientRect().right - (window.innerWidth - MARGIN);
        if (overflow <= 0) return;
        var room = Math.max(0, menu.getBoundingClientRect().left - MARGIN);
        panel.style.left = -Math.min(overflow, room) + 'px';
    }

    function setMenu(menu, open) {
        menu.classList.toggle('open', open);
        var activator = menu.querySelector('[data-menu-activator]');
        if (activator) activator.setAttribute('aria-expanded', String(open));
    }

    function closeMenu() {
        if (!openMenu) return;
        setMenu(openMenu, false);
        openMenu = null;
    }

    function showMenu(menu) {
        closeMenu();
        setMenu(menu, true);
        openMenu = menu;
        positionMenu(menu);
    }

    var SEARCH_SHEET = { sheet: '[data-search-sheet]', button: '[data-search-btn]', focus: 'input' };
    var SHEETS = [
        { sheet: '[data-more-sheet]', button: '[data-more-btn]' },
        SEARCH_SHEET
    ];

    function sheetNode(spec) {
        return document.querySelector(spec.sheet);
    }

    function openSheet() {
        for (var i = 0; i < SHEETS.length; i++) {
            var node = sheetNode(SHEETS[i]);
            if (node && node.classList.contains('open')) return SHEETS[i];
        }
        return null;
    }

    function setSheet(spec, open) {
        var node = sheetNode(spec);
        if (!node) return;
        node.classList.toggle('open', open);
        node.setAttribute('aria-hidden', String(!open));
        if (!open) resetDrill(node.querySelector('[data-more-nav]'));
        var button = document.querySelector(spec.button);
        if (button) button.setAttribute('aria-expanded', String(open));
        document.documentElement.classList.toggle('sheet-open', !!openSheet());
        if (open && spec.focus) focusInto(node, spec.focus);
    }

    function focusInto(node, selector) {
        var field = node.querySelector(selector);
        if (field) field.focus();
    }

    function closeSheets() {
        var spec = openSheet();
        if (spec) setSheet(spec, false);
    }

    var GRID_QUERY = '(min-aspect-ratio: 1/1), (min-width: 700px)';

    function moreNav() {
        return document.querySelector('[data-more-nav]');
    }

    function isGridLayout() {
        return window.matchMedia(GRID_QUERY).matches;
    }

    function showGroup(nav, group) {
        var back = nav.querySelector('[data-more-back]');
        var label = nav.querySelector('[data-more-back-label]');
        var groups = nav.querySelectorAll('[data-more-group]');

        for (var i = 0; i < groups.length; i++) {
            var isTarget = groups[i] === group;
            groups[i].classList.toggle('drill-open', isTarget);
            groups[i].hidden = !!group && !isTarget;
            var head = groups[i].querySelector('[data-more-group-head]');
            if (head && head.hasAttribute('role')) head.setAttribute('aria-expanded', String(isTarget));
        }
        nav.classList.toggle('drill-inside', !!group);

        if (back) back.hidden = !group;
        if (label && group) {
            var heading = group.querySelector('[data-more-group-head] span');
            label.textContent = heading ? heading.textContent : '';
        }
        var sheet = el(nav, '[data-more-sheet]');
        if (sheet) sheet.scrollTop = 0;
    }

    function resetDrill(nav) {
        var target = nav || moreNav();
        if (target) showGroup(target, null);
    }

    function syncDrillAffordances() {
        var nav = moreNav();
        if (!nav) return;
        var grid = isGridLayout();
        var heads = nav.querySelectorAll('[data-more-group-head]');

        for (var i = 0; i < heads.length; i++) {
            if (grid) {
                heads[i].removeAttribute('role');
                heads[i].removeAttribute('tabindex');
                heads[i].removeAttribute('aria-expanded');
            } else {
                heads[i].setAttribute('role', 'button');
                heads[i].setAttribute('tabindex', '0');
                heads[i].setAttribute('aria-expanded', 'false');
            }
        }
        nav.classList.toggle('drill-mode', !grid);
        if (grid) resetDrill(nav);
    }

    function onDrillClick(target) {
        var nav = moreNav();
        if (!nav || isGridLayout()) return false;

        if (el(target, '[data-more-back]')) {
            resetDrill(nav);
            return true;
        }
        var head = el(target, '[data-more-group-head]');
        if (head && nav.contains(head)) {
            var group = el(head, '[data-more-group]');
            if (group) showGroup(nav, group);
            return true;
        }
        return false;
    }

    function refreshActiveNav() {
        var path = location.pathname.replace(/\/+$/, '') || '/';
        var slots = document.querySelectorAll('.bottom-nav .bn[data-href]');
        for (var i = 0; i < slots.length; i++) {
            var href = slots[i].getAttribute('data-href');
            var active = href === '/'
                ? path === '/'
                : path.toLowerCase().indexOf(href.toLowerCase()) === 0;
            slots[i].classList.toggle('active', active);
        }
    }

    function wrapHistory(name, leavesPage) {
        var original = history[name];
        if (typeof original !== 'function') return;
        history[name] = function () {
            var result = original.apply(this, arguments);
            refreshActiveNav();
            if (leavesPage) closeSheets();
            return result;
        };
    }

    function onClick(e) {
        var target = e.target;

        var activator = el(target, '[data-menu-activator]');
        if (activator) {
            e.preventDefault();
            var menu = el(activator, '[data-menu]');
            if (menu === openMenu) closeMenu();
            else if (menu) showMenu(menu);
            return;
        }

        for (var i = 0; i < SHEETS.length; i++) {
            if (!el(target, SHEETS[i].button)) continue;
            e.preventDefault();
            var node = sheetNode(SHEETS[i]);
            var wasOpen = !!node && node.classList.contains('open');
            closeSheets();
            if (!wasOpen) setSheet(SHEETS[i], true);
            return;
        }

        if (onDrillClick(target)) {
            e.preventDefault();
            return;
        }

        var isSummary = !!el(target, 'summary');

        if (openMenu && !isSummary && (!el(target, '[data-menu]') || el(target, 'a'))) closeMenu();

        var open = openSheet();
        if (open && !isSummary) {
            if (el(target, '[data-sheet-scrim]') || el(target, 'a')) setSheet(open, false);
        }
    }

    function onKeyDown(e) {
        if (e.key === 'Enter' || e.key === ' ') {
            var head = el(e.target, '[data-more-group-head]');
            if (head && !isGridLayout() && onDrillClick(e.target)) e.preventDefault();
            return;
        }

        if (e.key !== 'Escape') return;

        var nav = moreNav();
        if (nav && nav.classList.contains('drill-inside')) {
            resetDrill(nav);
            return;
        }

        if (openMenu) {
            var activator = openMenu.querySelector('[data-menu-activator]');
            closeMenu();
            if (activator) activator.focus();
            return;
        }

        var spec = openSheet();
        if (spec) {
            setSheet(spec, false);
            var button = document.querySelector(spec.button);
            if (button) button.focus();
        }
    }

    function onResize() {
        if (openMenu) positionMenu(openMenu);
    }

    window.shell = {
        openSearch: function () {
            var button = document.querySelector(SEARCH_SHEET.button);
            if (button && button.getBoundingClientRect().width > 0) {
                closeSheets();
                setSheet(SEARCH_SHEET, true);
                return;
            }
            var field = document.querySelector('.shell-appbar .appbar-search input');
            if (!field) return;
            field.focus();
            var wrap = field.closest('.appbar-search');
            if (!wrap) return;
            wrap.classList.remove('search-flash');
            void wrap.offsetWidth;
            wrap.classList.add('search-flash');
            wrap.addEventListener('animationend', function done() {
                wrap.classList.remove('search-flash');
                wrap.removeEventListener('animationend', done);
            });
        },
        setDockState: function (hasDock, focusMode) {
            var root = document.documentElement;
            root.classList.toggle('has-dock', !!hasDock);
            root.classList.toggle('focus-mode', !!focusMode);
        },
        setImportPulse: function (running) {
            var dot = document.getElementById('shell-import-pulse');
            if (dot) dot.hidden = !running;
        },
        forgetRecents: function () {
        },
        refreshActiveNav: refreshActiveNav
    };

    function init() {
        document.addEventListener('click', onClick);
        document.addEventListener('keydown', onKeyDown);
        window.addEventListener('resize', onResize);
        window.addEventListener('popstate', refreshActiveNav);
        wrapHistory('pushState', true);
        wrapHistory('replaceState', false);
        var gridWatch = window.matchMedia(GRID_QUERY);
        if (gridWatch.addEventListener) gridWatch.addEventListener('change', syncDrillAffordances);
        else if (gridWatch.addListener) gridWatch.addListener(syncDrillAffordances);
        syncDrillAffordances();
        if (window.pageDock) window.pageDock.watch();
        refreshActiveNav();
    }

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init);
    else init();
})();
