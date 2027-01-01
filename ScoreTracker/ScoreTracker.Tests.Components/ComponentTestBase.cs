using Bunit;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using MudBlazor;
using MudBlazor.Services;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Contracts;
using ScoreTracker.Web.Services.Theming;

namespace ScoreTracker.Tests.Components;

public abstract class ComponentTestBase : TestContext
{
    private static readonly string[] OwnWords = ["Library: ", "Graph: ", "Table: ", "Score form: ", "Folder: ", "Community Tools: ", "Sessions: ", "Randomizer: ", "LevelMap: ", "PQL: ", "Chart Details: ", "Charts: "];

    private static readonly IReadOnlyDictionary<string, string> OneWordForTwo = new Dictionary<string, string>
    {
        ["Delivered, over a column of numbers"] = "Delivered", ["None yet, beside “Key”"] = "None yet", ["None yet, beside “Invite links”"] = "None yet", ["only on {0} (small)"] = "only on {0}",
        ["Song artist (capital)"] = "Song artist", ["any mix (small)"] = "any mix", ["since {0} (small)"] = "since {0}"
    };

    protected Mock<ICurrentUserAccessor> CurrentUser { get; } = new();

    protected Mock<IMediator> Mediator { get; } = new();

    protected Mock<IUiSettingsAccessor> UiSettings { get; } = new();

    protected Mock<IHardmodeChartReader> HardmodeReader { get; } = new();

    protected FakeFeatureToggles Toggles { get; } = new();

    protected static User Owner { get; } = new(Guid.Parse("E38954C4-B1B1-418A-93F6-C4B25C98B713"),
        ScoreTracker.SharedKernel.ValueTypes.Name.From("Owner"), true, null, new Uri("https://example.com/owner.png"), null);

    protected ComponentTestBase()
    {
        Services.AddSingleton(CurrentUser.Object);
        Services.AddSingleton<IFeatureToggleReader>(Toggles);
        Services.AddScoped<FeatureGate>();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddMudServices(o => o.PopoverOptions.CheckForPopoverProvider = false);

        Mediator.Setup(m => m.Send(It.IsAny<GetChartScoringLevelsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double>());
        Services.AddSingleton(Mediator.Object);
        Services.AddScoped<ChartScoringLevels>();

        HardmodeReader.Setup(h => h.GetQualifyingCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<HardmodeChartEntry>());
        HardmodeReader.Setup(h => h.GetMostHeldCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<HardmodeChartEntry>());
        Services.AddSingleton(HardmodeReader.Object);
        Services.AddScoped<DifficultyGlow>();
        Services.AddCascadingValue<ScoreTracker.Components.IBubbleGlows>(services => services.GetRequiredService<DifficultyGlow>());

        Services.AddSingleton(Mock.Of<IDateTimeOffsetAccessor>(c =>
            c.Now == new DateTimeOffset(2026, 7, 13, 0, 0, 0, TimeSpan.Zero)));

        Services.AddSingleton(UiSettings.Object);
        Services.AddScoped<ScoreColorPreferences>();

        var localizer = new Mock<IStringLocalizer<App>>();
        localizer.Setup(l => l[It.IsAny<string>()])
            .Returns((string key) => new LocalizedString(key, InEnglish(key)));
        localizer.Setup(l => l[It.IsAny<string>(), It.IsAny<object[]>()])
            .Returns((string key, object[] args) => new LocalizedString(key, string.Format(InEnglish(key), args)));
        Services.AddSingleton(localizer.Object);
        Services.AddSingleton<IStringLocalizer>(localizer.Object);
        Services.AddScoped<Toasts>();
    }

    private static string InEnglish(string key)
    {
        var words = OwnWords.FirstOrDefault(name => key.StartsWith(name, StringComparison.Ordinal)) is { } name ? key[name.Length..] : key;
        return OneWordForTwo.GetValueOrDefault(words, words);
    }
}
