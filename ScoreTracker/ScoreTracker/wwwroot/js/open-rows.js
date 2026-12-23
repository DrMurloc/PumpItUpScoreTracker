(function () {
    var rows = null;

    window.openRows = {
        register: function (dotNetRef) {
            rows = dotNetRef;
            document.querySelectorAll('[data-open-row]').forEach(function (opener) {
                opener.setAttribute('aria-expanded', 'false');
            });
            document.documentElement.setAttribute('data-open-rows-ready', '1');
        }
    };

    document.addEventListener('click', function (e) {
        var chart = e.target.closest('[data-open-chart]');
        if (chart && rows) {
            e.preventDefault();
            rows.invokeMethodAsync('ShowChart', chart.getAttribute('data-open-chart'));
            return;
        }

        var opener = e.target.closest('[data-open-row]');
        if (!opener || !rows) return;
        var id = opener.getAttribute('data-open-row');
        rows.invokeMethodAsync('Toggle', id).then(function (isOpen) {
            opener.setAttribute('aria-expanded', String(isOpen));
            var opened = document.getElementById('open-' + id);
            if (opened) opener.closest('.olb-grid-row').after(opened);
        });
    });
})();
