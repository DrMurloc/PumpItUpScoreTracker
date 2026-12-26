using System.Collections.Concurrent;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;

namespace ScoreTracker.Recaps.Application;

internal sealed class KeptMornings(IRecapRepository recaps)
{
    private readonly ConcurrentDictionary<string, Morning?> _mornings = new();

    public async Task<Morning?> Of(RecapEdition edition, CancellationToken cancellationToken)
    {
        return _mornings.TryGetValue(edition.Key, out var morning)
            ? morning
            : _mornings.GetOrAdd(edition.Key, await recaps.GetMorning(edition.Key, cancellationToken));
    }

    public void Keep(Morning morning)
    {
        _mornings[morning.Edition.Key] = morning;
    }

    public async Task Forget(RecapEdition edition, CancellationToken cancellationToken)
    {
        _mornings[edition.Key] = null;
        await recaps.DeleteMorning(edition.Key, cancellationToken);
    }
}
