using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.Randomizer.Domain;
using ScoreTracker.Randomizer.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Randomizer.Infrastructure
{
    internal sealed class EFDrawRepository(IDbContextFactory<ChartAttemptDbContext> factory,
        IDateTimeOffsetAccessor clock) : IDrawRepository,
        IRequestHandler<GetDrawBySlugQuery, DrawDto?>,
        IRequestHandler<GetTournamentDrawsQuery, IEnumerable<DrawDto>>,
        IRequestHandler<GetActiveMatchesQuery, IReadOnlyList<ActiveMatches>>
    {
        private DateTimeOffset ADayAgo => clock.Now - LifeOfAMatch.MostWithoutAChange;

        public async Task<DrawDto> ReplacePersonalDraw(Guid userId, MixEnum mix, IReadOnlyList<Guid> chartIds,
            CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var draw = await database.Set<RandomizerDrawEntity>()
                .FirstOrDefaultAsync(d => d.UserId == userId, cancellationToken);
            if (draw == null)
            {
                draw = new RandomizerDrawEntity
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    Slug = Guid.NewGuid(),
                    CreatedAt = clock.Now
                };
                await database.Set<RandomizerDrawEntity>().AddAsync(draw, cancellationToken);
            }
            else
            {
                var oldCards = await database.Set<RandomizerDrawCardEntity>()
                    .Where(c => c.DrawId == draw.Id).ToArrayAsync(cancellationToken);
                database.Set<RandomizerDrawCardEntity>().RemoveRange(oldCards);
            }

            draw.Mix = mix.ToString();
            draw.Plan = null;
            draw.Name = null;
            draw.WhosPlaying = null;
            draw.UpdatedAt = clock.Now;
            await AddCards(database, draw.Id, chartIds, cancellationToken);
            await database.SaveChangesAsync(cancellationToken);
            return await Load(database, d => d.Id == draw.Id, cancellationToken)
                   ?? throw new InvalidOperationException("Draw vanished during creation.");
        }

        public async Task<DrawDto> CreateTournamentDraw(Guid tournamentId, string name, MixEnum mix,
            IReadOnlyList<Guid> chartIds, CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var draw = new RandomizerDrawEntity
            {
                Id = Guid.NewGuid(),
                TournamentId = tournamentId,
                Name = name,
                Slug = Guid.NewGuid(),
                Mix = mix.ToString(),
                CreatedAt = clock.Now,
                UpdatedAt = clock.Now
            };
            await database.Set<RandomizerDrawEntity>().AddAsync(draw, cancellationToken);
            await AddCards(database, draw.Id, chartIds, cancellationToken);
            await database.SaveChangesAsync(cancellationToken);
            return await Load(database, d => d.Id == draw.Id, cancellationToken)
                   ?? throw new InvalidOperationException("Draw vanished during creation.");
        }

        public async Task<DrawDto> RedrawCards(Guid drawId, MixEnum mix, IReadOnlyList<Guid> chartIds,
            CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var draw = await database.Set<RandomizerDrawEntity>()
                .FirstAsync(d => d.Id == drawId, cancellationToken);
            var oldCards = await database.Set<RandomizerDrawCardEntity>()
                .Where(c => c.DrawId == drawId).ToArrayAsync(cancellationToken);
            database.Set<RandomizerDrawCardEntity>().RemoveRange(oldCards);
            draw.Mix = mix.ToString();
            draw.Plan = null;
            draw.UpdatedAt = clock.Now;
            await AddCards(database, drawId, chartIds, cancellationToken);
            await database.SaveChangesAsync(cancellationToken);
            return await Load(database, d => d.Id == drawId, cancellationToken)
                   ?? throw new InvalidOperationException("Draw vanished during redraw.");
        }

        public async Task RenameDraw(Guid drawId, string name, CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var draw = await database.Set<RandomizerDrawEntity>()
                .FirstOrDefaultAsync(d => d.Id == drawId, cancellationToken);
            if (draw == null) return;

            draw.Name = name;
            await database.SaveChangesAsync(cancellationToken);
        }

        public async Task SetCardState(Guid drawId, Guid pullId, DrawCardState state,
            CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var card = await database.Set<RandomizerDrawCardEntity>()
                .FirstOrDefaultAsync(c => c.DrawId == drawId && c.PullId == pullId, cancellationToken);
            if (card == null) return;

            card.State = state.ToString();
            await Touch(database, drawId, cancellationToken);
            await database.SaveChangesAsync(cancellationToken);
        }

        public async Task<DrawDto> ClearVetoed(Guid drawId, CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var cards = await database.Set<RandomizerDrawCardEntity>()
                .Where(c => c.DrawId == drawId).ToArrayAsync(cancellationToken);
            var vetoed = cards.Where(c => StateOf(c).IsVetoed()).ToArray();
            database.Set<RandomizerDrawCardEntity>().RemoveRange(vetoed);
            var order = 1;
            foreach (var card in cards.Except(vetoed).OrderBy(c => c.Order)) card.Order = order++;

            await Touch(database, drawId, cancellationToken);
            await database.SaveChangesAsync(cancellationToken);
            return await Load(database, d => d.Id == drawId, cancellationToken)
                   ?? throw new InvalidOperationException("Draw vanished during compaction.");
        }

        public async Task<DrawDto> AddChart(Guid drawId, Guid chartId, CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var maxOrder = await database.Set<RandomizerDrawCardEntity>()
                .Where(c => c.DrawId == drawId)
                .Select(c => (int?)c.Order).MaxAsync(cancellationToken) ?? 0;
            await database.Set<RandomizerDrawCardEntity>().AddAsync(new RandomizerDrawCardEntity
            {
                PullId = Guid.NewGuid(),
                DrawId = drawId,
                ChartId = chartId,
                Order = maxOrder + 1,
                State = nameof(DrawCardState.None)
            }, cancellationToken);
            await Touch(database, drawId, cancellationToken);
            await database.SaveChangesAsync(cancellationToken);
            return await Load(database, d => d.Id == drawId, cancellationToken)
                   ?? throw new InvalidOperationException("Draw vanished while adding a chart.");
        }

        public async Task<DrawDto> Keep(Guid userId, OpenDraw draw, string? name, string? whosPlaying,
            Guid? slugOfAFirstOne, CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var (mix, plan, now, cards) = (draw.Mix.ToString(), PlanJson.Write(draw.Plan), clock.Now, CardsOf(draw));
            await Lay(database, cards, false, $"""
                UPDATE scores.RandomizerDraw
                SET @draw = Id, Mix = {mix}, [Plan] = {plan}, Name = {name}, WhosPlaying = {whosPlaying}, UpdatedAt = {now}
                WHERE UserId = {userId};
                IF @draw IS NULL
                BEGIN
                    SET @draw = NEWID();
                    INSERT INTO scores.RandomizerDraw (Id, UserId, Slug, Mix, [Plan], Name, WhosPlaying, CreatedAt, UpdatedAt)
                    VALUES (@draw, {userId}, {slugOfAFirstOne ?? Guid.NewGuid()}, {mix}, {plan}, {name}, {whosPlaying}, {now}, {now});
                END
                """, cancellationToken);
            var kept = await database.Set<RandomizerDrawEntity>().Where(d => d.UserId == userId)
                .Select(d => new { d.Id, d.Slug }).FirstAsync(cancellationToken);
            return new DrawDto(kept.Id, kept.Slug, draw.Mix, null, cards, name, draw.Plan, whosPlaying);
        }

        public async Task<DrawDto> DrawMatch(Guid tournamentId, OpenDraw draw, string numberedFor, string? whosPlaying,
            CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var (id, slug, now) = (Guid.NewGuid(), Guid.NewGuid(), clock.Now);
            await Lay(database, CardsOf(draw), false, $"""
                SET @draw = {id};
                DECLARE @named nvarchar(100) = {numberedFor};
                INSERT INTO scores.RandomizerDraw (Id, TournamentId, Slug, Mix, [Plan], Name, WhosPlaying, CreatedAt, UpdatedAt)
                SELECT @draw, {tournamentId}, {slug}, {draw.Mix.ToString()}, {PlanJson.Write(draw.Plan)},
                    CONCAT(@named, 1 + ISNULL(MAX(TRY_CAST(SUBSTRING(Name, LEN(@named) + 1, 9) AS int)), 0)), {whosPlaying}, {now}, {now}
                FROM scores.RandomizerDraw
                WHERE TournamentId = {tournamentId} AND LEFT(Name, LEN(@named)) = @named AND LEN(Name) - LEN(@named) BETWEEN 1 AND 9
                    AND SUBSTRING(Name, LEN(@named) + 1, 9) NOT LIKE '%[^0-9]%';
                """, cancellationToken);
            return (await Load(database, d => d.Id == id, cancellationToken))!;
        }

        public async Task KeepMatch(Guid drawId, OpenDraw draw, CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            await Lay(database, CardsOf(draw), true, $"""
                UPDATE scores.RandomizerDraw SET @draw = Id, [Plan] = {PlanJson.Write(draw.Plan)}, UpdatedAt = {clock.Now}
                WHERE Id = {drawId} AND DoneAt IS NULL AND UpdatedAt > {ADayAgo};
                """, cancellationToken);
        }

        public async Task PutBackMatch(DrawDto match, CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            await Lay(database, match.Cards, false, $"""
                IF NOT EXISTS (SELECT 1 FROM scores.RandomizerDraw WHERE Id = {match.Id})
                BEGIN
                    SET @draw = {match.Id};
                    INSERT INTO scores.RandomizerDraw (Id, TournamentId, Slug, Mix, [Plan], Name, WhosPlaying, CreatedAt, UpdatedAt, DoneAt)
                    VALUES (@draw, {match.TournamentId}, {match.Slug}, {match.Mix.ToString()}, {(match.Plan is { } plan ? PlanJson.Write(plan) : null)},
                        {match.Name}, {match.WhosPlaying}, {match.CreatedAt}, {match.UpdatedAt}, {match.DoneAt});
                END
                """, cancellationToken);
        }

        public async Task EditMatch(Guid drawId, string name, string? whosPlaying, CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            await database.Set<RandomizerDrawEntity>().Where(d => d.Id == drawId).ExecuteUpdateAsync(
                set => set.SetProperty(d => d.Name, name).SetProperty(d => d.WhosPlaying, whosPlaying), cancellationToken);
        }

        public async Task EndMatch(Guid drawId, CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var (now, aDayAgo) = (clock.Now, ADayAgo);
            await database.Set<RandomizerDrawEntity>()
                .Where(d => d.Id == drawId && d.DoneAt == null && d.UpdatedAt > aDayAgo)
                .ExecuteUpdateAsync(set => set.SetProperty(d => d.DoneAt, now), cancellationToken);
        }

        public async Task RestoreMatch(Guid drawId, bool takesBackTheEnd, CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var now = clock.Now;
            await database.Set<RandomizerDrawEntity>().Where(d => d.Id == drawId).ExecuteUpdateAsync(set => set
                .SetProperty(d => d.DoneAt, (DateTimeOffset?)null)
                .SetProperty(d => d.UpdatedAt, d => takesBackTheEnd ? d.UpdatedAt : now), cancellationToken);
        }

        public async Task<bool> Mark(Guid drawId, IReadOnlyDictionary<Guid, DrawCardState> marks,
            CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var states = JsonSerializer.Serialize(marks.Select(mark => new
            {
                PullId = mark.Key, State = mark.Value.ToString()
            }));
            return await database.Database.ExecuteSqlAsync($"""
                UPDATE card SET State = mark.State
                FROM scores.RandomizerDrawCard card
                JOIN scores.RandomizerDraw draw ON draw.Id = card.DrawId
                JOIN OPENJSON({states}) WITH (PullId uniqueidentifier, State nvarchar(20)) mark ON mark.PullId = card.PullId
                WHERE card.DrawId = {drawId} AND (draw.TournamentId IS NULL OR (draw.DoneAt IS NULL AND draw.UpdatedAt > {ADayAgo}));
                IF @@ROWCOUNT > 0 UPDATE scores.RandomizerDraw SET UpdatedAt = {clock.Now} WHERE Id = {drawId};
                """, cancellationToken) > 0;
        }

        public async Task<DrawOwner?> GetOwner(Guid drawId, CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            return await database.Set<RandomizerDrawEntity>().Where(d => d.Id == drawId)
                .Select(d => new DrawOwner(d.Slug, d.UserId, d.TournamentId)).FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<DrawDto?> GetDraw(Guid drawId, CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            return await Load(database, d => d.Id == drawId, cancellationToken);
        }

        public async Task<DrawDto?> GetActiveDraw(Guid? userId, Guid? tournamentId,
            CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var draw = tournamentId != null
                ? await database.Set<RandomizerDrawEntity>()
                    .Where(d => d.TournamentId == tournamentId)
                    .OrderByDescending(d => d.UpdatedAt)
                    .FirstOrDefaultAsync(cancellationToken)
                : await database.Set<RandomizerDrawEntity>()
                    .FirstOrDefaultAsync(d => d.UserId == userId, cancellationToken);
            return draw == null ? null : await Load(database, d => d.Id == draw.Id, cancellationToken);
        }

        public async Task<DrawDto?> GetBySlug(Guid slug, CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            return await Load(database, d => d.Slug == slug, cancellationToken);
        }

        public async Task<IEnumerable<DrawDto>> GetTournamentDraws(Guid tournamentId,
            CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var ofTheTournament = database.Set<RandomizerDrawEntity>().Where(d => d.TournamentId == tournamentId);
            var draws = await ofTheTournament.OrderByDescending(d => d.UpdatedAt).ToArrayAsync(cancellationToken);
            var cards = (await database.Set<RandomizerDrawCardEntity>()
                .Where(c => ofTheTournament.Any(d => d.Id == c.DrawId)).ToArrayAsync(cancellationToken)).ToLookup(c => c.DrawId);
            return draws.Select(draw => Read(draw, cards[draw.Id])).ToArray();
        }

        public async Task DeleteDraw(Guid drawId, CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var draw = await database.Set<RandomizerDrawEntity>()
                .FirstOrDefaultAsync(d => d.Id == drawId, cancellationToken);
            if (draw == null) return;

            database.Set<RandomizerDrawEntity>().Remove(draw);
            await database.SaveChangesAsync(cancellationToken);
        }

        public async Task<DrawDto?> Handle(GetDrawBySlugQuery request, CancellationToken cancellationToken)
        {
            return await GetBySlug(request.Slug, cancellationToken);
        }

        public async Task<IEnumerable<DrawDto>> Handle(GetTournamentDrawsQuery request,
            CancellationToken cancellationToken)
        {
            return await GetTournamentDraws(request.TournamentId, cancellationToken);
        }

        public async Task<IReadOnlyList<ActiveMatches>> Handle(GetActiveMatchesQuery request,
            CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var (tournaments, aDayAgo) = (request.Tournaments, ADayAgo);
            return await database.Set<RandomizerDrawEntity>()
                .Where(d => d.TournamentId != null && tournaments.Contains(d.TournamentId.Value) && d.DoneAt == null &&
                            d.UpdatedAt > aDayAgo)
                .GroupBy(d => d.TournamentId!.Value)
                .Select(matches => new ActiveMatches(matches.Key, matches.Count(), matches.Max(d => d.UpdatedAt)))
                .ToArrayAsync(cancellationToken);
        }

        private static async Task AddCards(ChartAttemptDbContext database, Guid drawId,
            IReadOnlyList<Guid> chartIds, CancellationToken cancellationToken)
        {
            await database.Set<RandomizerDrawCardEntity>().AddRangeAsync(chartIds.Select((chartId, i) =>
                new RandomizerDrawCardEntity
                {
                    PullId = Guid.NewGuid(),
                    DrawId = drawId,
                    ChartId = chartId,
                    Order = i + 1,
                    State = nameof(DrawCardState.None)
                }), cancellationToken);
        }

        private async Task Touch(ChartAttemptDbContext database, Guid drawId, CancellationToken cancellationToken)
        {
            var draw = await database.Set<RandomizerDrawEntity>()
                .FirstOrDefaultAsync(d => d.Id == drawId, cancellationToken);
            if (draw != null) draw.UpdatedAt = clock.Now;
        }

        private static DrawCardState StateOf(RandomizerDrawCardEntity card)
        {
            return Enum.TryParse<DrawCardState>(card.State, out var state) ? state : DrawCardState.None;
        }

        private static DrawCardDto[] CardsOf(OpenDraw draw)
        {
            return draw.Cards.Select((card, i) =>
                new DrawCardDto(card.Id, card.ChartId, i + 1, card.State, card.Bucket, card.IsKept)).ToArray();
        }

        private static async Task Lay(ChartAttemptDbContext database, IEnumerable<DrawCardDto> cards, bool marksStay,
            FormattableString findTheDraw, CancellationToken cancellationToken)
        {
            var rows = JsonSerializer.Serialize(cards.Select(card => new
            {
                card.PullId, card.ChartId, card.Order, State = card.State.ToString(), card.Bucket, card.IsKept
            }));
            var draw = string.Format(findTheDraw.Format,
                [..Enumerable.Range(2, findTheDraw.ArgumentCount).Select(i => $"{{{i}}}")]);
            await database.Database.ExecuteSqlAsync(FormattableStringFactory.Create($$"""
                SET XACT_ABORT ON;
                BEGIN TRANSACTION;
                EXEC sp_getapplock @Resource = 'scores.RandomizerDraw', @LockMode = 'Exclusive';

                DECLARE @draw uniqueidentifier;
                {{draw}}

                IF @draw IS NOT NULL
                BEGIN
                    DECLARE @cards TABLE (PullId uniqueidentifier PRIMARY KEY, ChartId uniqueidentifier, [Order] int,
                        State nvarchar(20), Bucket int, IsKept bit);
                    INSERT INTO @cards SELECT * FROM OPENJSON({0}) WITH (PullId uniqueidentifier, ChartId uniqueidentifier,
                        [Order] int, State nvarchar(20), Bucket int, IsKept bit);

                    DELETE FROM scores.RandomizerDrawCard
                    WHERE DrawId = @draw AND PullId NOT IN (SELECT PullId FROM @cards);
                    UPDATE card SET [Order] = new.[Order], State = IIF({1} = 1, card.State, new.State), Bucket = new.Bucket, IsKept = new.IsKept
                    FROM scores.RandomizerDrawCard card JOIN @cards new ON new.PullId = card.PullId
                    WHERE card.DrawId = @draw AND EXISTS (SELECT card.[Order], card.State, card.Bucket, card.IsKept
                        EXCEPT SELECT new.[Order], IIF({1} = 1, card.State, new.State), new.Bucket, new.IsKept);
                    INSERT INTO scores.RandomizerDrawCard (PullId, DrawId, ChartId, [Order], State, Bucket, IsKept)
                    SELECT PullId, @draw, ChartId, [Order], State, Bucket, IsKept FROM @cards new
                    WHERE NOT EXISTS (SELECT 1 FROM scores.RandomizerDrawCard WHERE DrawId = @draw AND PullId = new.PullId);
                END

                COMMIT;
                """, [rows, marksStay ? 1 : 0, ..findTheDraw.GetArguments()]), cancellationToken);
        }

        private static async Task<DrawDto?> Load(ChartAttemptDbContext database,
            Expression<Func<RandomizerDrawEntity, bool>> which, CancellationToken cancellationToken)
        {
            var draw = await database.Set<RandomizerDrawEntity>().FirstOrDefaultAsync(which, cancellationToken);
            if (draw == null) return null;

            return Read(draw, await database.Set<RandomizerDrawCardEntity>().Where(c => c.DrawId == draw.Id)
                .ToArrayAsync(cancellationToken));
        }

        private static DrawDto Read(RandomizerDrawEntity draw, IEnumerable<RandomizerDrawCardEntity> cards)
        {
            return new DrawDto(draw.Id, draw.Slug,
                Enum.TryParse<MixEnum>(draw.Mix, out var mix) ? mix : MixEnum.Phoenix,
                draw.TournamentId,
                cards.OrderBy(c => c.Order).Select(c =>
                    new DrawCardDto(c.PullId, c.ChartId, c.Order, StateOf(c), c.Bucket, c.IsKept == true)).ToArray(),
                draw.Name, PlanJson.Read(draw.Plan), draw.WhosPlaying, draw.DoneAt, draw.CreatedAt, draw.UpdatedAt);
        }
    }
}
