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
