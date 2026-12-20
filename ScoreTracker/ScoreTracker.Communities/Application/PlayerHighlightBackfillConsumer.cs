using System.Text.Json;
using System.Text.Json.Serialization;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using ScoreTracker.Communities.Contracts.Messages;
using ScoreTracker.Communities.Domain;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Commands;

namespace ScoreTracker.Communities.Application;

internal sealed class PlayerHighlightBackfillConsumer : IConsumer<BackfillPlayerHighlightsCommand>
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly ICommunityHighlightRepository _index;
    private readonly ILogger<PlayerHighlightBackfillConsumer> _logger;
    private readonly IMediator _mediator;

    public PlayerHighlightBackfillConsumer(ICommunityHighlightRepository index, IMediator mediator,
        ILogger<PlayerHighlightBackfillConsumer> logger)
    {
        _index = index;
        _mediator = mediator;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<BackfillPlayerHighlightsCommand> context)
    {
        var legacy = await _index.GetLegacyPayloads(context.CancellationToken);
        var copied = 0;
        var skipped = 0;

        foreach (var row in legacy)
        {
            if (row.SchemaVersion != PlayerHighlightSchema.CurrentVersion)
            {
                skipped++;
                continue;
            }

            List<SignificantWin>? wins;
            try
            {
                wins = JsonSerializer.Deserialize<List<SignificantWin>>(row.Payload, SerializerOptions);
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Skipping unreadable highlight payload for event {EventId}", row.EventId);
                skipped++;
                continue;
            }

            if (wins is not { Count: > 0 })
            {
                skipped++;
                continue;
            }

            var stored = await _mediator.Send(new StorePlayerHighlightCommand(row.EventId, row.UserId, row.Mix,
                row.OccurredAt, row.SessionId, wins), context.CancellationToken);
            if (stored) copied++;
        }

        _logger.LogInformation("Backfilled {Copied} highlight payloads ({Skipped} skipped of {Total})",
            copied, skipped, legacy.Count);
    }
}
