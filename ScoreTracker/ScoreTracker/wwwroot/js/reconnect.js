document.addEventListener('components-reconnect-state-changed', function (event) {
    document.querySelectorAll('.ct-page').forEach(function (page) {
        page.toggleAttribute('data-offline', event.detail.state !== 'hide');
    });
}, true);

Blazor.start({
    circuit: {
        reconnectionOptions: {
            maxRetries: 12,
            retryIntervalMilliseconds: function (attempt) {
                return attempt < 4 ? 0 : 3000;
            }
        }
    }
});
