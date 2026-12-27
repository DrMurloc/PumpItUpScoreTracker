using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.CommunityMap;

public sealed record MemberHere(PlayerHere Here, CommunityRole Role, CommunityPermission Permissions, DateTimeOffset? JoinedAt, bool? IsMuted)
{
    public static IReadOnlyList<MemberHere> Of(CommunityAnswers answers, IReadOnlySet<Guid>? muted)
    {
        var joined = answers.Community.Members.DistinctBy(member => member.UserId).ToDictionary(member => member.UserId, member => member.JoinedAt);
        return answers.Banned.Concat(answers.Players).DistinctBy(player => player.User.Id)
            .Select(player => new MemberHere(player, answers.Community.RoleOf(player.User.Id) ?? CommunityRole.Member, answers.Community.PermissionsOf(player.User.Id),
                joined.GetValueOrDefault(player.User.Id), muted?.Contains(player.User.Id)))
            .OrderByDescending(member => member.Role == CommunityRole.Banned).ThenBy(member => member.Here.IsGuest).ThenByDescending(member => member.Role)
            .ThenBy(member => member.Here.User.Name.ToString(), StringComparer.OrdinalIgnoreCase).ToArray();
    }
}
