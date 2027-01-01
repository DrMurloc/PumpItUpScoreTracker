using System.Net;

namespace ScoreTracker.Operations.Infrastructure;

internal sealed class RecordedAnswers(string folder) : HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Options.TryGetValue(Question.Asked, out var question);
        var file = Path.Combine(folder, $"{question}.json");
        return File.Exists(file)
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(await File.ReadAllBytesAsync(file, cancellationToken)) }
            : new HttpResponseMessage(HttpStatusCode.NotFound);
    }
}
