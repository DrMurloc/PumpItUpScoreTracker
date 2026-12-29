using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using ScoreTracker.Domain.Models;
using ScoreTracker.Web.Accessors;
using ScoreTracker.Web.Services.UiNotifications;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class UiNotificationHubContextTests
{
    private const string Topic = "news";

    private readonly UiNotificationHub _hub = new();

    [Fact]
    public async Task AVisitorsPageThatHearsOfAPlayersChangeStaysAVisitors()
    {
        var visitor = await OpenAPageAsync(null);

        await PublishAsAsync(APlayer("PlayerOne"));

        Assert.True(visitor.HasHeard);
        Assert.Null(visitor.SeenAs);
        Assert.False(visitor.Accessor.IsLoggedIn);
    }

    [Fact]
    public async Task APlayersPageThatHearsOfAnotherPlayersChangeStaysTheirs()
    {
        var watcher = APlayer("PlayerTwo");
        var page = await OpenAPageAsync(watcher);

        await PublishAsAsync(APlayer("PlayerOne"));

        Assert.True(page.HasHeard);
        Assert.Equal(watcher.Id, page.SeenAs);
    }

    private Task<Page> OpenAPageAsync(User? viewer)
    {
        return OnItsOwnConnectionAsync(viewer, http =>
        {
            var page = new Page(new HttpContextUserAccessor(http, new AmbientUserContext()));
            _hub.Subscribe<string>(Topic, async _ =>
            {
                await Task.Yield();
                page.HasHeard = true;
                page.SeenAs = page.Accessor.IsLoggedIn ? page.Accessor.User.Id : null;
            });
            return Task.FromResult(page);
        });
    }

    private Task PublishAsAsync(User player)
    {
        return OnItsOwnConnectionAsync(player, async _ =>
        {
            await _hub.PublishAsync(Topic, "a change");
            return true;
        });
    }

    private static Task<T> OnItsOwnConnectionAsync<T>(User? viewer, Func<IHttpContextAccessor, Task<T>> act)
    {
        using (ExecutionContext.SuppressFlow())
        {
            return Task.Run(() =>
            {
                var context = new DefaultHttpContext();
                if (viewer != null) context.User = viewer.GetClaimsPrincipal();
                return act(new HttpContextAccessor { HttpContext = context });
            });
        }
    }

    private static User APlayer(string name)
    {
        return new User(Guid.NewGuid(), name, true, null, new Uri("https://example.invalid/avatar.png"), null);
    }

    private sealed class Page
    {
        public Page(HttpContextUserAccessor accessor)
        {
            Accessor = accessor;
        }

        public HttpContextUserAccessor Accessor { get; }
        public bool HasHeard { get; set; }
        public Guid? SeenAs { get; set; }
    }
}
