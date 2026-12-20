namespace ScoreTracker.Domain.Models;

public sealed record PeerSourceSelection(
    bool Rivals,
    bool CompetitiveLevel,
    bool Pumbility,
    IReadOnlySet<Guid> CommunityIds)
{
    public const string SettingKey = "Universal__PeerSources";

    private const string Version = "v1";
    private const string RivalsToken = "Rivals";
    private const string CompetitiveToken = "Competitive";
    private const string PumbilityToken = "Pumbility";
    private const string CommunityPrefix = "Community:";

    private static readonly IReadOnlySet<Guid> NoCommunities = new HashSet<Guid>();

    public static PeerSourceSelection Default { get; } = new(false, true, false, NoCommunities);

    public static PeerSourceSelection Nothing { get; } = new(false, false, false, NoCommunities);

    public bool Any => Rivals || CompetitiveLevel || Pumbility || CommunityIds.Count > 0;

    public string Serialize()
    {
        var tokens = new List<string> { Version };
        if (Rivals) tokens.Add(RivalsToken);
        if (CompetitiveLevel) tokens.Add(CompetitiveToken);
        if (Pumbility) tokens.Add(PumbilityToken);
        tokens.AddRange(CommunityIds.OrderBy(id => id).Select(id => CommunityPrefix + id.ToString("D")));
        return string.Join(',', tokens);
    }

    public static PeerSourceSelection Parse(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored)) return Default;
        var tokens = stored.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (!tokens.Contains(Version, StringComparer.OrdinalIgnoreCase)) return Default;

        var communities = new HashSet<Guid>();
        var rivals = false;
        var competitive = false;
        var pumbility = false;
        foreach (var token in tokens)
        {
            if (token.Equals(RivalsToken, StringComparison.OrdinalIgnoreCase)) rivals = true;
            else if (token.Equals(CompetitiveToken, StringComparison.OrdinalIgnoreCase)) competitive = true;
            else if (token.Equals(PumbilityToken, StringComparison.OrdinalIgnoreCase)) pumbility = true;
            else if (token.StartsWith(CommunityPrefix, StringComparison.OrdinalIgnoreCase)
                     && Guid.TryParse(token[CommunityPrefix.Length..], out var id))
                communities.Add(id);
        }

        return new PeerSourceSelection(rivals, competitive, pumbility, communities);
    }
}
