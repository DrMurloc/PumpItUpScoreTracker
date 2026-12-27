namespace ScoreTracker.CommunityTools.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ToolPageRecord(
    ToolRecord Tool,
    bool IsMakerBanned,
    IReadOnlyList<ApiKeyRecord> Keys,
    IReadOnlyList<ToolInviteLinkRecord> InviteLinks,
    IReadOnlyList<ToolActivityRecord> Activity,
    int Clicks,
    IReadOnlyList<ToolNameRecord> MyOtherTools)
{
    public const int MostActivity = 500;
}

[ExcludeFromCodeCoverage]
public sealed record ToolNameRecord(Guid Id, string Name, ToolVisibility Visibility);
