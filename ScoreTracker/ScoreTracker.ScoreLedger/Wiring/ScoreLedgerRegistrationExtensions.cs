using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Application;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.ScoreLedger.Infrastructure;

namespace ScoreTracker.ScoreLedger.Wiring;

public static class ScoreLedgerRegistrationExtensions
{
    public static IServiceCollection AddScoreLedger(this IServiceCollection services)
    {
        services.AddTransient<IPhoenixRecordRepository, EFPhoenixRecordsRepository>();
        services.AddTransient<IScoreJournalRepository, EFScoreJournalRepository>();
        services.AddTransient<IMaxComboRepository, EFMaxComboRepository>();
        services.AddTransient<IScoreSessionRepository, EFScoreSessionRepository>();
        services.AddTransient<IXXChartAttemptRepository, EFXXChartAttemptRepository>();
        services.AddTransient<IScoreReader, EFPhoenixRecordsRepository>();
        services.AddTransient<IStoredScoreReader, EFStoredScoreReader>();
        services.AddTransient<IScoreLeftoverReader, EFScoreLeftoverReader>();
        services.AddTransient<IScoreAttemptReader, SessionAttemptReader>();
        services.AddTransient<IPlayedSessionReader, EFPlayedSessionReader>();
        services.AddTransient<IPhoenixRecordStatsRepository, EFPhoenixRecordStatsRepository>();
        services.AddTransient<IAccountPurgeRepository, EFAccountPurgeRepository>();
        services.AddTransient<ILedgerStatsRepository, EFLedgerStatsRepository>();
        services.AddTransient<ILimboChartRepository, EFLimboChartRepository>();
        services.AddTransient<IScorePopulationRepository, EFScorePopulationRepository>();
        services.AddSingleton<IPlayerScoreBatchAccumulator, PlayerScoreBatchAccumulator>();
        services.AddSingleton<SittingGate>();
        services.AddSingleton<PeerScoreStore>();
        services.AddTransient<SeasonalBestWriter>();
        services.AddSingleton<IDbModelContribution, ScoreLedgerModelContribution>();
        return services;
    }

    public static void AddScoreLedgerConsumers(this IRegistrationConfigurator configurator)
    {
        configurator.AddConsumer<UpdatePhoenixRecordHandler>();
        configurator.AddConsumer<AccountPurgeConsumer>(purge => purge.ConcurrentMessageLimit = 1);
        configurator.AddConsumer<RebuildLatestSessionsConsumer>();
        configurator.AddConsumer<BackfillMaxCombosConsumer>(backfill => backfill.ConcurrentMessageLimit = 1);
        configurator.AddConsumer<BackfillStageBreakCausesConsumer>();
        configurator.AddConsumer<CountScoresConsumer>(count => count.ConcurrentMessageLimit = 1);
        configurator.AddConsumer<MeasureCalculatorScoresConsumer>(measure => measure.ConcurrentMessageLimit = 1);
        configurator.AddConsumer<SessionRecoverySaga>();
        configurator.AddConsumer<PeerScoreCacheConsumer>();
        configurator.AddConsumer<SeasonalBestBackfillConsumer>();
        configurator.AddConsumer<SittingSaga>();
    }
}
