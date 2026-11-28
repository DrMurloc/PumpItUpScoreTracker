namespace ScoreTracker.Rivals.Domain;

internal static class RivalVisibilityPolicy
{
    public static RivalAddVerdict CanAdd(RivalAddCandidate candidate)
    {
        if (candidate.IsSelf) return new RivalAddVerdict(false, RivalAddRefusal.Self, null);
        if (candidate.IsBlockedEitherWay) return new RivalAddVerdict(false, RivalAddRefusal.Blocked, null);

        if (candidate.TargetUserId == null)
            return new RivalAddVerdict(true, RivalAddRefusal.None, RivalAddBasis.BoardOnly);

        if (candidate.TargetIsPublic)
            return new RivalAddVerdict(true, RivalAddRefusal.None, RivalAddBasis.Public);
        if (candidate.SharesCommunity)
            return new RivalAddVerdict(true, RivalAddRefusal.None, RivalAddBasis.SharedCommunity);
        if (candidate.RedeemedInviteCode)
            return new RivalAddVerdict(true, RivalAddRefusal.None, RivalAddBasis.InviteCode);

        return new RivalAddVerdict(false, RivalAddRefusal.NotVisible, null);
    }
}

internal sealed record RivalAddCandidate(
    Guid? TargetUserId,
    bool TargetIsPublic,
    bool SharesCommunity,
    bool RedeemedInviteCode,
    bool IsBlockedEitherWay,
    bool IsSelf);

internal sealed record RivalAddVerdict(bool Allowed, RivalAddRefusal Refusal, RivalAddBasis? Basis);

internal enum RivalAddRefusal
{
    None,
    Self,

    Blocked,

    NotVisible
}

internal enum RivalAddBasis
{
    Public,
    SharedCommunity,
    InviteCode,
    BoardOnly
}
