using Anthropic;
using Anthropic.Models.Messages;
using Anthropic.Models.Messages.Batches;
using Xunit.Abstractions;

namespace ScoreTracker.ExplorationTests.Translations;

public sealed class BatchTransportTests(ITestOutputHelper output)
{
    [TranslationProbeFact]
    public async Task ABatchRoundTripsKeyedByCustomId()
    {
        var client = new AnthropicClient { ApiKey = TranslationProbeConfiguration.ApiKey };

        var batch = await client.Messages.Batches.Create(new BatchCreateParams
        {
            Requests =
            [
                Item("ko", "Reply with only the word 채보."),
                Item("es", "Reply with only the word chart.")
            ]
        });

        output.WriteLine($"batch {batch.ID}: {batch.ProcessingStatus}");

        var deadline = TimeSpan.FromMinutes(10);
        var waited = TimeSpan.Zero;
        var poll = TimeSpan.FromSeconds(10);
        while (batch.ProcessingStatus != "ended" && waited < deadline)
        {
            await Task.Delay(poll);
            waited += poll;
            batch = await client.Messages.Batches.Retrieve(batch.ID);
        }

        Assert.True(batch.ProcessingStatus == "ended",
            $"Batch did not finish inside {deadline.TotalMinutes:F0} minutes.");

        var seen = new List<string>();
        await foreach (var result in client.Messages.Batches.ResultsStreaming(batch.ID))
        {
            seen.Add(result.CustomID);
            output.WriteLine($"{result.CustomID}: {result.Result}");
        }

        Assert.Equal(["es", "ko"], seen.Order().ToArray());

        output.WriteLine($"waited {waited.TotalSeconds:F0}s for {batch.RequestCounts.Succeeded} succeeded, " +
                         $"{batch.RequestCounts.Errored} errored");
        output.WriteLine("The 50% discount is applied at billing and is not a field on any response.");

        Assert.Equal(2, (int)batch.RequestCounts.Succeeded);
    }

    private static Request Item(string id, string prompt)
    {
        return new Request
        {
            CustomID = id,
            Params = new Params
            {
                Model = ModelArm.Haiku.ModelId,
                MaxTokens = 32,
                Messages = [new MessageParam { Role = Role.User, Content = prompt }]
            }
        };
    }
}
