(function () {
    var turnedAt = 0;
    var last = 0;
    var ticking = false;
    var watching = false;
    var held = false;
    var THRESHOLD = 8;

    function isAtTheEnd(root) {
        return last + window.innerHeight >= root.scrollHeight - 1;
    }

    function onScroll() {
        if (ticking) return;
        ticking = true;
        window.requestAnimationFrame(function () {
            var y = window.scrollY;
            var root = document.documentElement;
            if ((y - last) * (last - turnedAt) < 0) turnedAt = last;
            last = y;
            ticking = false;
            if (held) return;
            if (y <= 0 || isAtTheEnd(root) || turnedAt - y > THRESHOLD) {
                root.classList.remove('nav-away');
            } else if (y - turnedAt > THRESHOLD) {
                root.classList.add('nav-away');
            }
        });
    }

    function startHere() {
        turnedAt = last = window.scrollY;
    }

    window.pageDock = {
        watch: function () {
            if (watching) return;
            watching = true;
            startHere();
            window.addEventListener('scroll', onScroll, { passive: true });
        },
        hold: function (isHeld) {
            var isLetGo = held && !isHeld;
            held = isHeld;
            if (watching && isLetGo) onScroll();
        },
        reset: function () {
            document.documentElement.classList.remove('nav-away');
            startHere();
        }
    };
})();
