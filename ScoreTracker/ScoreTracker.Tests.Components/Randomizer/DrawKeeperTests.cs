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
    private readonly User _player = new(Guid.NewGuid(), Name.From("PlayerOne"), true, null, new Uri("https://example.com/one.png"), null);
    private readonly DrawKeeper _keeper;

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
        _saves[0].SetResult(null!);
        await SavesAsync(2);
        Assert.False(opensAgain.IsCompleted);
        _saves[1].SetResult(null!);

        await opensAgain;
        Assert.True(await kept);
        Assert.Equal([first, third], _asked.Select(save => save.Draw));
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
        Assert.False(await fails);

        var kept = _keeper.KeepAsync(_player, ADraw(2), Guid.NewGuid());
        await SavesAsync(2);
        _saves[1].SetResult(null!);
        Assert.True(await kept);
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

    private static OpenDraw ADraw(int cards) => new(MixEnum.Phoenix2, DrawPlan.From([DrawBucket.From(1, cards, "level = S20")]), []);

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
