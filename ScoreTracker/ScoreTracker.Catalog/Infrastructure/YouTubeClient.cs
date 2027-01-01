using System.Text.Json;
using System.Xml;
using Microsoft.Extensions.Options;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Catalog.Wiring;

namespace ScoreTracker.Catalog.Infrastructure;

internal sealed class YouTubeClient(HttpClient client, IOptions<YouTubeConfiguration> configuration) : IOfficialChannelClient
{
    private const string TheOfficialChannel = "UC1zVbfSZSKz9r2AzF50l9sA";
    private const string UploadsOfTheOfficialChannel = "UU1zVbfSZSKz9r2AzF50l9sA";
    private const int APage = 50;
    private const int MostPages = 20;

    private readonly string? _key = configuration.Value.ApiKey?.Trim();

    public bool HasKey => !string.IsNullOrEmpty(_key);

    public async Task<IReadOnlyList<ChannelVideo>> GetVideos(DateTimeOffset since, CancellationToken cancellationToken)
    {
        var (videos, next) = (new List<ChannelVideo>(), (string?)null);
        for (var page = 1; page <= MostPages; page++)
        {
            using var uploads = await Ask($"playlistItems?part=contentDetails&playlistId={UploadsOfTheOfficialChannel}&maxResults={APage}{(next == null ? "" : $"&pageToken={Uri.EscapeDataString(next)}")}", cancellationToken);
            var listed = uploads.RootElement.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("contentDetails")).Where(item => item.TryGetProperty("videoPublishedAt", out _))
                .Select(item => (Id: item.GetProperty("videoId").GetString()!, At: item.GetProperty("videoPublishedAt").GetDateTimeOffset())).ToArray();
            var recent = listed.Where(video => video.At >= since).Select(video => video.Id).ToArray();
            if (recent.Length > 0) videos.AddRange(await Read(recent, cancellationToken));
            next = uploads.RootElement.TryGetProperty("nextPageToken", out var token) ? token.GetString() : null;
            if (next == null || listed.Length > 0 && recent.Length == 0) return videos;
        }

        throw new InvalidOperationException($"The official channel has more than {MostPages * APage} videos since {since:d MMMM yyyy}.");
    }

    public async Task<ChannelVideo?> GetVideo(string id, CancellationToken cancellationToken) => (await Told([id], cancellationToken)).SingleOrDefault();

    private async Task<IReadOnlyList<ChannelVideo>> Read(IReadOnlyCollection<string> ids, CancellationToken cancellationToken)
    {
        var told = await Told(ids, cancellationToken);
        return told.Count == ids.Count ? told : throw new InvalidOperationException($"YouTube lists {ids.Count} new videos and told of {told.Count} of them.");
    }

    private async Task<IReadOnlyList<ChannelVideo>> Told(IEnumerable<string> ids, CancellationToken cancellationToken)
    {
        using var videos = await Ask($"videos?part=snippet,contentDetails&id={string.Join(',', ids.Select(Uri.EscapeDataString))}", cancellationToken);
        return videos.RootElement.GetProperty("items").EnumerateArray().Select(video => new ChannelVideo(video.GetProperty("id").GetString()!, video.GetProperty("snippet").GetProperty("title").GetString()!,
            video.GetProperty("snippet").GetProperty("description").GetString()!, XmlConvert.ToTimeSpan(video.GetProperty("contentDetails").GetProperty("duration").GetString()!)) { Channel = ChannelOf(video.GetProperty("snippet")) }).ToArray();
    }

    private static string? ChannelOf(JsonElement snippet) => snippet.TryGetProperty("channelId", out var id) && id.GetString() != TheOfficialChannel ? snippet.GetProperty("channelTitle").GetString() : null;

    private async Task<JsonDocument> Ask(string question, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{configuration.Value.BaseUrl}/youtube/v3/{question}");
        request.Headers.TryAddWithoutValidation("x-goog-api-key", _key);
        using var answer = await client.SendAsync(request, cancellationToken);
        var text = await answer.Content.ReadAsStringAsync(cancellationToken);
        return answer.IsSuccessStatusCode ? JsonDocument.Parse(text) : throw new HttpRequestException($"YouTube answered {(int)answer.StatusCode}{WhyIn(text)}.", null, answer.StatusCode);
    }

    private static string WhyIn(string text)
    {
        try
        {
            using var said = JsonDocument.Parse(text);
            return said.RootElement.GetProperty("error").GetProperty("errors")[0].GetProperty("reason").GetString() is { } reason && reason.All(char.IsLetter) ? $", {reason}" : "";
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
        {
            return "";
        }
    }
}
