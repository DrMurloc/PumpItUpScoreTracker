(function () {
    let isDown = false;
    const dialogsTurn = new MutationObserver(standOverTheDialog);

    function standOverTheDialog() {
        const dialog = isDown ? [...document.querySelectorAll('dialog:modal')].at(-1) : undefined;
        const card = document.getElementById('components-reconnect-modal'), stands = document.querySelector('.reconnect-over');
        if (stands && stands.parentElement !== dialog) stands.remove();
        if (!dialog) return;
        const over = stands?.isConnected ? stands : card.cloneNode(true);
        over.className = `${card.className} reconnect-over`;
        if (over === stands) {
            const words = card.querySelectorAll('span');
            over.querySelectorAll('span').forEach((word, at) => { word.textContent = words[at].textContent; });
            return;
        }

        for (const named of [over, ...over.querySelectorAll('[id]')]) named.removeAttribute('id');
        over.popover = 'manual';
        dialog.append(over);
        over.showPopover();
    }

    document.addEventListener('components-reconnect-state-changed', function (event) {
        isDown = event.detail.state !== 'hide';
        document.querySelectorAll('.ct-page, .sp, [data-cl-live]').forEach(function (page) {
            page.toggleAttribute('data-offline', isDown);
        });
        if (isDown) dialogsTurn.observe(document.body, { subtree: true, attributeFilter: ['open'] });
        else dialogsTurn.disconnect();
        standOverTheDialog();
    }, true);
})();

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
