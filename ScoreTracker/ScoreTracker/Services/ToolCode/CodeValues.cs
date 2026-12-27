using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services.ToolCode;

public sealed record CodeValues(string Site, string Key, string Mix, string Path)
{
    private const string PathOfNone = "/hooks/piu";

    public static CodeValues Of(ToolRecord tool, IReadOnlyList<ApiKeyRecord> keys, string site) => new(
        site,
        $"piu_scores_live_…{keys.Where(key => !key.IsRevoked).Select(key => key.Last4).FirstOrDefault()}",
        tool.Mixes.Select(mix => mix.ToString()).FirstOrDefault() ?? nameof(MixEnum.Phoenix2),
        tool.WebhookUrl == null ? PathOfNone : new Uri(tool.WebhookUrl).AbsolutePath);
}
