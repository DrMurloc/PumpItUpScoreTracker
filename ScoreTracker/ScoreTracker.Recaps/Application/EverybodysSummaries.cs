using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;

namespace ScoreTracker.Recaps.Application;

internal sealed class EverybodysSummaries(IRecapRepository recaps, IMemoryCache cache)
{
    private static readonly TimeSpan KeptFor = TimeSpan.FromMinutes(5);

    public async Task<IReadOnlyDictionary<Guid, RecapSummary>> Of(string edition, IReadOnlyDictionary<Guid, RecapPerson> people,
        CancellationToken cancellationToken)
    {
        if (people.Count == 0) return new Dictionary<Guid, RecapSummary>();

        var everybodys = await All(edition, cancellationToken);
        return people.Keys.Where(everybodys.ContainsKey).ToDictionary(person => person, person => everybodys[person]);
    }

    public async Task<IEnumerable<Guid>> WhoCounts(string edition, CancellationToken cancellationToken)
    {
        return (await All(edition, cancellationToken)).Where(person => !person.Value.IsSecondAccount).Select(person => person.Key);
    }

    private async Task<IReadOnlyDictionary<Guid, RecapSummary>> All(string edition, CancellationToken cancellationToken)
    {
        return (await cache.GetOrCreateAsync($"{nameof(EverybodysSummaries)}__{edition}", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = KeptFor;
            return recaps.GetSummaries(edition, null, cancellationToken);
        }))!;
    }
}
