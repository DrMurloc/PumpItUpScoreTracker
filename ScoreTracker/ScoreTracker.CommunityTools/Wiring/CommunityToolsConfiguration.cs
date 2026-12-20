namespace ScoreTracker.CommunityTools.Wiring;

public sealed class CommunityToolsConfiguration
{
    public const string SectionName = "CommunityTools";

    public bool AllowPrivateWebhookTargets { get; set; }

    public bool AllowPublicWebhookTargets { get; set; } = true;
}
