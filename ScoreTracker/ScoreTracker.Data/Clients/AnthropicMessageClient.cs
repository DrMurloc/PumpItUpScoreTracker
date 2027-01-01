using System.Text.Json;
using Anthropic;
using Anthropic.Models.Messages;
using Microsoft.Extensions.Options;
using ScoreTracker.Data.Configuration;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Data.Clients;

public sealed class AnthropicMessageClient : ILanguageModelClient
{
    private const int MaxTokens = 16000;
    private const string Finished = "end_turn";

    private readonly ClaudeApiConfiguration _configuration;
    private readonly HttpClient? _http;

    public AnthropicMessageClient(IOptions<ClaudeApiConfiguration> options) : this(options, null)
    {
    }

    internal AnthropicMessageClient(IOptions<ClaudeApiConfiguration> options, HttpClient? http)
    {
        (_configuration, _http) = (options.Value, http);
    }

    public bool IsConfigured => _configuration.IsConfigured;

    public async Task<LanguageModelResponse> Complete(LanguageModelRequest request, CancellationToken cancellationToken)
    {
        if (!IsConfigured) throw new InvalidOperationException("No Claude API key is configured — check IsConfigured before asking.");

        const int oneTryAlone = 0;
        var client = _http == null ? new AnthropicClient { ApiKey = _configuration.ApiKey, MaxRetries = oneTryAlone } : new AnthropicClient { ApiKey = _configuration.ApiKey, MaxRetries = oneTryAlone, HttpClient = _http };
        var message = await client.Messages.Create(new MessageCreateParams
        {
            Model = request.ModelId,
            MaxTokens = MaxTokens,
            System = request.SystemPrompt,
            Messages = [new MessageParam { Role = Role.User, Content = request.UserPrompt }],
            OutputConfig = new OutputConfig
            {
                Effort = Effort.Medium,
                Format = request.JsonSchema == null ? null : new JsonOutputFormat { Schema = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(request.JsonSchema)! }
            }
        }, cancellationToken);

        var stopped = message.StopReason?.Raw();
        if (stopped != Finished) throw new InvalidOperationException($"'{request.ModelId}' stopped before it had answered: {stopped ?? "no reason given"}.");

        return new LanguageModelResponse(message.Content.Select(block => block.Value).OfType<TextBlock>().LastOrDefault()?.Text ?? "", message.Model.Raw(),
            new LanguageModelUsage((int)message.Usage.InputTokens, (int)message.Usage.OutputTokens, (int)(message.Usage.CacheCreationInputTokens ?? 0), (int)(message.Usage.CacheReadInputTokens ?? 0)));
    }
}
