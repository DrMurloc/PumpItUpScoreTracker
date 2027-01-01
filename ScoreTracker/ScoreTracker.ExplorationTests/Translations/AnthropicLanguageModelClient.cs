using System.Text.Json;
using Anthropic;
using Anthropic.Models.Messages;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.ExplorationTests.Translations;

internal sealed class AnthropicLanguageModelClient(AnthropicClient client) : ILanguageModelClient
{
    private const int MaxTokens = 4096;

    private static readonly TimeSpan RequestTimeout = TimeSpan.FromMinutes(3);

    public static AnthropicLanguageModelClient Create()
    {
        return new AnthropicLanguageModelClient(new AnthropicClient
        {
            ApiKey = TranslationProbeConfiguration.ApiKey,
            Timeout = RequestTimeout
        });
    }

    public bool IsConfigured => true;

    public async Task<LanguageModelResponse> Complete(LanguageModelRequest request,
        CancellationToken cancellationToken)
    {
        var arm = ModelArm.For(request.ModelId);
        var system = new List<TextBlockParam> { new() { Text = request.SystemPrompt } };
        List<MessageParam> messages = [new() { Role = Role.User, Content = request.UserPrompt }];
        var format = request.JsonSchema == null
            ? null
            : new JsonOutputFormat
            {
                Schema = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(request.JsonSchema)!
            };

        var parameters = arm.ThinksByDefault
            ? new MessageCreateParams
            {
                Model = request.ModelId,
                MaxTokens = MaxTokens,
                System = system,
                Messages = messages,
                Thinking = new ThinkingConfigDisabled(),
                OutputConfig = new OutputConfig { Effort = Effort.Medium, Format = format }
            }
            : new MessageCreateParams
            {
                Model = request.ModelId,
                MaxTokens = MaxTokens,
                System = system,
                Messages = messages,
                OutputConfig = new OutputConfig { Format = format }
            };

        var response = await client.Messages.Create(parameters, cancellationToken: cancellationToken);

        if (response.StopReason == "refusal")
            throw new InvalidOperationException(
                $"'{request.ModelId}' declined the request. Nothing was translated.");

        var text = string.Concat(response.Content
            .Select(block => block.Value)
            .OfType<TextBlock>()
            .Select(block => block.Text));

        return new LanguageModelResponse(text, response.Model.ToString() ?? request.ModelId,
            new LanguageModelUsage(
                (int)response.Usage.InputTokens,
                (int)response.Usage.OutputTokens,
                (int)(response.Usage.CacheCreationInputTokens ?? 0),
                (int)(response.Usage.CacheReadInputTokens ?? 0)));
    }
}
