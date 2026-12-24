using MediatR;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Services.Search;

public sealed record SearchPerson(
    string Name,
    string? Tag,
    string Picture,
    string? Country,
    string? Flag,
    string To,
    string? Mark);

public sealed class SearchPeople(IMediator mediator, ICurrentUserAccessor currentUser)
{
    private const int Most = 3;

    public async Task<IReadOnlyList<SearchPerson>> Named(string name, MixEnum mix, CancellationToken cancellationToken)
    {
        var playersRead = Players(name, cancellationToken);
        var boardRead = BoardPlayers(name, mix, cancellationToken);
        await Task.WhenAll(playersRead, boardRead);

        var (players, flags) = await playersRead;
        var (board, visibility) = await boardRead;
        var listed = players.Select(p => p.UserId).ToHashSet();
        return players
            .Select(p => new SearchPerson(p.Name,
                NumberOf(p.GameTag?.ToString()) ?? NumberOf(board.FirstOrDefault(b => b.UserId == p.UserId)?.Username),
                p.Avatar.ToString(), p.Country?.ToString(),
                p.Country is { } country && flags.TryGetValue(country, out var flag) ? flag.ToString() : null,
                $"/Player/{p.UserId}", MarkOf(p.Visibility)))
            .Concat(board.Where(b => b.UserId is not { } account || !listed.Contains(account))
                .Select(b => new SearchPerson(OfficialPlayerNames.Human(b.Username), NumberOf(b.Username),
                    b.AvatarUrl?.ToString() ?? ShellModelFactory.DefaultAvatar, null, null,
                    $"/OfficialLeaderboards/Players?player={Uri.EscapeDataString(b.Username)}",
                    b.UserId is { } account && visibility.TryGetValue(account, out var seen) ? MarkOf(seen) : null)))
            .Take(Most)
            .ToArray();
    }

    private async Task<(IReadOnlyList<PlayerSearchHit>, IReadOnlyDictionary<Name, Uri>)> Players(string name,
        CancellationToken cancellationToken)
    {
        var players = await mediator.Send(new SearchPlayersQuery(name, Most), cancellationToken);
        var countries = players.Where(p => p.Country != null).Select(p => p.Country!.Value).Distinct().ToArray();
        return (players, countries.Length == 0
            ? new Dictionary<Name, Uri>()
            : await mediator.Send(new GetCountryImagesQuery(countries), cancellationToken));
    }

    private async Task<(IReadOnlyList<OfficialPlayerRecord>, IReadOnlyDictionary<Guid, PlayerVisibility>)> BoardPlayers(
        string name, MixEnum mix, CancellationToken cancellationToken)
    {
        var board = await mediator.Send(new SearchOfficialBoardTagsQuery(mix, name), cancellationToken);
        var linked = board.Where(b => b.UserId != null).Select(b => b.UserId!.Value).Distinct().ToArray();
        return (board, linked.Length == 0 || !currentUser.IsLoggedIn
            ? new Dictionary<Guid, PlayerVisibility>()
            : await mediator.Send(new GetPlayersVisibilityQuery(linked), cancellationToken));
    }

    private static string? NumberOf(string? tag)
    {
        return tag == null || OfficialPlayerNames.Discriminator(tag) is not { Length: > 0 } number ? null : number;
    }

    private static string? MarkOf(PlayerVisibility visibility)
    {
        return visibility switch
        {
            { IsYou: true } => "you",
            { IsYourRival: true } => "rival",
            { SharedCommunities.Count: > 0 } => "community",
            _ => null
        };
    }
}
