using ScoreTracker.Domain.Records;

namespace ScoreTracker.Web.Services;

public sealed record ShareCardFetchProgress(int Done, int Total, bool Rendering);

public sealed record ShareCardDownloadRequest(
    ShareCardOptions Options,
    Action<ShareCardFetchProgress> Progress,
    CancellationToken Token);

public static class ShareCardArt
{
    public const int FetchBatch = 8;

    public static IReadOnlyList<string> CollectUrls(TierListShareCard card)
    {
        return card.Rows.SelectMany(r => r.Tiles)
            .SelectMany(t => new[] { t.JacketUrl, t.GradeUrl, t.PlateUrl, t.BubbleUrl, t.ExpectedGradeUrl })
            .Append(card.BubbleUrl)
            .Where(u => u != null)
            .Select(u => u!)
            .Distinct()
            .ToArray();
    }
}
