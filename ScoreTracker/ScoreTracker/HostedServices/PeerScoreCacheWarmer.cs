using MediatR;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.HostedServices
{
    public sealed class PeerScoreCacheWarmer : IHostedService
    {
        private const MixEnum Warmed = MixEnum.Phoenix2;

        private readonly ILogger<PeerScoreCacheWarmer> _logger;
        private readonly IServiceProvider _services;

        public PeerScoreCacheWarmer(IServiceProvider services, ILogger<PeerScoreCacheWarmer> logger)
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
                await mediator.Send(new WarmPeerScoresCommand(Warmed), cancellationToken);
                await mediator.Send(new WarmBoardScoresCommand(Warmed), cancellationToken);
                _logger.LogInformation("Peer score caches warmed.");
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Peer score warm-up failed; the stores will fill on demand.");
            }
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
