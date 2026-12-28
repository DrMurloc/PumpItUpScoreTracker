using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts.Events;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.SessionsPage;
using ScoreTracker.Web.Services.Contracts;
using ScoreTracker.Web.Services.UiNotifications;
using static ScoreTracker.Tests.Components.SkylineNights;

namespace ScoreTracker.Tests.Components;

public abstract class SessionsOptionsTestBase : SessionsImportTestBase
{
    protected const string TwoCards = """{"Phoenix2":[{"GameTag":"FIVEMAIN","Id":"1","IsActive":true},{"GameTag":"FIVEALT","Id":"2","IsActive":false}]}""";

    protected SessionsOptionsTestBase()
    {
        Services.AddSingleton(Extractor.Object);
        Answer<GetDeepScansRemainingQuery, int>(_ => DeepScansLeft);
        Answer<GetImportHistoryQuery, IReadOnlyList<ImportAttemptRecord>>(_ => Runs);
        Answer<GetUsersByGameTagQuery, IEnumerable<User>>(asked => Twins.Where(twin => twin.Tag == asked.GameTag).Select(twin => twin.Account));
        Answer<StartImportCheckCommand, ImportCheckStartResult>(_ => new ImportCheckStartResult(CheckAnswers, DeepScansLeft, TimeSpan.FromSeconds(200)));
    }

    protected Mock<IPhoenixScoreFileExtractor> Extractor { get; } = new();

    protected int DeepScansLeft { get; set; } = 1;

    protected List<ImportAttemptRecord> Runs { get; } = [];

    protected List<(string Tag, User Account)> Twins { get; } = [];

    protected ImportCheckStartOutcome CheckAnswers { get; set; } = ImportCheckStartOutcome.Started;

    protected static ImportAttemptRecord Run(ImportKind kind, MixEnum mix, DateTimeOffset started, ImportOutcome? outcome, TimeSpan? took = null, int? scores = null) =>
        new(Guid.NewGuid(), mix, kind, started, outcome == null ? null : started + (took ?? TimeSpan.FromMinutes(1)), outcome, null, scores);

    protected async Task<IRenderedComponent<LiveSessions>> WithTheOptionsAsync()
    {
        var page = Live();
        await OpenTheOptionsAsync(page);
        return page;
    }

    protected static async Task OpenTheOptionsAsync(IRenderedFragment page)
    {
        await PressAsync(page, "[data-sn-options]");
        page.WaitForAssertion(() => Xunit.Assert.Single(page.FindAll(".sn-options")));
    }

    protected static bool AreTheOptionsOpen(IRenderedFragment page) => page.FindComponent<ImportOptions>().Instance.IsOpen;

    protected static string[] Parts(IRenderedFragment page) => page.FindAll(".sn-options :is(h3, .name > *, .password > b, summary .words > span:first-child)").Select(part => part.TextContent.Trim()).ToArray();

    protected static AngleSharp.Dom.IElement ButtonThatSays(IRenderedFragment page, string words) => page.FindAll(".sn-options button").First(button => button.TextContent.Trim() == words);

    protected static Task PressAsync(IRenderedFragment page, string where, string words) => page.FindAll($"{where} button").First(button => button.TextContent.Trim() == words).ClickAsync(new MouseEventArgs());

    protected Task HearTheCheckEndAsync(int added, int counted, MixEnum mix = MixEnum.Phoenix2) => Hub.PublishAsync(UiTopics.User(Reno), new ImportCheckCompletedEvent(Reno, mix, added, counted));

    protected static Task CloseAsync(IRenderedFragment page, string what) => page.Find($"dialog:has({what})").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Open = false });

    protected static Task ToldThatItIsOpenAsync(IRenderedFragment page, string what) => page.Find($"dialog:has({what})").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Open = true });
}
