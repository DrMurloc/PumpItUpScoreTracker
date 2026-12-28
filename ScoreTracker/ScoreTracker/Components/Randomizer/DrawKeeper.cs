using MediatR;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Commands;

namespace ScoreTracker.Web.Components.Randomizer;

public sealed class DrawKeeper(IServiceScopeFactory scopes, ILogger<DrawKeeper> log)
{
    private readonly Dictionary<Guid, Keeping> _players = [];

    public Task<Guid?> KeepAsync(User player, KeptDraw draw, Guid slug)
    {
        return TakeAsync(player, keeping =>
        {
            keeping.Latest = (draw, slug);
            keeping.Marks.Clear();
        });
    }

    public Task<Guid?> MarkAsync(User player, Guid drawId, IReadOnlyDictionary<Guid, DrawCardState> marks)
    {
        return TakeAsync(player, keeping =>
        {
            keeping.DrawId = drawId;
            foreach (var (card, state) in marks) keeping.Marks[card] = state;
        });
    }

    public Task SettledAsync(Guid player)
    {
        lock (_players)
        {
            return _players.TryGetValue(player, out var keeping) ? keeping.Works : Task.CompletedTask;
        }
    }

    private Task<Guid?> TakeAsync(User player, Action<Keeping> take)
    {
        lock (_players)
        {
            if (_players.TryGetValue(player.Id, out var keeping))
            {
                take(keeping);
                return keeping.Works;
            }

            _players[player.Id] = keeping = new Keeping();
            take(keeping);
            return keeping.Works = Task.Run(() => KeepTheLatestAsync(player, keeping));
        }
    }

    private async Task<Guid?> KeepTheLatestAsync(User player, Keeping keeping)
    {
        var isKept = true;
        while (true)
        {
            isKept = await KeepAsync(player, keeping, isKept);
            lock (_players)
            {
                if (keeping.IsWaiting) continue;
                _players.Remove(player.Id);
                return isKept ? keeping.DrawId : null;
            }
        }
    }

    private async Task<bool> KeepAsync(User player, Keeping keeping, bool isKept)
    {
        (KeptDraw Kept, Guid Slug)? latest;
        Dictionary<Guid, DrawCardState> marks;
        lock (_players)
        {
            (latest, marks) = (keeping.Latest, keeping.Marks);
            keeping.Latest = null;
            if (latest == null) keeping.Marks = [];
        }

        try
        {
            await using var scope = scopes.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<ICurrentUserAccessor>().SetScopedUser(player);
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            if (latest is not var ((draw, name, whosPlaying), slug))
            {
                await mediator.Send(new MarkCardsCommand(keeping.DrawId!.Value, marks));
                return isKept;
            }

            keeping.DrawId = (await mediator.Send(new KeepDrawCommand(draw, name, whosPlaying, slug))).Id;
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
        public (KeptDraw Draw, Guid Slug)? Latest { get; set; }

        public Dictionary<Guid, DrawCardState> Marks { get; set; } = [];

        public Guid? DrawId { get; set; }

        public bool IsWaiting => Latest != null || Marks.Count > 0;

        public Task<Guid?> Works { get; set; } = Task.FromResult<Guid?>(null);
    }
}
