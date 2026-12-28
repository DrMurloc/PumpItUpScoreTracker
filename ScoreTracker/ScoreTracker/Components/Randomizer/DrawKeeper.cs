using MediatR;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Commands;

namespace ScoreTracker.Web.Components.Randomizer;

public sealed class DrawKeeper(IServiceScopeFactory scopes, ILogger<DrawKeeper> log)
{
    private readonly Dictionary<Guid, Keeping> _players = [];

    public Task<bool> KeepAsync(User player, OpenDraw draw, Guid slug)
    {
        lock (_players)
        {
            if (_players.TryGetValue(player.Id, out var keeping))
            {
                keeping.Latest = (draw, slug);
                return keeping.Works;
            }

            _players[player.Id] = keeping = new Keeping { Latest = (draw, slug) };
            return keeping.Works = Task.Run(() => KeepTheLatestAsync(player, keeping));
        }
    }

    public Task SettledAsync(Guid player)
    {
        lock (_players)
        {
            return _players.TryGetValue(player, out var keeping) ? keeping.Works : Task.CompletedTask;
        }
    }

    private async Task<bool> KeepTheLatestAsync(User player, Keeping keeping)
    {
        while (true)
        {
            var isKept = await KeepAsync(player, keeping);
            lock (_players)
            {
                if (keeping.Latest != null) continue;
                _players.Remove(player.Id);
                return isKept;
            }
        }
    }

    private async Task<bool> KeepAsync(User player, Keeping keeping)
    {
        (OpenDraw Draw, Guid Slug) next;
        lock (_players)
        {
            next = keeping.Latest!.Value;
            keeping.Latest = null;
        }

        try
        {
            await using var scope = scopes.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<ICurrentUserAccessor>().SetScopedUser(player);
            await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new KeepDrawCommand(next.Draw, SlugOfAFirstOne: next.Slug));
            return true;
        }
        catch (Exception problem)
        {
            log.LogError(problem, "A player's draw wasn't kept");
            return false;
        }
    }

    private sealed class Keeping
    {
        public (OpenDraw Draw, Guid Slug)? Latest { get; set; }

        public Task<bool> Works { get; set; } = Task.FromResult(true);
    }
}
