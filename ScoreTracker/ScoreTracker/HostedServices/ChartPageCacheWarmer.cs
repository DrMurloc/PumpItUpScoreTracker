using MediatR;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.HostedServices
{
    public sealed class ChartPageCacheWarmer : IHostedService
    {
        private readonly ILogger<ChartPageCacheWarmer> _logger;
        private readonly IServiceProvider _services;

        public ChartPageCacheWarmer(IServiceProvider services, ILogger<ChartPageCacheWarmer> logger)
        {
            _services = services;
            _logger = logger;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            _ = Task.Run(() => WarmAsync(cancellationToken), cancellationToken);
            return Task.CompletedTask;
        }

        private async Task WarmAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var scope = _services.CreateScope();
                var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

                var chart = (await mediator.Send(new GetChartsQuery(MixEnum.Phoenix), cancellationToken))
                    .FirstOrDefault();
                if (chart == null) return;

                await mediator.Send(new GetChartVerdictQuery(chart.Id, MixEnum.Phoenix), cancellationToken);
                await mediator.Send(new GetChartStepAnalysisQuery(chart.Id), cancellationToken);
                _logger.LogInformation("Chart page caches warmed.");
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Chart page cache warm-up failed; the first chart page will warm on demand.");
            }
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
