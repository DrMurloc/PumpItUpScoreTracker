using ScoreTracker.Communities.Contracts;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.CommunityMap;

public sealed record PlayerHere(User User, bool IsYou, bool IsGuest, string? Flag)
{
    public CommunityLeaderboardRecord? Row { get; init; }

    public int? Charts { get; init; }

    public IReadOnlyList<LatestSessionRecord> Sessions { get; init; } = [];

    public IReadOnlyCollection<int> DaysPlayed { get; init; } = [];

    public Light Played { get; init; }

    public PlayerCard Card { get; } = new(User.Name)
    {
        Picture = User.ProfileImage.ToString(), Country = User.Country, Flag = Flag, Href = $"/Player/{User.Id}"
    };

    public bool IsScored => Row != null && (Row.ClearCount > 0 || Row.SkillRating >= 1 || Row.TotalRating >= 1);
}

public sealed record RankedPlayer(PlayerHere Here, MixEnum Mix) : BoardEntry(Here.Card, Mix)
{
    public double Rating { get; init; }

    public double Rose { get; init; }

    public string? Title { get; init; }

    public bool HasRisen => Rose >= .01;

    public string? Gem => LadderTitles.GemOf(Mix, Here.Row!);

    public IReadOnlyList<int> DaysThisWeek => Here.DaysPlayed.Where(ago => ago < 7).ToArray();
}

public sealed record FaceHere(PlayerHere Here) : FieldPlayer(Here.Card);
