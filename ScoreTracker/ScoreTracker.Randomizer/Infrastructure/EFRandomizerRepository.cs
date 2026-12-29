using ScoreTracker.Randomizer.Infrastructure.Entities;
using ScoreTracker.Randomizer.Domain;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.Randomizer.Contracts;
using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Randomizer.Infrastructure
{
    internal sealed class EFRandomizerRepository(IDbContextFactory<ChartAttemptDbContext> factory,
        IOptions<JsonSerializerOptions> jsonOptions, ICurrentUserAccessor currentUser) : IRandomizerRepository,
        IRequestHandler<GetRandomSettingsQuery, IEnumerable<SavedRandomizerSettings>>,
        IRequestHandler<GetTournamentRandomSettingsQuery, IEnumerable<SavedRandomizerSettings>>,
        IRequestHandler<GetSharedSettingsQuery, SavedRandomizerSettings?>
    {
        public async Task SaveSettings(Guid userId, Name settingsName, RandomSettings settings, MixEnum mix,
            CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var named = await Named(database, userId, settingsName, cancellationToken);
            var entity = named.FirstOrDefault(preset => IsOn(preset, mix)) ?? (named.Count == 1 ? named[0] : null);

            if (entity == null)
            {
                await database.Set<UserRandomSettingsEntity>().AddAsync(new UserRandomSettingsEntity
                {
                    Name = settingsName.ToString(),
                    UserId = userId,
                    Json = JsonSerializer.Serialize(settings),
                    Mix = mix.ToString()
                }, cancellationToken);
            }
            else
            {
                entity.Json = JsonSerializer.Serialize(settings);
                entity.Mix = mix.ToString();
                entity.Plan = null;
            }

            await database.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> SavePreset(Guid userId, Name name, DrawPlan plan, MixEnum mix,
            CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var (preset, wasThere) = await NamedOrNew(database, userId, name, mix, cancellationToken);
            preset.Plan = PlanJson.Write(plan);
            await database.SaveChangesAsync(cancellationToken);
            return wasThere;
        }

        public async Task<bool> CopyPreset(Guid userId, Guid linkId, CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var shared = await database.Set<UserRandomSettingsEntity>().AsNoTracking()
                .FirstOrDefaultAsync(preset => preset.ShareToken == linkId, cancellationToken);
            if (shared == null) return false;

            var (copy, _) = await NamedOrNew(database, userId, shared.Name, ParseMix(shared.Mix), cancellationToken);
            (copy.Json, copy.Plan) = (shared.Json, shared.Plan);
            await database.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task DeleteSettings(Guid userId, Name settingsName, MixEnum mix,
            CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var entities = (await Named(database, userId, settingsName, cancellationToken))
                .Where(preset => IsOn(preset, mix));
            database.Set<UserRandomSettingsEntity>().RemoveRange(entities);
            await database.SaveChangesAsync(cancellationToken);
        }

        public async Task SaveTournamentSettings(Guid tournamentId, Name settingsName, RandomSettings settings,
            MixEnum mix, CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var nameString = settingsName.ToString();
            var entity = await database.Set<TournamentRandomSettingsEntity>()
                .Where(t => t.TournamentId == tournamentId && t.Name == nameString)
                .FirstOrDefaultAsync(cancellationToken);
            if (entity == null)
            {
                await database.Set<TournamentRandomSettingsEntity>().AddAsync(new TournamentRandomSettingsEntity
                {
                    TournamentId = tournamentId,
                    Name = nameString,
                    Json = JsonSerializer.Serialize(settings),
                    Mix = mix.ToString()
                }, cancellationToken);
            }
            else
            {
                entity.Json = JsonSerializer.Serialize(settings);
                entity.Mix = mix.ToString();
                entity.Plan = null;
            }

            await database.SaveChangesAsync(cancellationToken);
        }

        public Task AddTournamentPreset(Guid tournamentId, Name name, MixEnum mix, DrawPlan? plan,
            CancellationToken cancellationToken)
        {
            return InTurn(tournamentId, (all, presets) =>
            {
                if (Named(presets, name) != null) return false;

                MakeSureThereIsRoom(presets);
                all.Add(APreset(tournamentId, name, mix, plan == null ? PlanJson.OfANameThatWaits : PlanJson.Write(plan)));
                return true;
            }, cancellationToken);
        }

        public Task<bool> SaveTournamentPreset(Guid tournamentId, Name name, DrawPlan plan, MixEnum mix,
            CancellationToken cancellationToken)
        {
            return InTurn(tournamentId, (all, presets) =>
            {
                if (Named(presets, name) is not { } there)
                {
                    MakeSureThereIsRoom(presets);
                    all.Add(APreset(tournamentId, name, mix, PlanJson.Write(plan)));
                    return false;
                }

                (there.Plan, there.Mix) = (PlanJson.Write(plan), mix.ToString());
                return true;
            }, cancellationToken);
        }

        public Task<bool> RenameTournamentPreset(Guid tournamentId, Name name, Name newName,
            CancellationToken cancellationToken)
        {
            return InTurn(tournamentId, (_, presets) =>
            {
                var preset = Named(presets, name);
                if (Named(presets, newName) is { } other && other != preset) return false;

                if (preset != null) preset.Name = newName.ToString();
                return true;
            }, cancellationToken);
        }

        public async Task DeleteTournamentSettings(Guid tournamentId, Name settingsName,
            CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var nameString = settingsName.ToString();
            var entities = (await database.Set<TournamentRandomSettingsEntity>()
                .Where(t => t.TournamentId == tournamentId && t.Name == nameString)
                .ToArrayAsync(cancellationToken)).Where(t => settingsName == t.Name);
            database.Set<TournamentRandomSettingsEntity>().RemoveRange(entities);
            await database.SaveChangesAsync(cancellationToken);
        }

        public async Task<Guid> EnsureShareToken(Guid userId, Name settingsName, MixEnum mix, Guid? idOfAFirstOne,
            CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var entity = (await Named(database, userId, settingsName, cancellationToken))
                .First(preset => IsOn(preset, mix));
            if (entity.ShareToken == null)
            {
                entity.ShareToken = idOfAFirstOne ?? Guid.NewGuid();
                await database.SaveChangesAsync(cancellationToken);
            }

            return entity.ShareToken.Value;
        }

        public async Task<IEnumerable<SavedRandomizerSettings>> Handle(GetRandomSettingsQuery request,
            CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var userId = currentUser.User.Id;
            return (await database.Set<UserRandomSettingsEntity>().Where(u => u.UserId == userId).ToArrayAsync(cancellationToken))
                .Select(e => ToRecord(e.Name, e.Json, e.Mix, e.Plan) with { LinkId = e.ShareToken });
        }

        public async Task<IEnumerable<SavedRandomizerSettings>> Handle(GetTournamentRandomSettingsQuery request,
            CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            return (await database.Set<TournamentRandomSettingsEntity>()
                    .Where(t => t.TournamentId == request.TournamentId).OrderBy(t => t.Id)
                    .ToArrayAsync(cancellationToken))
                .Select(t => ToRecord(t.Name, t.Json, t.Mix, t.Plan));
        }

        public async Task<SavedRandomizerSettings?> Handle(GetSharedSettingsQuery request,
            CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var entity = await database.Set<UserRandomSettingsEntity>()
                .FirstOrDefaultAsync(u => u.ShareToken == request.ShareToken, cancellationToken);
            return entity == null ? null : ToRecord(entity.Name, entity.Json, entity.Mix, entity.Plan);
        }

        private async Task<bool> InTurn(Guid tournamentId,
            Func<DbSet<TournamentRandomSettingsEntity>, IReadOnlyList<TournamentRandomSettingsEntity>, bool> change,
            CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            var all = database.Set<TournamentRandomSettingsEntity>();
            var changed = change(all, await all.FromSql($"""
                SELECT * FROM scores.TournamentRandomSettings WITH (UPDLOCK, HOLDLOCK) WHERE TournamentId = {tournamentId}
                """).ToArrayAsync(cancellationToken));
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return changed;
        }

        private static TournamentRandomSettingsEntity? Named(IEnumerable<TournamentRandomSettingsEntity> presets, Name name)
        {
            return presets.FirstOrDefault(preset => name == preset.Name);
        }

        private static void MakeSureThereIsRoom(IReadOnlyCollection<TournamentRandomSettingsEntity> presets)
        {
            if (presets.Count >= SavedRandomizerSettings.MostOfATournament)
                throw new RandomizerException(
                    $"A tournament has {SavedRandomizerSettings.MostOfATournament} presets at most.");
        }

        private static TournamentRandomSettingsEntity APreset(Guid tournamentId, Name name, MixEnum mix, string plan)
        {
            return new TournamentRandomSettingsEntity
            {
                TournamentId = tournamentId, Name = name.ToString(), Mix = mix.ToString(), Plan = plan
            };
        }

        private static async Task<IReadOnlyList<UserRandomSettingsEntity>> Named(ChartAttemptDbContext database,
            Guid userId, Name name, CancellationToken cancellationToken)
        {
            var nameString = name.ToString();
            return (await database.Set<UserRandomSettingsEntity>()
                    .Where(preset => preset.UserId == userId && preset.Name == nameString).ToArrayAsync(cancellationToken))
                .Where(preset => Name.From(preset.Name) == name).ToArray();
        }

        private static async Task<(UserRandomSettingsEntity Preset, bool WasThere)> NamedOrNew(
            ChartAttemptDbContext database, Guid userId, Name name, MixEnum mix, CancellationToken cancellationToken)
        {
            if ((await Named(database, userId, name, cancellationToken)).FirstOrDefault(preset => IsOn(preset, mix)) is
                { } there) return (there, true);
            if (await database.Set<UserRandomSettingsEntity>().CountAsync(preset => preset.UserId == userId,
                    cancellationToken) >= SavedRandomizerSettings.MostOfAPlayer)
                throw new RandomizerException($"A player has {SavedRandomizerSettings.MostOfAPlayer} presets at most.");

            var added = new UserRandomSettingsEntity { UserId = userId, Name = name.ToString(), Mix = mix.ToString() };
            database.Set<UserRandomSettingsEntity>().Add(added);
            return (added, false);
        }

        private static bool IsOn(UserRandomSettingsEntity preset, MixEnum mix)
        {
            return ParseMix(preset.Mix) == mix;
        }

        private SavedRandomizerSettings ToRecord(string name, string json, string mix, string? plan)
        {
            var settings = JsonSerializer.Deserialize<RandomSettings>(json, jsonOptions.Value) ?? new RandomSettings();
            return new SavedRandomizerSettings(name, settings, ParseMix(mix),
                plan == null ? OldSettings.ToPlan(settings) : PlanJson.Read(plan));
        }

        private static MixEnum ParseMix(string mix)
        {
            return Enum.TryParse<MixEnum>(mix, out var parsed) ? parsed : MixEnum.Phoenix;
        }
    }
}
