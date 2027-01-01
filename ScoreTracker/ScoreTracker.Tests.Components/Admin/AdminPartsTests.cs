using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.AspNetCore.Components;
using Moq;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web;
using ScoreTracker.Web.HostedServices;
using ScoreTracker.Web.Pages.Admin.Parts;
using Xunit;

namespace ScoreTracker.Tests.Components.Admin;

public sealed partial class AdminPartsTests
{
    private static readonly IReadOnlyDictionary<string, (string Method, string Cron)> Scheduled = TheJobsOfTheSite();

    public static TheoryData<string> Jobs => [.. AdminParts.All.SelectMany(part => part.Jobs).Select(job => job.Id)];

    [GeneratedRegex("""\("(?<id>[a-z0-9-]+)",\s*r => r\.(?<method>\w+)\(\),\s*"(?<cron>[^"]+)"\)""")]
    private static partial Regex AJob();

    private static IReadOnlyDictionary<string, (string, string)> TheJobsOfTheSite([CallerFilePath] string here = "")
    {
        var host = File.ReadAllText(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "ScoreTracker", "Program.cs"));
        return AJob().Matches(host).ToDictionary(job => job.Groups["id"].Value, job => (job.Groups["method"].Value, job.Groups["cron"].Value));
    }

    private static async Task<IReadOnlyList<object>> WhatItPublishes(Func<RecurringJobRunner, Task> job)
    {
        var (bus, published) = (new Mock<IBus>(), new List<object>());
        bus.Setup(b => b.Publish(It.IsAny<It.IsAnyType>(), It.IsAny<CancellationToken>()))
            .Callback(new InvocationAction(call => published.Add(call.Arguments[0]))).Returns(Task.CompletedTask);
        await job(new RecurringJobRunner(bus.Object));
        return published;
    }

    [Fact]
    [Trait("Verifies", "ADMIN-002")]
    [Trait("Verifies", "ADMIN-003")]
    public void EveryJobIsInExactlyOnePartWithItsOwnSchedule()
    {
        var inParts = AdminParts.All.SelectMany(part => part.Jobs).Select(job => (job.Id, job.Cron)).Order().ToArray();

        Assert.True(Scheduled.Count >= 29, $"Only {Scheduled.Count} jobs read out of Program.cs.");
        Assert.Equal(Scheduled.Select(job => (job.Key, job.Value.Cron)).Order(), inParts);
    }

    [Theory]
    [MemberData(nameof(Jobs))]
    [Trait("Verifies", "ADMIN-017")]
    public async Task RunNowDoesWhatTheScheduledRunDoes(string id)
    {
        var job = AdminParts.All.SelectMany(part => part.Jobs).Single(each => each.Id == id);
        var scheduled = typeof(RecurringJobRunner).GetMethod(Scheduled[id].Method)!;

        var published = await WhatItPublishes(runner => new RunJobNowHandler(runner).Handle(new RunJobNowCommand(job.Id), CancellationToken.None));

        Assert.NotEmpty(published);
        Assert.Equal(await WhatItPublishes(runner => (Task)scheduled.Invoke(runner, null)!), published);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-003")]
    public void EveryAdminPageAndTheJobDashboardAreInExactlyOnePart()
    {
        var pages = typeof(App).Assembly.GetTypes().SelectMany(type => type.GetCustomAttributes<RouteAttribute>(false)).Select(route => route.Template)
            .Where(route => route.StartsWith("/Admin/", StringComparison.OrdinalIgnoreCase) && !route.Contains('{') && route != AdminParts.TheDatabase);

        Assert.Equal(pages.Append("/hangfire").Order(), AdminParts.All.SelectMany(part => part.Pages).Select(page => page.Href).Order());
    }

    [Fact]
    [Trait("Verifies", "ADMIN-002")]
    public void ThePartsStandInThreeColumnsWithTheSiteUnderThem()
    {
        Assert.Equal(
        [
            ("What comes in", "Imports, Official boards, Charts"), ("What’s made of it", "Ratings, Tier lists, Events"), ("Who gets it", "Tools, Discord, Players")
        ], AdminParts.Columns.Select(column => (column.Name, string.Join(", ", column.Parts.Select(part => part.Name)))));
        Assert.Equal(("The site", "/Admin/Site"), (AdminParts.All[^1].Name, AdminParts.All[^1].Href));
        Assert.Equal(10, AdminParts.All.Count);
    }

    [Theory]
    [InlineData("/Admin", true)]
    [InlineData("/Admin/", true)]
    [InlineData("/admin/ratings", true)]
    [InlineData("/Admin/Toggles", true)]
    [InlineData("/Admin/Ratings/rollup-season-stats", true)]
    [InlineData("/admin/site/database", true)]
    [InlineData("/Admin/Ratings/database", false)]
    [InlineData("/Admin/Nothing", false)]
    [InlineData("/Admin/Charts/rollup-season-stats", false)]
    [InlineData("/Admin/Ratings/nothing", false)]
    [InlineData("/Admin/Ratings/rollup-season-stats/more", false)]
    [Trait("Verifies", "ADMIN-002")]
    public void AnAddressIsAPageWhenItNamesAPartAJobOfItOrAPageBehind(string address, bool isAPage)
    {
        Assert.Equal(isAPage, AdminParts.IsAPage(address));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-009")]
    public void WhatCannotBeUndonePostsOrCostsMoneyAsksFirst()
    {
        string[] asking =
        [
            "flush-overdue-score-batches", "update-weekly-charts", "rotate-daily-step", "start-phoenix2-leaderboard-import", "retry-webhook-deliveries", "roll-season", "process-account-purges", "reset-deep-scans",
            "submit-translation-batches", "collect-translation-batches"
        ];
        var buttons = AdminParts.All.SelectMany(part => part.OneLastPress.Concat(part.Buttons)).Where(button => button.Sends != null).ToArray();

        Assert.Equal(asking.Order(), AdminParts.All.SelectMany(part => part.Jobs).Where(job => job.Asks != null).Select(job => job.Id).Order());
        Assert.Equal(["cycle-keys", "official-highlights", "season-backfill"], buttons.Where(button => button.Asks != null).Select(button => button.Id).Order());
        Assert.All(buttons.Select(button => (button.Id, button.Asks, button.Facts)).Concat(AdminParts.All.SelectMany(part => part.Jobs).Select(job => (job.Id, job.Asks, Facts: job.Facts ?? new WorkFacts()))),
            each => Assert.True(each.Asks != null == (each.Facts.Undo != null || each.Facts.Posts != null || each.Facts.CostsMoney), each.Id));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-012")]
    public void RePricingHasEveryMixWithPumbilityAndPhoenix2First()
    {
        var mixes = AdminParts.Ratings.Buttons.Single(button => button.Id == "reprice").Mixes;

        Assert.Equal(MixEnum.Phoenix2, mixes[0]);
        Assert.Equal(Enum.GetValues<MixEnum>().Where(mix => mix.HasPumbility()).Order(), mixes.Order());
    }

    [Fact]
    [Trait("Verifies", "ADMIN-006")]
    public void WhatHangsOnWhatNamesOnlyPartsAndServersThatAreThere()
    {
        var known = AdminParts.All.Select(part => part.Id).Concat(WhatHangs.Servers.Select(server => server.Id)).ToHashSet();

        Assert.Equal(17, WhatHangs.All.Count);
        Assert.All(WhatHangs.All, each => Assert.True(known.Contains(each.From) && known.Contains(each.To), $"{each.From} > {each.To}"));
    }
}
