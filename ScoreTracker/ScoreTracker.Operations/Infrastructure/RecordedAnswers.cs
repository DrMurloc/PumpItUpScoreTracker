using System.Net;

namespace ScoreTracker.Operations.Infrastructure;

internal sealed class RecordedAnswers(string folder) : HttpMessageHandler
{
    private const string Nothing = """{"tables":[{"columns":[],"rows":[]}]}""";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Options.TryGetValue(Question.Asked, out var question);
        var file = Path.Combine(folder, $"{question}.json");
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = File.Exists(file) ? new ByteArrayContent(await File.ReadAllBytesAsync(file, cancellationToken)) : new StringContent(Nothing) };
    }
}
