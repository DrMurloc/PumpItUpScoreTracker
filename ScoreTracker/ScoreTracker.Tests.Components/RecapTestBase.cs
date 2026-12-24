using System.Globalization;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web;
using ScoreTracker.Web.Components.Recaps;
using ScoreTracker.Web.Components.Recaps.Year2026;

namespace ScoreTracker.Tests.Components;

public abstract class RecapTestBase : ComponentTestBase
{
    protected static readonly Guid PlayerOne = Guid.Parse("11111111-1111-1111-1111-111111111111");
    protected static readonly Chart LogIn = ChartOf("Log In", ChartType.Single, 20);

    private readonly CultureInfo _language = CultureInfo.CurrentUICulture;
    private readonly CultureInfo _numbers = CultureInfo.CurrentCulture;

    protected RecapTestBase()
    {
        Services.AddSingleton<IStringLocalizer<App>>(new StringLocalizer<App>(new ResourceManagerStringLocalizerFactory(
            Options.Create(new LocalizationOptions { ResourcesPath = "Resources" }), NullLoggerFactory.Instance)));
        In("en-US");
    }

    protected static void In(string language)
    {
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(language);
    }

    protected static Chart ChartOf(string song, ChartType type, int level, string? picture = null)
    {
        return new Chart(Guid.NewGuid(), MixEnum.Phoenix2, new Song(song, SongType.Arcade,
            new Uri(picture ?? $"https://piuimages.arroweclip.se/songs/{level}.png", UriKind.RelativeOrAbsolute),
            TimeSpan.FromMinutes(2), "Artist", null), type, DifficultyLevel.From(level), MixEnum.Phoenix2, null, null);
    }

    protected static OpenedRecap Opened(RecapDeck deck, string name = "PLAYERONE", string? picture = null,
        params Chart[] charts)
    {
        var player = new RecapPerson(PlayerOne, name, picture == null ? null : new Uri(picture));
        return new OpenedRecap(RecapEditions.Year2026,
            new SeenRecap(PlayerOne, false, new Dictionary<Guid, RecapPerson> { [PlayerOne] = player }, deck), deck, charts);
    }

    protected static RecapDeck DeckOf(CoverSlide? cover = null, GoodbyeSlide? goodbye = null)
    {
        return new RecapDeck(Array.Empty<PlainFacts>()) { Cover = cover, Goodbye = goodbye };
    }

    protected IRenderedComponent<Deck> Draw(OpenedRecap recap)
    {
        return RenderComponent<Deck>(p => p.Add(d => d.Recap, recap));
    }

    protected override void Dispose(bool disposing)
    {
        CultureInfo.CurrentUICulture = _language;
        CultureInfo.CurrentCulture = _numbers;
        base.Dispose(disposing);
    }
}
