using Bunit;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Recaps;
using ScoreTracker.Web.Components.Recaps.Year2026;

namespace ScoreTracker.Tests.Components;

public abstract class RecapTestBase : LanguageTestBase
{
    protected static readonly Guid PlayerOne = Guid.Parse("11111111-1111-1111-1111-111111111111");
    protected static readonly Chart LogIn = ChartOf("Log In", ChartType.Single, 20);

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
}
