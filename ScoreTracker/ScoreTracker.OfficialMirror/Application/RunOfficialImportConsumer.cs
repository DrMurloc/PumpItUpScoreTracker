using System.Security.Authentication;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Messages;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.ScoreLedger.Contracts.Commands;

namespace ScoreTracker.OfficialMirror.Application;

internal sealed class RunOfficialImportConsumer : IConsumer<RunOfficialImportCommand>
{
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly IImportConcurrencyGuard _guard;
    private readonly ILogger _logger;
    private readonly IMediator _mediator;
    private readonly IImportResultRepository _results;

    public RunOfficialImportConsumer(IMediator mediator, ICurrentUserAccessor currentUser,
        IImportConcurrencyGuard guard, IImportResultRepository results, IDateTimeOffsetAccessor dateTime,
        ILogger<RunOfficialImportConsumer> logger)
    {
        _mediator = mediator;
        _currentUser = currentUser;
        _guard = guard;
        _results = results;
        _dateTime = dateTime;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<RunOfficialImportCommand> context)
    {
        var message = context.Message;
        Guid? resultId = null;
        var outcome = ImportOutcome.Completed;
        var reportIt = true;
        var deepScanSlot = false;
        int? saved = null;
        try
        {
            resultId = await _results.Open(message.UserId, message.Mix, message.Kind, message.CardId,
                _dateTime.Now, context.CancellationToken);

            var user = await _mediator.Send(new GetUserByIdQuery(message.UserId), context.CancellationToken);
            if (user != null) _currentUser.SetScopedUser(user);

            if (message.Kind == ImportKind.DeepScan)
            {
                deepScanSlot = _guard.TryBeginDeepScan();
                if (!deepScanSlot)
                {
                    saved = 0;
                    await _mediator.Publish(new ImportStatusErrorEvent(message.UserId,
                            "Another deep scan is running — try again in a few minutes", message.Mix,
                            ImportFailure.NoRoomForADeepScan),
                        context.CancellationToken);
                    return;
                }
            }

            _guard.Started(message.UserId, message.Mix, _dateTime.Now);

            var sessionId = await _mediator.Send(
                new BeginScoreSessionCommand(message.UserId, message.Mix, ScoreJournalEntry.OfficialImportSource,
                    message.ExpectedGameTag, message.CardId), context.CancellationToken);
            await _results.AttachSession(resultId.Value, sessionId, context.CancellationToken);

            saved = await _mediator.Send(new ExecuteImportCommand(message.UserId, message.Mix, message.Sid,
                    message.CardId, message.ExpectedGameTag, message.IncludeBroken, sessionId, message.Kind),
                context.CancellationToken);
        }
        catch (InvalidCredentialException exception)
        {
            outcome = ImportOutcome.CredentialRejected;
            await _mediator.Publish(
                new ImportStatusErrorEvent(message.UserId, "Invalid Login Information", message.Mix,
                    exception.InnerException is NoGameAccountAssociatedException
                        ? ImportFailure.NoGameProfile
                        : ImportFailure.SignInRefused),
                context.CancellationToken);
        }
        catch (NoGameAccountAssociatedException)
        {
            outcome = ImportOutcome.CredentialRejected;
            await _mediator.Publish(
                new ImportStatusErrorEvent(message.UserId,
                    "No game profile is associated with this account yet.", message.Mix,
                    ImportFailure.NoGameProfile),
                context.CancellationToken);
        }
        catch (Exception) when (context.CancellationToken.IsCancellationRequested)
        {
            reportIt = false;
        }
        catch (Exception exception)
        {
            outcome = ImportOutcomeClassifier.For(exception);
            _logger.LogError(exception, "Import failed for {UserId} on {Mix} ({Kind}, {Outcome})", message.UserId,
                message.Mix, message.Kind, outcome);
            await _mediator.Publish(new ImportStatusErrorEvent(message.UserId, ImportFailureMessage.For(outcome),
                    message.Mix,
                    outcome == ImportOutcome.PiuGameError ? ImportFailure.OfficialSite : ImportFailure.PiuScores),
                context.CancellationToken);
        }
        finally
        {
            if (deepScanSlot) _guard.EndDeepScan();
            _guard.End(message.UserId);
            if (reportIt && resultId is { } id)
                await _results.Close(id, _dateTime.Now, outcome, saved, CancellationToken.None);
        }
    }
}
