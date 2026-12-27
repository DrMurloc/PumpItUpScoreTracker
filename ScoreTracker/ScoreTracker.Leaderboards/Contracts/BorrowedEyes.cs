using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Leaderboards.Contracts;

public enum WhoseEyes
{
    Anyone,
    Community,
    You
}

[ExcludeFromCodeCoverage]
public sealed record BorrowedEyes(WhoseEyes Whose, Name? Community = null)
{
    public static BorrowedEyes Anyone { get; } = new(WhoseEyes.Anyone);

    public static BorrowedEyes You { get; } = new(WhoseEyes.You);

    public static BorrowedEyes Of(Name community)
    {
        return new BorrowedEyes(WhoseEyes.Community, community);
    }
}
