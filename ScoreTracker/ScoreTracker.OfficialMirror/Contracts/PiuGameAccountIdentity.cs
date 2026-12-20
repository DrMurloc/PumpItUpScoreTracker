using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.OfficialMirror.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PiuGameAccountIdentity(
    string Username,
    Name GameTag,
    Uri? ProfileImage,
    IEnumerable<GameCardRecord> Cards)
{
    public IEnumerable<string> GetLoginAliases()
    {
        yield return $"mbid:{Username.Trim().ToLowerInvariant()}";
        foreach (var card in Cards) yield return $"card:{card.Id}";
    }
}
