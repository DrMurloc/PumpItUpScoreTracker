using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Moq;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Web.Pages.Admin.Parts;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.UiNotifications;
using Xunit;

namespace ScoreTracker.Tests.Components.Admin;

public sealed class ShellNewsTests : ComponentTestBase
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 15, 0, 0, TimeSpan.Zero);
    private static readonly string[] Places = ["[data-panel=trouble]", "[data-panel=admin-line]", "[data-panel=panel] [data-panel=admin]", "[data-panel=sheet] [data-panel=admin]"];

    private readonly UiNotificationHub _hub = new();
    private readonly AdminNews _news;
    private readonly List<(string Place, string Drawn)> _put = [];

    public ShellNewsTests()
    {
        var clock = new Mock<IDateTimeOffsetAccessor>();
        clock.SetupGet(c => c.Now).Returns(Now);
        _news = new AdminNews(clock.Object);
        var browser = new Mock<IJSRuntime>();
        browser.Setup(b => b.InvokeAsync<IJSObjectReference>("document.querySelector", It.IsAny<object?[]?>())).Returns((string _, object?[] args) =>
        {
            var element = new Mock<IJSObjectReference>();
            element.Setup(e => e.SetValueAsync("outerHTML", It.IsAny<string>())).Callback((string _, string drawn) => _put.Add(((string)args[0]!, drawn))).Returns(ValueTask.CompletedTask);
            return ValueTask.FromResult(element.Object);
        });
        Services.AddSingleton<IUiNotificationHub>(_hub);
        Services.AddSingleton(_news);
        Services.AddSingleton(browser.Object);
    }

    private static RunRecord Run(RunOutcome outcome, DateTimeOffset endedAt) => new(Guid.NewGuid(), "rollup-season-stats", RunKind.Job, endedAt.AddMinutes(-1), endedAt, outcome, 1, TimeSpan.FromMinutes(1), [], 0, 0);

    private string Shown(string place) => _put.Last(each => each.Place == place).Drawn;

    [Fact]
    [Trait("Verifies", "NAV-030")]
    public async Task OnceAnAdminPageHasReadTheAvatarItsMenuAndBothAdminGroupsSayWhatItSays()
    {
        RenderComponent<ShellNews>();
        Assert.Empty(_put);
        _news.Hear(Run(RunOutcome.Crashed, Now.AddHours(-1)));
        _news.Know(AdminParts.Players, 2);

        await _hub.PublishAsync(UiTopics.AdminNews, new AdminNewsChanged());

        Assert.Equal(Places, _put.Select(each => each.Place));
        Assert.Contains("data-red", Shown(Places[0]));
        Assert.DoesNotContain("hidden", Shown(Places[0]));
        Assert.Contains("<small>Season ratings crashed</small>", Shown(Places[1]));
        Assert.All(Places.Skip(2), menu => Assert.Equal((1, 1), (Shown(menu).Split("data-trouble=\"red\"").Length - 1, Shown(menu).Split("aria-label=\"2 waiting\"").Length - 1)));

        await _hub.PublishAsync(UiTopics.AdminNews, new AdminNewsChanged());
        Assert.Equal(4, _put.Count);
    }

    [Fact]
    [Trait("Verifies", "NAV-030")]
    public async Task ACrashAndItsEndChangeThemOnAnyAdminPageThatIsOpen()
    {
        RenderComponent<ShellNews>();

        _news.Hear(Run(RunOutcome.Crashed, Now.AddMinutes(-1)));
        await _hub.PublishAsync(UiTopics.Runs, Run(RunOutcome.Crashed, Now.AddMinutes(-1)));
        Assert.Contains("data-red", Shown(Places[0]));

        _news.Hear(Run(RunOutcome.Finished, Now));
        await _hub.PublishAsync(UiTopics.Runs, Run(RunOutcome.Finished, Now));
        Assert.Contains("hidden", Shown(Places[0]));
        Assert.DoesNotContain("<small>", Shown(Places[1]));
    }
}
