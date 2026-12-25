namespace ScoreTracker.Recaps.Contracts;

public sealed record CommunitySlide(Guid CommunityId, IReadOnlyList<Somebody> Others, int Players)
{
    private const int WorthTelling = 3;

    public int? PlayersOnRise { get; init; }

    public bool NobodyDoesItMore { get; init; }

    public PlayersOfAType? MostCommonTypeBeside(PlayerType2026? own)
    {
        return Others.ByType().FirstOrDefault(type => type.Type != own && type.Players >= WorthTelling);
    }
}
