using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;

namespace ScoreTracker.Recaps.Application;

internal sealed class KeptPlayers(IRecapRepository recaps, IStoredScoreReader scores, PurgedAccounts purged)
{
    private readonly Dictionary<string, KnownPlayers> _known = new();

    public async Task<KnownPlayers> Of(RecapEdition edition, CancellationToken cancellationToken)
    {
        if (!_known.TryGetValue(edition.Key, out var known))
            _known[edition.Key] = known = new KnownPlayers(
                (await recaps.GetPlayers(edition.Key, cancellationToken)).Where(player => !purged.Contains(player.Key)).ToDictionary(),
                (await scores.GetLastSaves(edition.Mixes, cancellationToken)).Where(player => !purged.Contains(player.Key)).ToDictionary());
        return known;
    }

    public void Remove(Guid userId)
    {
        foreach (var known in _known.Values) known.Remove(userId);
    }

    public void Forget(RecapEdition edition)
    {
        _known.Remove(edition.Key);
    }
}
