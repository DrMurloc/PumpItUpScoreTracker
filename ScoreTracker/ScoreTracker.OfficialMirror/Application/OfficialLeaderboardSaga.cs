using ScoreTracker.Domain.Services;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Messages;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts.Events;
using ScoreTracker.OfficialMirror.Domain;
using System.Text.RegularExpressions;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Application.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.OfficialMirror.Application
{
    internal sealed class OfficialLeaderboardSaga :
        IRequestHandler<ImportOfficialPlayerScoresCommand, OfficialImportResult>,
        IRequestHandler<ExecuteImportCommand, int>,
        IRequestHandler<UpdateSongImagesCommand>,
        IRequestHandler<GetGameCardsQuery, IEnumerable<GameCardRecord>>,
        IRequestHandler<GetOfficialUcsEntryQuery, PiuGameUcsEntry?>,
        IRequestHandler<GetOfficialAccountDataQuery, PiuGameAccountDataImport>,
        IRequestHandler<GetPiuGameAccountIdentityQuery, Contracts.PiuGameAccountIdentity>
    {
        private readonly IOfficialSiteClient _officialSite;
        private readonly IOfficialPlayerIdentityRepository _identity;
        private readonly ICurrentUserAccessor _currentUser;
        private readonly IMediator _mediator;
        private readonly IBus _bus;
        private readonly IFileUploadClient _files;
        private readonly IChartRepository _charts;
        private readonly ISessionDeliveryClient _sessionDelivery;
        private readonly ILogger _logger;
        private readonly IDateTimeOffsetAccessor _dateTime;
        private readonly IImportConcurrencyGuard _guard;

        public OfficialLeaderboardSaga(IOfficialSiteClient officialSite,
            IOfficialPlayerIdentityRepository identity,
            ICurrentUserAccessor currentUser,
            IMediator mediator,
            ISessionDeliveryClient sessionDelivery,
            ILogger<OfficialLeaderboardSaga> logger,
            IBus bus, IFileUploadClient files, IChartRepository charts,
            IDateTimeOffsetAccessor dateTime, IImportConcurrencyGuard guard)
        {
            _guard = guard;
            _sessionDelivery = sessionDelivery;
            _officialSite = officialSite;
            _identity = identity;
            _currentUser = currentUser;
            _mediator = mediator;
            _logger = logger;
            _bus = bus;
            _files = files;
            _charts = charts;
            _dateTime = dateTime;
        }

        public async Task<PiuGameUcsEntry?> Handle(GetOfficialUcsEntryQuery request,
            CancellationToken cancellationToken)
        {
            return await _officialSite.GetUcs(request.PiuGameId, cancellationToken);
        }

        public async Task<PiuGameAccountDataImport> Handle(GetOfficialAccountDataQuery request,
            CancellationToken cancellationToken)
        {
            var sid = await _officialSite.SignIn(request.Mix, request.Username, request.Password, cancellationToken);
            return await _officialSite.GetAccountData(request.Mix, sid, null, cancellationToken);
        }

        public async Task<Contracts.PiuGameAccountIdentity> Handle(GetPiuGameAccountIdentityQuery request,
            CancellationToken cancellationToken)
        {
            return await _officialSite.GetAccountIdentity(request.Mix, request.Username, request.Password,
                cancellationToken);
        }

        public async Task<OfficialImportResult> Handle(ImportOfficialPlayerScoresCommand request,
            CancellationToken cancellationToken)
        {
            var userId = _currentUser.User.Id;
            var slot = _guard.TryBegin(userId, request.Mix, _dateTime.Now, cooldownApplies: true);
            if (slot.Outcome == ImportSlotOutcome.AlreadyRunning)
                return new OfficialImportResult(OfficialImportOutcome.AlreadyRunning);
            if (slot.Outcome == ImportSlotOutcome.CoolingDown)
                return new OfficialImportResult(OfficialImportOutcome.CoolingDown, slot.RetryAfter);

            try
            {
                var sid = await _officialSite.SignIn(request.Mix, request.Username, request.Password,
                    cancellationToken);
                var cards = (await _officialSite.GetGameCards(request.Mix, sid, cancellationToken)).ToArray();
                var card = cards.First();
                if (!string.IsNullOrWhiteSpace(request.GameTag))
                {
                    var named = cards.FirstOrDefault(c => c.GameTag == request.GameTag);
                    if (named == null) return new OfficialImportResult(OfficialImportOutcome.GameTagNotFound);
                    card = named;
                }

                _guard.Started(userId, request.Mix, _dateTime.Now);
                await RunImport(userId, request.Mix, sid, card.Id, card.GameTag, request.IncludeBroken,
                    cancellationToken);
                return new OfficialImportResult(OfficialImportOutcome.Imported);
            }
            finally
            {
                _guard.End(userId);
            }
        }

        public Task<int> Handle(ExecuteImportCommand request, CancellationToken cancellationToken)
        {
            return RunImport(request.UserId, request.Mix, request.Sid, request.CardId, request.ExpectedGameTag,
                request.IncludeBroken, cancellationToken, request.SessionId, request.Kind);
        }

        internal async Task<int> RunImport(Guid userId, MixEnum mix, string sid, string cardId,
            string expectedGameTag, bool includeBroken, CancellationToken cancellationToken, Guid? sessionId = null,
            ImportKind kind = ImportKind.Standard)
        {
            var importSessionId = sessionId ?? await _mediator.Send(
                new BeginScoreSessionCommand(userId, mix, ScoreJournalEntry.OfficialImportSource,
                    expectedGameTag, cardId), cancellationToken);

            await _mediator.Publish(new ImportStatusUpdatedEvent(userId, "Importing your scores…",
                Array.Empty<RecordedPhoenixScore>(), mix), cancellationToken);

            var accountData =
                await _officialSite.GetAccountData(mix, sid, cardId, cancellationToken);

            if (accountData.AccountName == "INVALID")
            {
                await _mediator.Publish(new ImportStatusErrorEvent(userId, "Invalid Login Information", mix,
                        ImportFailure.SignInRefused),
                    cancellationToken);
                return 0;
            }

            var linkedTag =
                await _identity.LinkPlayer(mix, accountData.AccountName, userId, _dateTime.Now, cancellationToken);
            await _bus.Publish(new OfficialPlayerLinkedEvent(mix, linkedTag, userId), cancellationToken);

            if (mix == MixEnum.Phoenix2)
                await BackfillCardAliases(userId, mix, sid, cancellationToken);

            try
            {
                await _sessionDelivery.DeliverSession(userId, mix, RedactedString.From(accountData.Sid),
                    accountData.AccountName, cancellationToken);
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Session delivery threw during import for {UserId}", userId);
            }

            await _mediator.Send(new SaveUserUiSettingCommand("GameTag", accountData.AccountName), cancellationToken);
            await _mediator.Send(
                new UpdateUserGameProfileCommand(accountData.AccountName, accountData.AvatarUrl),
                cancellationToken);

            var settings = await _mediator.Send(new GetUserUiSettingsQuery(userId), cancellationToken);
            int? maxPages = null;
            int? limit = null;
            const string pageCountSetting = "PreviousPageCount";
            if (mix == MixEnum.Phoenix)
            {
                maxPages = await _officialSite.GetScorePageCount(mix, sid, cancellationToken);
                limit = settings.TryGetValue(pageCountSetting, out var result)
                    ? int.TryParse(result, out var previous) ? maxPages - previous + 1 : null
                    : null;
            }

            var saves = new List<ScoreSaveResult>();
            var titles = accountData.Titles.Select(t => t.ToString()).ToArray();
            int saved;
            var deeper = (Added: 0, Checked: 0);
            try
            {
                saves.AddRange(await _mediator.Send(new ClaimScoreBatchCommand(userId, mix), cancellationToken));
                var scrape = await _officialSite.GetRecordedScores(mix, userId, sid, cardId, includeBroken, limit,
                    cancellationToken);
                await _mediator.Send(new RecordObservedPlaysCommand(userId, mix,
                    ScoreJournalEntry.OfficialImportSource, importSessionId, scrape.Plays, includeBroken),
                    cancellationToken);
                saved = await SaveBests(userId, mix, importSessionId, scrape.Bests.ToArray(), saves,
                    cancellationToken);
                if (kind != ImportKind.Standard)
                    deeper = await ReadDeeper(userId, mix, sid, importSessionId, kind, includeBroken, saves,
                        cancellationToken);

                if (maxPages != null)
                    await _mediator.Send(new SaveUserUiSettingCommand(pageCountSetting, maxPages.Value.ToString()),
                        cancellationToken);
            }
            catch (Exception) when (saves.Count > 0 && !cancellationToken.IsCancellationRequested)
            {
                try
                {
                    await Announce(userId, mix, importSessionId, saves, titles, CancellationToken.None);
                }
                catch (Exception announceFailure)
                {
                    _logger.LogError(announceFailure,
                        "Could not announce the scores a failed import saved for {UserId} on {Mix}", userId, mix);
                }

                throw;
            }

            await Announce(userId, mix, importSessionId, saves, titles, cancellationToken);
            await _mediator.Publish(new ImportStatusUpdatedEvent(userId, "Charts finished saving",
                Array.Empty<RecordedPhoenixScore>(), mix), cancellationToken);
            if (kind != ImportKind.Standard)
                await _mediator.Publish(new ImportCheckCompletedEvent(userId, mix, deeper.Added, deeper.Checked),
                    cancellationToken);
            return saved + deeper.Added;
        }

        private async Task<(int Added, int Checked)> ReadDeeper(Guid userId, MixEnum mix, string sid,
            Guid sessionId, ImportKind kind, bool includeBroken, ICollection<ScoreSaveResult> saves,
            CancellationToken cancellationToken)
        {
            int? censusPasses = null;
            IReadOnlyCollection<string> buckets = new[] { CensusBuckets.All };
            if (kind == ImportKind.Check)
            {
                var official = await _officialSite.GetOfficialCensus(mix, userId, sid, cancellationToken);
                var charts = (await _charts.GetCharts(mix, cancellationToken: cancellationToken))
                    .ToDictionary(c => c.Id);
                var records = await _mediator.Send(new GetPhoenixRecordsQuery(userId, mix), cancellationToken);
                var local = LocalCensusBuilder.Build(mix, records, charts, official.Buckets.Keys.ToArray());

                censusPasses = official.TotalPasses;
                buckets = CensusDiff.BucketsToRepair(CensusDiff.Compare(official, local));
                if (buckets.Count == 0) return (0, official.TotalPasses);

                await _mediator.Publish(new ImportStatusUpdatedEvent(userId, "Reading the levels that don't match",
                    Array.Empty<RecordedPhoenixScore>(), mix), cancellationToken);
            }

            var found = await _officialSite.GetBestScoresIn(mix, userId, sid, buckets, includeBroken,
                cancellationToken);
            var added = await SaveBests(userId, mix, sessionId, found.ToArray(), saves, cancellationToken);
            return (added, censusPasses ?? found.Count);
        }

        private Task Announce(Guid userId, MixEnum mix, Guid sessionId, IReadOnlyList<ScoreSaveResult> saves,
            IReadOnlyList<string> titles, CancellationToken cancellationToken)
        {
            return _mediator.Send(new AnnounceScoreChangesCommand(userId, mix, sessionId, saves, titles),
                cancellationToken);
        }

        internal async Task<int> SaveBests(Guid userId, MixEnum mix, Guid sessionId,
            OfficialRecordedScore[] scores, ICollection<ScoreSaveResult> saves, CancellationToken cancellationToken)
        {
            var existingScores =
                (await _mediator.Send(new GetPhoenixRecordsQuery(userId, mix), cancellationToken))
                .ToDictionary(s => s.ChartId);
            var toSave = scores.Where(s =>
                    BestAttemptPolicy.Beats(existingScores.GetValueOrDefault(s.Chart.Id), s.Score,
                        BestAttemptPolicy.PlateFor(s.IsBroken, s.Plate), s.IsBroken))
                .ToArray();

            var count = 0;
            var batch = new List<RecordedPhoenixScore>();
            foreach (var score in toSave)
            {
                saves.Add(await _mediator.Send(
                    new UpdatePhoenixBestAttemptCommand(score.Chart.Id, score.IsBroken, score.Score, score.Plate,
                        KeepBestStats: true,
                        Source: ScoreJournalEntry.OfficialImportSource, Mix: mix,
                        SessionId: sessionId,
                        RecordedAt: score.RecordedAt,
                        Judgements: score.Judgements,
                        RaisedExistingRecord: existingScores.ContainsKey(score.Chart.Id),
                        DeferAnnouncement: true),
                    cancellationToken));
                count++;
                batch.Add(new RecordedPhoenixScore(score.Chart.Id, score.Score, score.Plate, score.IsBroken,
                    score.RecordedAt ?? _dateTime.Now));

                if (count % 10 != 0) continue;

                await _mediator.Publish(
                    new ImportStatusUpdatedEvent(userId, $"Saving chart result {count} of {toSave.Length}",
                        batch.ToArray(), mix, ImportStep.Saving(count, toSave.Length)),
                    cancellationToken);
                batch.Clear();
            }

            if (batch.Count > 0)
                await _mediator.Publish(
                    new ImportStatusUpdatedEvent(userId, $"Saving chart result {count} of {toSave.Length}",
                        batch.ToArray(), mix, ImportStep.Saving(count, toSave.Length)),
                    cancellationToken);
            return toSave.Length;
        }

        private async Task BackfillCardAliases(Guid userId, MixEnum mix, string sid,
            CancellationToken cancellationToken)
        {
            var cards = await _officialSite.GetGameCards(mix, sid, cancellationToken);
            foreach (var alias in cards.Select(c => $"card:{c.Id}"))
            {
                var owner = await _mediator.Send(new GetUserByExternalLoginQuery(alias, "PiuGame"),
                    cancellationToken);
                if (owner == null)
                    await _mediator.Send(new CreateExternalLoginCommand(userId, alias, "PiuGame"),
                        cancellationToken);
            }
        }

        private static readonly Regex NonAlphanumeric = new("[^a-zA-Z0-9]", RegexOptions.Compiled);

        public async Task Handle(UpdateSongImagesCommand request, CancellationToken cancellationToken)
        {
            var (entries, _) =
                await _officialSite.GetOfficialChartLeaderboardEntries(MixEnum.Phoenix, cancellationToken);
            foreach (var songGroup in entries.GroupBy(e => e.Chart.Song.Name))
            {
                var song = songGroup.First().Chart.Song;
                var songHasImageAlready = !song.ImagePath.ToString()
                    .EndsWith("placeholder.png", StringComparison.OrdinalIgnoreCase);
                if (!request.IncludeSongsAlreadyWithImages &&
                    songHasImageAlready) continue;

                var piuGamePath = songGroup.First().SongImage;
                var newImage = songHasImageAlready
                    ? song.ImagePath.PathAndQuery
                    : "/songs/" + NonAlphanumeric.Replace(song.Name, "") + "." +
                      piuGamePath.GetLeftPart(UriPartial.Path).Split(".")[^1];
                var newPath = await _files.CopyFromSource(piuGamePath, newImage, cancellationToken);
                await _charts.UpdateSongImage(song.Name, newPath, cancellationToken);
            }
        }

        public async Task<IEnumerable<GameCardRecord>> Handle(GetGameCardsQuery request,
            CancellationToken cancellationToken)
        {
            var sid = await _officialSite.SignIn(request.Mix, request.Username, request.Password, cancellationToken);
            return await _officialSite.GetGameCards(request.Mix, sid, cancellationToken);
        }

    }
}
