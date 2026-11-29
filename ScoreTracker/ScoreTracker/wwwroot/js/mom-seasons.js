(function () {
    var ref = null;
    window.momSeasons = {
        register: function (dotNetRef) {
            ref = dotNetRef;
            document.documentElement.setAttribute('data-mom-seasons-ready', '1');
        }
    };
    document.addEventListener('click', function (e) {
        var trigger = e.target.closest('[data-mom-seasons]');
        if (!trigger) return;
        e.preventDefault();
        if (ref) ref.invokeMethodAsync('Open');
    });
})();
