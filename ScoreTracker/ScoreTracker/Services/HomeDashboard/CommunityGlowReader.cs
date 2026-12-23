using MediatR;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services.HomeDashboard;

public sealed class CommunityGlowReader(IMediator mediator, ICurrentUserAccessor currentUser)
{
    public const string BothClass = "is-both";
    public const string RivalClass = "is-rival";
    public const string CommunityClass = "is-community";

    private static readonly IReadOnlySet<Guid> None = new HashSet<Guid>();
    private static readonly IReadOnlySet<string> NoTags = new HashSet<string>();
    private IReadOnlySet<Guid>? _cached;

    public async Task<IReadOnlySet<Guid>> GetMyCommunityMemberIds()
    {
        if (_cached != null) return _cached;
        if (!currentUser.IsLoggedIn) return _cached = None;

        var mine = (await mediator.Send(new GetMyCommunitiesQuery()))
            .Where(c => !c.IsRegional && c.CommunityName.ToString() != "World")
            .ToArray();
        if (mine.Length == 0) return _cached = None;

        var ids = new HashSet<Guid>();
        foreach (var community in mine)
        foreach (var id in await mediator.Send(new GetCommunityMembersQuery(community.CommunityName)))
            ids.Add(id);
        ids.Remove(currentUser.User.Id);
        return _cached = ids;
    }

    public async Task<IReadOnlySet<Guid>> GetMyRivalIds(MixEnum mix)
    {
        await LoadRivals(mix);
        return _rivals!;
    }

    public async Task<IReadOnlySet<string>> GetMyRivalTags(MixEnum mix)
    {
        await LoadRivals(mix);
        return _rivalTags!;
    }

    private async Task LoadRivals(MixEnum mix)
    {
        if (_rivals != null) return;
        if (!currentUser.IsLoggedIn)
        {
            _rivals = None;
            _rivalTags = NoTags;
            return;
        }

        var rivals = await mediator.Send(new GetMyRivalsQuery(mix));
        _rivals = rivals.Where(r => r.UserId != null).Select(r => r.UserId!.Value).ToHashSet();
        _rivalTags = rivals.Where(r => r.Tag != null).Select(r => r.Tag!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public static string RowClass(Guid userId, Guid? me, IReadOnlySet<Guid>? rivals,
        IReadOnlySet<Guid>? clubmates, string youClass, string communityClass = CommunityClass) =>
        RowClass(userId == me, rivals?.Contains(userId) == true, clubmates?.Contains(userId) == true,
            youClass, communityClass);

    public static string RowClass(bool isMe, bool isRival, bool isClubmate, string youClass,
        string communityClass = CommunityClass)
    {
        if (isMe) return youClass;
        return (isRival, isClubmate) switch
        {
            (true, true) => BothClass,
            (true, false) => RivalClass,
            (false, true) => communityClass,
            _ => string.Empty
        };
    }

    private IReadOnlySet<Guid>? _rivals;
    private IReadOnlySet<string>? _rivalTags;
}
