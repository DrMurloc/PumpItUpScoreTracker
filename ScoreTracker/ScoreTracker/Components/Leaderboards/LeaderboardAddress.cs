using Microsoft.AspNetCore.WebUtilities;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Components.Leaderboards;

public sealed record LeaderboardAddress(string Path)
{
    public const string FindKey = "find";

    private const string BoardKey = "b";
    private const string PoolKey = "t";
    private const string ListKey = "l";
    private const string CrowdKey = "who";
    private const string CommunityKey = "community";
    private const string PageKey = "page";
    private const string RivalsValue = "rivals";
    private const string CountryValue = "country";

    public string? Board { get; init; }

    public string? Pool { get; init; }

    public string? List { get; init; }

    public LeaderboardFilter Filter { get; init; } = LeaderboardFilter.Everyone;

    public string? Find { get; init; }

    public int Page { get; init; } = 1;

    public static LeaderboardAddress Of(string uri)
    {
        var address = new Uri(uri);
        var query = QueryHelpers.ParseQuery(address.Query);

        string? Value(string key)
        {
            var value = query.TryGetValue(key, out var values) ? values.FirstOrDefault()?.Trim() : null;
            return string.IsNullOrEmpty(value) ? null : value;
        }

        return new LeaderboardAddress(address.AbsolutePath)
        {
            Board = Value(BoardKey)?.ToLowerInvariant(),
            Pool = Value(PoolKey)?.ToLowerInvariant(),
            List = Value(ListKey)?.ToLowerInvariant(),
            Filter = FilterOf(Value(CrowdKey)?.ToLowerInvariant(), Value(CommunityKey)),
            Find = Value(FindKey),
            Page = int.TryParse(Value(PageKey), out var page) ? page : 1
        };
    }

    public IReadOnlyList<KeyValuePair<string, string>> Query()
    {
        var crowd = Filter.Crowd switch
        {
            LeaderboardCrowd.Rivals => RivalsValue,
            LeaderboardCrowd.Country => CountryValue,
            _ => null
        };
        return new (string Key, string? Value)[]
            {
                (BoardKey, Board), (PoolKey, Pool), (ListKey, List), (CrowdKey, crowd),
                (CommunityKey, Filter.Community?.ToString()), (FindKey, Find),
                (PageKey, Page > 1 ? Page.ToString() : null)
            }
            .Where(q => q.Value != null)
            .Select(q => KeyValuePair.Create(q.Key, q.Value!))
            .ToArray();
    }

    public override string ToString()
    {
        return Path + QueryString.Create(Query()!);
    }

    private static LeaderboardFilter FilterOf(string? crowd, string? community)
    {
        if (community != null) return new LeaderboardFilter(LeaderboardCrowd.Community, Name.From(community));

        return crowd switch
        {
            RivalsValue => new LeaderboardFilter(LeaderboardCrowd.Rivals),
            CountryValue => new LeaderboardFilter(LeaderboardCrowd.Country),
            _ => LeaderboardFilter.Everyone
        };
    }
}
