namespace ScoreTracker.Domain.Models;

public readonly record struct PeerVoice
{
    private PeerVoice(Guid? userId, Guid? rivalEdgeId, int boardPlayerId, string? tag)
    {
        UserId = userId;
        RivalEdgeId = rivalEdgeId;
        BoardPlayerId = boardPlayerId;
        Tag = tag;
    }

    public Guid? UserId { get; }

    public Guid? RivalEdgeId { get; }

    public int BoardPlayerId { get; }

    public string? Tag { get; }

    public bool IsFromBoard => UserId == null;

    public static PeerVoice Account(Guid userId)
    {
        return new PeerVoice(userId, null, 0, null);
    }

    public static PeerVoice FromBoard(int boardPlayerId, string tag)
    {
        return new PeerVoice(null, null, boardPlayerId, tag);
    }

    public static PeerVoice RivalGhost(Guid rivalEdgeId, string tag)
    {
        return new PeerVoice(null, rivalEdgeId, 0, tag);
    }

    public override string ToString()
    {
        if (UserId is { } user) return user.ToString();
        return RivalEdgeId is { } edge ? $"edge:{edge}" : $"board:{BoardPlayerId}";
    }
}
