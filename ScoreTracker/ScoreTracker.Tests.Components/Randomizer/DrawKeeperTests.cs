using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Commands;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Randomizer;
using Xunit;

namespace ScoreTracker.Tests.Components.Randomizer;

public sealed class DrawKeeperTests
{
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly List<TaskCompletionSource<DrawDto>> _saves = [];
    private readonly List<KeepDrawCommand> _asked = [];
    private readonly List<MarkCardsCommand> _marked = [];
    private readonly User _player = new(Guid.NewGuid(), Name.From("PlayerOne"), true, null, new Uri("https://example.com/one.png"), null);
    private readonly DrawKeeper _keeper;
    private bool _cardIsThere = true;

    private static DrawDto Kept { get; } = new(Guid.NewGuid(), Guid.NewGuid(), MixEnum.Phoenix2, null, []);

    private static KeptAs As { get; } = new(Kept.Id, Kept.Slug);

    public DrawKeeperTests()
    {
        var services = new ServiceCollection().AddScoped(_ => _mediator.Object).AddScoped(_ => _currentUser.Object).BuildServiceProvider();
        _keeper = new DrawKeeper(services.GetRequiredService<IServiceScopeFactory>(), NullLogger<DrawKeeper>.Instance);
        _mediator.Setup(m => m.Send(It.IsAny<KeepDrawCommand>(), It.IsAny<CancellationToken>())).Returns((IRequest<DrawDto> asked, CancellationToken _) =>
        {
            lock (_saves)
            {
                _asked.Add((KeepDrawCommand)asked);
                _saves.Add(new TaskCompletionSource<DrawDto>(TaskCreationOptions.RunContinuationsAsynchronously));
                return _saves[^1].Task;
            }
        });
        _mediator.Setup(m => m.Send(It.IsAny<MarkCardsCommand>(), It.IsAny<CancellationToken>())).Returns((IRequest<bool> asked, CancellationToken _) =>
        {
            _marked.Add((MarkCardsCommand)asked);
            return Task.FromResult(_cardIsThere);
        });
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    public async Task ASlowSaveNeverPutsAnOlderDrawOverANewerOne()
    {
        var (first, second, third) = (ADraw(1), ADraw(2), ADraw(3));

        var kept = _keeper.KeepAsync(_player, first, Guid.NewGuid());
        await SavesAsync(1);
        _ = _keeper.KeepAsync(_player, second, Guid.NewGuid());
        _ = _keeper.KeepAsync(_player, third, Guid.NewGuid());
        var opensAgain = _keeper.SettledAsync(_player.Id);
        Assert.False(opensAgain.IsCompleted);
        _saves[0].SetResult(Kept);
        await SavesAsync(2);
        Assert.False(opensAgain.IsCompleted);
        _saves[1].SetResult(Kept);

        await opensAgain;
        Assert.Equal(As, await kept);
        Assert.Equal([first.Draw, third.Draw], _asked.Select(save => save.Draw));
        Assert.Equal(("Finals", "PlayerOne vs PlayerTwo"), (_asked[1].Name, _asked[1].WhosPlaying));
        _currentUser.Verify(user => user.SetScopedUser(_player), Times.Exactly(2));
        Assert.True(_keeper.SettledAsync(_player.Id).IsCompleted);
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    public async Task ASaveThatFailsSaysSoAndTheNextOneIsKept()
    {
        var fails = _keeper.KeepAsync(_player, ADraw(1), Guid.NewGuid());
        await SavesAsync(1);
        _saves[0].SetException(new InvalidOperationException());
        Assert.Null(await fails);

        var kept = _keeper.KeepAsync(_player, ADraw(2), Guid.NewGuid());
        await SavesAsync(2);
        _saves[1].SetResult(Kept);
        Assert.Equal(As, await kept);
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    public async Task OnePlayersSaveDoesNotWaitForAnothers()
    {
        _ = _keeper.KeepAsync(_player, ADraw(1), Guid.NewGuid());
        await SavesAsync(1);

        _ = _keeper.KeepAsync(_player with { Id = Guid.NewGuid() }, ADraw(2), Guid.NewGuid());

        await SavesAsync(2);
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    [Trait("Verifies", "RAND-006")]
    public async Task MarksWaitForTheDrawTheyBelongToAndGoTogether()
    {
        var (one, other) = (Guid.NewGuid(), Guid.NewGuid());
        _ = _keeper.KeepAsync(_player, ADraw(1), Guid.NewGuid());
        await SavesAsync(1);
        _ = _keeper.MarkAsync(_player, As, Marks((one, DrawCardState.Protected)));
        _ = _keeper.MarkAsync(_player, As, Marks((other, DrawCardState.Vetoed)));
        var kept = _keeper.MarkAsync(_player, As, Marks((one, DrawCardState.None)));
        Assert.Empty(_marked);

        _saves[0].SetResult(Kept);

        Assert.Equal(As, await kept);
        var marks = Assert.Single(_marked);
        Assert.Equal(Kept.Id, marks.DrawId);
        Assert.Equal([(one, DrawCardState.None), (other, DrawCardState.Vetoed)], marks.Marks.Select(mark => (mark.Key, mark.Value)));
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    public async Task ADrawThatIsKeptWithItsMarksNeedsNoneOfTheOnesThatWaited()
    {
        _ = _keeper.KeepAsync(_player, ADraw(1), Guid.NewGuid());
        await SavesAsync(1);
        _ = _keeper.MarkAsync(_player, As, Marks((Guid.NewGuid(), DrawCardState.Protected)));
        var kept = _keeper.KeepAsync(_player, ADraw(2), Guid.NewGuid());

        _saves[0].SetResult(Kept);
        await SavesAsync(2);
        _saves[1].SetResult(Kept);

        await kept;
        Assert.Empty(_marked);
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    public async Task AMarkOnADrawThatWasNotKeptIsNotKeptEither()
    {
        _ = _keeper.KeepAsync(_player, ADraw(1), Guid.NewGuid());
        await SavesAsync(1);
        var marks = _keeper.MarkAsync(_player, As, Marks((Guid.NewGuid(), DrawCardState.Protected)));

        _saves[0].SetException(new InvalidOperationException());

        Assert.Null(await marks);
        Assert.Single(_marked);
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    public async Task AMarkOnACardThatIsGoneIsNotKeptAndTheWholeDrawIsWhatHelps()
    {
        _cardIsThere = false;

        Assert.Null(await _keeper.MarkAsync(_player, As, Marks((Guid.NewGuid(), DrawCardState.Vetoed))));

        var kept = _keeper.KeepAsync(_player, ADraw(1), Guid.NewGuid());
        await SavesAsync(1);
        _saves[0].SetResult(Kept);
        Assert.Equal(As, await kept);
    }

    private static Dictionary<Guid, DrawCardState> Marks(params (Guid Card, DrawCardState State)[] marks) => marks.ToDictionary(mark => mark.Card, mark => mark.State);

    private static KeptDraw ADraw(int cards) => new(new OpenDraw(MixEnum.Phoenix2, DrawPlan.From([DrawBucket.From(1, cards, "level = S20")]), []), "Finals", "PlayerOne vs PlayerTwo");

    private async Task SavesAsync(int many)
    {
        while (true)
        {
            lock (_saves)
                if (_saves.Count == many) return;
            await Task.Delay(5).WaitAsync(TimeSpan.FromSeconds(20));
        }
    }
}
