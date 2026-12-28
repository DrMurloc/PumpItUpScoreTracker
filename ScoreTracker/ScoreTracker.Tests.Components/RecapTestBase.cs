using System.Globalization;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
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
using ScoreTracker.Web.Components.Recaps.Words;
using ScoreTracker.Web.Components.Recaps.Year2026;

namespace ScoreTracker.Tests.Components;

public abstract class RecapTestBase : ComponentTestBase
{
    protected static readonly Guid PlayerOne = Guid.Parse("11111111-1111-1111-1111-111111111111");
    protected static readonly Chart LogIn = ChartOf("Log In", ChartType.Single, 20);
    protected static readonly RecapPerson PlayerTwo = new(Guid.Parse("22222222-2222-2222-2222-222222222222"),
        "PLAYERTWO", new Uri("https://piuimages.arroweclip.se/avatars/two.png"));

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
        return Seen(new SeenRecap(PlayerOne, false, new Dictionary<Guid, RecapPerson> { [PlayerOne] = player }, deck), charts);
    }

    protected static OpenedRecap Seen(RecapDeck deck, bool isYours, params RecapPerson[] others)
    {
        return Seen(SeenBy(deck, isYours, others), LogIn);
    }

    protected static SeenRecap SeenBy(RecapDeck deck, bool isYours, params RecapPerson[] others)
    {
        return new SeenRecap(PlayerOne, isYours,
            others.Append(new RecapPerson(PlayerOne, "PLAYERONE", null)).ToDictionary(p => p.Id), deck);
    }

    protected static OpenedRecap Without(InPlaceOfARecap page, bool isFinal = false, bool isSeenBySomebodySignedIn = true)
    {
        return Seen(new SeenRecap(PlayerOne, page is not InPlaceOfARecap.SatThisOneOut,
            new Dictionary<Guid, RecapPerson> { [PlayerOne] = new(PlayerOne, "PLAYERONE", null) }, null)
        {
            InItsPlace = page, IsFinal = isFinal, IsSeenBySomebodySignedIn = isSeenBySomebodySignedIn
        }, ChartOn(MixEnum.Phoenix, "iRELLiA", ChartType.Single, 22) with { Id = LogIn.Id });
    }

    protected static OpenedRecap Seen(SeenRecap seen, params Chart[] charts)
    {
        return new OpenedRecap(RecapEditions.Year2026, seen, charts);
    }

    protected IRenderedComponent<PageBehind> AskFor(string address, SeenRecap seen, params Chart[] charts)
    {
        return RenderComponent<PageBehind>(p => p.Add(page => page.Recap, new OpenedRecap(RecapEditions.Year2026, seen, charts) { Behind = address }));
    }

    protected static Chart ChartOn(MixEnum mix, string song, ChartType type, int level)
    {
        return ChartOf(song, type, level) with { Mix = mix };
    }

    protected static RecapPerson[] PeopleNamed(params string[] names)
    {
        return names.Select(name => new RecapPerson(Guid.NewGuid(), name, null)).ToArray();
    }

    protected static Somebody[] Hidden(int players, PlayerType2026? type)
    {
        return Enumerable.Range(0, players).Select(_ => new Somebody(Guid.NewGuid(), type)).ToArray();
    }

    protected static RecapDeck DeckOf(CoverSlide? cover = null, GoodbyeSlide? goodbye = null)
    {
        return new RecapDeck(Array.Empty<PlainFacts>()) { Cover = cover, Goodbye = goodbye };
    }

    protected static RecapDeck Knowing(RecapDeck deck, params Guid[] closestFirst)
    {
        return deck with
        {
            KnownFrom = new Dictionary<Guid, IReadOnlyList<Guid>> { [Guid.NewGuid()] = closestFirst },
            SongsWith = closestFirst.Index().ToDictionary(person => person.Item, person => closestFirst.Length - person.Index)
        };
    }

    protected static YearSlide AYear(WhatHappened what, int players = 103, params Guid[] known)
    {
        return new YearSlide(what, Enum.GetValues<KindOfYear2026>().ToDictionary(kind => kind,
            kind => kind == what.Kind ? players : 50), known);
    }

    protected static TypeSlide AType(PlayerType2026 type, BadgeProof? proof = null, double aheadOf = .95,
        params Guid[] known)
    {
        return new TypeSlide(type, proof == null ? Array.Empty<Habit>() : new[] { new Habit(proof, aheadOf) },
            Enum.GetValues<PlayerType2026>().ToDictionary(one => one, one => one == type ? 12 : 14), known);
    }

    protected static IEnumerable<string> NamesIn(IElement page)
    {
        foreach (var face in page.QuerySelectorAll(".mate .face")) face.Remove();
        return page.QuerySelectorAll(".mate").Select(Words);
    }

    protected static IEnumerable<T> EveryRecord<T>() where T : class
    {
        return typeof(T).Assembly.GetTypes().Where(type => !type.IsAbstract && type.IsSubclassOf(typeof(T))).Select(type =>
        {
            var constructor = type.GetConstructors().Single(c => c.GetParameters().FirstOrDefault()?.ParameterType != type);
            return (T)constructor.Invoke(constructor.GetParameters().Select(p => SampleOf(p.ParameterType)).ToArray());
        });
    }

    private static object? SampleOf(Type type)
    {
        if (Nullable.GetUnderlyingType(type) is { } told) return SampleOf(told);

        if (type == typeof(Guid)) return LogIn.Id;

        if (type == typeof(string)) return "BanYa";

        if (type == typeof(double)) return .25;

        if (type == typeof(int)) return 7;

        if (type == typeof(DateOnly)) return new DateOnly(2026, 8, 1);

        if (type == typeof(PlaysSince)) return new PlaysSince(176, 7);

        if (type == typeof(IReadOnlyList<SetDay>)) return new[] { new SetDay(8, 11, DayOfWeek.Saturday) };

        if (type == typeof(IReadOnlyList<bool>)) return new[] { false, true };

        if (type == typeof(IReadOnlyList<DateOnly>)) return new[] { new DateOnly(2026, 7, 9), new DateOnly(2026, 8, 1) };

        return type.IsValueType ? Activator.CreateInstance(type) : Array.CreateInstance(type.GetGenericArguments()[0], 0);
    }

    protected static string Words(IElement element)
    {
        return string.Join(' ', RecapWords.WithoutMarks(element.TextContent).Replace('\u00a0', ' ')
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    protected static string PartByPart(IElement element)
    {
        return string.Join(' ', element.Children.Select(Words).Where(words => words.Length > 0));
    }

    protected static IElement Behind(IRenderedFragment deck, string sheet)
    {
        return ((IHtmlTemplateElement)deck.Find($"template[data-behind={sheet}]")).Content.QuerySelector("dialog")!;
    }

    protected static IElement OpenedAsTheScriptDoes(IRenderedFragment deck, string sheet)
    {
        var page = Behind(deck, sheet);
        foreach (var place in page.QuerySelectorAll("[data-copy]").ToArray())
        {
            var own = place.ChildNodes.ToArray();
            var parts = place.GetAttribute("data-copy")!.Split(' ')
                .Select(part => ((IHtmlTemplateElement)deck.Find($"template[data-part=\"{part}\"]")).Content).ToArray();
            for (var i = 0; i < int.Parse(place.GetAttribute("data-times") ?? $"{parts.Length}"); i++)
                place.Append(parts[i % parts.Length].Clone());
            place.QuerySelector("[data-own]")?.Append(own);
        }

        return page;
    }

    protected static IEnumerable<string> LabelsIn(IElement place)
    {
        return place.QuerySelectorAll("svg[aria-label]").Select(number => number.GetAttribute("aria-label")!);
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
