using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Translations.Contracts;
using ScoreTracker.Translations.Contracts.Commands;
using ScoreTracker.Translations.Contracts.Events;
using ScoreTracker.Translations.Contracts.Messages;
using ScoreTracker.Translations.Contracts.Queries;
using ScoreTracker.Translations.Domain;
using ScoreTracker.Translations.Wiring;

namespace ScoreTracker.Translations.Application;

internal sealed class TranslationPipelineSaga :
    IConsumer<QueueTextForTranslationCommand>,
    IConsumer<DiscardTranslationRequestsCommand>,
    IConsumer<SubmitTranslationBatchesCommand>,
    IConsumer<CollectTranslationBatchesCommand>,
    IRequestHandler<GetTranslationPipelineStatusQuery, TranslationPipelineStatusRecord>,
    IRequestHandler<GetTranslationSummaryQuery, TranslationSummaryRecord>,
    IRequestHandler<GetRetranslationCostEstimateQuery, RetranslationEstimateRecord>,
    IRequestHandler<RetranslateAllCommand, int>,
    IRequestHandler<RetryFailedTranslationsCommand, int>
{
    internal static readonly TimeSpan SubmitCooldown = TimeSpan.FromHours(24);

    private const int MaxTextLength = 1000;

    private readonly ITranslationRequestRepository _requests;
    private readonly ITranslationBatchRepository _batches;
    private readonly ILanguageModelBatchClient _batchClient;
    private readonly IDateTimeOffsetAccessor _clock;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly TranslationsConfiguration _configuration;
    private readonly ILogger<TranslationPipelineSaga> _logger;

    public TranslationPipelineSaga(ITranslationRequestRepository requests, ITranslationBatchRepository batches,
        ILanguageModelBatchClient batchClient, IDateTimeOffsetAccessor clock,
        ICurrentUserAccessor currentUser, IOptions<TranslationsConfiguration> configuration,
        ILogger<TranslationPipelineSaga> logger)
    {
        _requests = requests;
        _batches = batches;
        _batchClient = batchClient;
        _clock = clock;
        _currentUser = currentUser;
        _configuration = configuration.Value;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<QueueTextForTranslationCommand> context)
    {
        if (context.Message.Text.Length > MaxTextLength)
        {
            _logger.LogWarning("Refusing to queue {SourceKey}: {Length} characters is over the pipeline's cap",
                context.Message.SourceKey, context.Message.Text.Length);
            return;
        }

        await _requests.Upsert(context.Message.SourceKey, context.Message.Text, _clock.Now,
            context.CancellationToken);
    }

    public async Task Consume(ConsumeContext<DiscardTranslationRequestsCommand> context)
    {
        if (context.Message.SourceKeys.Count == 0) return;

        await _requests.Discard(context.Message.SourceKeys, context.CancellationToken);
    }

    public async Task Consume(ConsumeContext<SubmitTranslationBatchesCommand> context)
    {
        if (!_batchClient.IsConfigured)
        {
            _logger.LogInformation("Translation submit is parked: no ClaudeApi:ApiKey is configured");
            return;
        }

        var now = _clock.Now;

        var pivoted = await _requests.NextIn(TranslationState.PivotDone, _configuration.NightlyCount,
            null, context.CancellationToken);
        if (pivoted.Count > 0)
            await SubmitStage(pivoted, TranslationState.FanOutSubmitted, ToFanOutItem, now,
                context.CancellationToken);

        var allowance = TranslationBudget.Allowance(
            _configuration.MonthlyCeilingUsd,
            await _batches.SpendSince(now.AddDays(-30), context.CancellationToken),
            await InFlightEstimate(context.CancellationToken),
            _configuration.EstimatedCostPerTextUsd,
            _configuration.NightlyCount);

        if (allowance <= 0)
        {
            if (await _requests.CountIn(TranslationState.Pending, context.CancellationToken) > 0)
                _logger.LogWarning(
                    "The translation ceiling parked tonight's submit with texts still pending — " +
                    "the fuse is doing its job, but somebody should look at why");
            return;
        }

        var pending = await _requests.NextIn(TranslationState.Pending, allowance,
            now - SubmitCooldown, context.CancellationToken);
        if (pending.Count > 0)
            await SubmitStage(pending, TranslationState.PivotSubmitted, ToPivotItem, now, context.CancellationToken);
    }

    public async Task Consume(ConsumeContext<CollectTranslationBatchesCommand> context)
    {
        if (!_batchClient.IsConfigured) return;

        foreach (var batch in await _batches.Open(context.CancellationToken))
        {
            var status = await _batchClient.GetStatus(batch.ProviderBatchId, context.CancellationToken);
            if (!status.HasEnded) continue;

            await CollectBatch(batch, context);
        }
    }

    public async Task<TranslationPipelineStatusRecord> Handle(GetTranslationPipelineStatusQuery request,
        CancellationToken cancellationToken)
    {
        RequireAdmin();
        var inFlight = await _requests.CountIn(TranslationState.PivotSubmitted, cancellationToken)
                       + await _requests.CountIn(TranslationState.FanOutSubmitted, cancellationToken);
        var failures = await _requests.RecentFailures(10, cancellationToken);

        return new TranslationPipelineStatusRecord(
            _batchClient.IsConfigured,
            await _requests.CountIn(TranslationState.Pending, cancellationToken),
            inFlight,
            await _requests.CountIn(TranslationState.PivotDone, cancellationToken),
            await _requests.CountIn(TranslationState.Translated, cancellationToken),
            await _requests.CountIn(TranslationState.Failed, cancellationToken),
            await _requests.OldestPendingCreatedAt(cancellationToken),
            await _batches.SpendSince(_clock.Now.AddDays(-30), cancellationToken),
            await InFlightEstimate(cancellationToken),
            _configuration.MonthlyCeilingUsd,
            _configuration.NightlyCount,
            await _batches.LastSubmittedAt(cancellationToken),
            await _batches.LastCollectedAt(cancellationToken),
            failures.Select(f => new TranslationFailureRecord(f.SourceKey,
                f.FailureReason ?? string.Empty, f.UpdatedAt)).ToArray());
    }

    public async Task<TranslationSummaryRecord> Handle(GetTranslationSummaryQuery request, CancellationToken cancellationToken)
    {
        RequireAdmin();
        var figures = await _requests.Summarize(_clock.Now.AddDays(-30), cancellationToken);
        return new TranslationSummaryRecord(figures.Waiting, figures.Failed, figures.Spent, _configuration.MonthlyCeilingUsd, figures.LastSentAt);
    }

    public async Task<RetranslationEstimateRecord> Handle(GetRetranslationCostEstimateQuery request,
        CancellationToken cancellationToken)
    {
        RequireAdmin();
        var count = await _requests.CountIn(TranslationState.Translated, cancellationToken);

        return new RetranslationEstimateRecord(count, count * _configuration.EstimatedCostPerTextUsd);
    }

    public async Task<int> Handle(RetranslateAllCommand request, CancellationToken cancellationToken)
    {
        RequireAdmin();

        return await _requests.RequeueTranslated(_clock.Now, cancellationToken);
    }

    public async Task<int> Handle(RetryFailedTranslationsCommand request, CancellationToken cancellationToken)
    {
        RequireAdmin();

        return await _requests.RequeueFailed(_clock.Now, cancellationToken);
    }

    private void RequireAdmin()
    {
        if (!_currentUser.IsLoggedIn || !_currentUser.User.IsAdmin)
            throw new UnauthorizedAccessException("The translation pipeline is the site admin's.");
    }

    private async Task<decimal> InFlightEstimate(CancellationToken cancellationToken)
    {
        var count = await _requests.CountIn(TranslationState.PivotSubmitted, cancellationToken)
                    + await _requests.CountIn(TranslationState.PivotDone, cancellationToken)
                    + await _requests.CountIn(TranslationState.FanOutSubmitted, cancellationToken);

        return count * _configuration.EstimatedCostPerTextUsd;
    }

    private async Task SubmitStage(IReadOnlyList<TranslationWork> works, TranslationState submittedState,
        Func<TranslationWork, LanguageModelBatchItem?> toItem, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var items = new List<LanguageModelBatchItem>();
        var submitted = new List<TranslationWork>();
        foreach (var work in works)
        {
            var item = toItem(work);
            if (item == null) continue;

            items.Add(item);
            submitted.Add(work);
        }

        if (items.Count == 0) return;

        var providerBatchId = await _batchClient.SubmitBatch(items, cancellationToken);
        var batch = new TranslationBatchInfo(Guid.NewGuid(), providerBatchId, submittedState, now);
        await _batches.Record(batch, items.Count, cancellationToken);
        var marked = await _requests.MarkSubmitted(submitted, batch.Id, submittedState, now, cancellationToken);
        if (marked.Count < submitted.Count)
            _logger.LogInformation("{Count} texts were re-queued mid-submit and keep their newer text",
                submitted.Count - marked.Count);

        _logger.LogInformation("Submitted {Count} texts as {Stage} batch {ProviderBatchId}",
            items.Count, submittedState, providerBatchId);
    }

    private LanguageModelBatchItem ToPivotItem(TranslationWork work)
    {
        return new LanguageModelBatchItem(work.Id.ToString("N"), new LanguageModelRequest(
            _configuration.PivotModelId,
            PivotPrompt.System(),
            PivotPrompt.User(work.Text),
            PivotPrompt.Schema));
    }

    private LanguageModelBatchItem? ToFanOutItem(TranslationWork work)
    {
        if (work.PivotJson == null || work.SourceLanguage == null) return null;

        var targets = TranslationTarget.ForSource(work.SourceLanguage);
        var pivot = TranslationResponseReader.ReadPivot(work.PivotJson);

        return new LanguageModelBatchItem(work.Id.ToString("N"), new LanguageModelRequest(
            _configuration.FanOutModelId,
            FanOutPrompt.System(targets),
            FanOutPrompt.User(PivotPrompt.Render(pivot)),
            FanOutPrompt.Schema(targets)));
    }

    private async Task CollectBatch(TranslationBatchInfo batch, ConsumeContext context)
    {
        var byCustomId = (await _requests.InBatch(batch.Id, context.CancellationToken))
            .ToDictionary(w => w.Id.ToString("N"));
        var usage = new LanguageModelUsage(0, 0);
        var now = _clock.Now;

        await foreach (var result in _batchClient.GetResults(batch.ProviderBatchId, context.CancellationToken))
        {
            if (result.Response != null) usage = Add(usage, result.Response.Usage);

            if (!byCustomId.TryGetValue(result.CustomId, out var work)) continue;

            if (result.Response == null)
            {
                await FailAndReport(work, $"the model returned {result.Error}", now, context);
                continue;
            }

            try
            {
                if (batch.Stage == TranslationState.PivotSubmitted)
                    await CollectPivot(work, result.Response.Text, now, context);
                else
                    await CollectFanOut(work, result.Response.Text, now, context);
            }
            catch (Exception exception)
            {
                await FailAndReport(work, exception.Message, now, context);
            }
        }

        await _batches.Complete(batch.Id, usage,
            TranslationBudget.Cost(usage, _configuration.InputPerMillionUsd, _configuration.OutputPerMillionUsd),
            now, context.CancellationToken);
    }

    private async Task CollectPivot(TranslationWork work, string responseText, DateTimeOffset now,
        ConsumeContext context)
    {
        var pivot = TranslationResponseReader.ReadPivot(responseText);

        var violation = TranslationMarkers.Violation(work.Text, pivot.English);
        if (violation != null)
        {
            await FailAndReport(work, $"the pivot {violation}", now, context);
            return;
        }

        await _requests.CompletePivot(work.Id, pivot.SourceLanguage, responseText, now,
            context.CancellationToken);
    }

    private async Task FailAndReport(TranslationWork work, string reason, DateTimeOffset now,
        ConsumeContext context)
    {
        await _requests.Fail(work.Id, reason, now, context.CancellationToken);
        await context.Publish(new TextTranslationFailedEvent(work.SourceKey), context.CancellationToken);
    }

    private async Task CollectFanOut(TranslationWork work, string responseText, DateTimeOffset now,
        ConsumeContext context)
    {
        var pivot = TranslationResponseReader.ReadPivot(work.PivotJson!);
        var targets = TranslationTarget.ForSource(work.SourceLanguage);
        var kept = new Dictionary<string, string>();

        foreach (var (locale, rendered) in TranslationResponseReader.ReadTranslations(responseText))
        {
            if (!targets.Contains(locale)) continue;

            var violation = TranslationMarkers.Violation(work.Text, rendered);
            if (violation != null)
            {
                _logger.LogWarning("Discarding the {Locale} rendering of {SourceKey}: it {Violation}",
                    locale, work.SourceKey, violation);
                continue;
            }

            kept[locale] = rendered;
        }

        if (!TranslationTarget.SharesLanguage(TranslationTarget.Pivot, pivot.SourceLanguage))
            kept[TranslationTarget.Pivot] = pivot.English;

        if (kept.Count == 0)
        {
            await FailAndReport(work, "every rendering failed the marker check", now, context);
            return;
        }

        await _requests.CompleteTranslation(work.Id, now, context.CancellationToken);
        await context.Publish(new TextTranslatedEvent(work.SourceKey, work.Text, pivot.SourceLanguage, kept,
            $"{_configuration.PivotModelId}+{_configuration.FanOutModelId} via {TranslationTarget.Pivot} pivot"));
    }

    private static LanguageModelUsage Add(LanguageModelUsage total, LanguageModelUsage call)
    {
        return new LanguageModelUsage(
            total.InputTokens + call.InputTokens,
            total.OutputTokens + call.OutputTokens,
            total.CacheCreationInputTokens + call.CacheCreationInputTokens,
            total.CacheReadInputTokens + call.CacheReadInputTokens);
    }
}
