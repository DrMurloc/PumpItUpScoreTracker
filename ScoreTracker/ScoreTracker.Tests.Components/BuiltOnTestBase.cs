using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web;
using ScoreTracker.Web.Components.SessionsPage;

namespace ScoreTracker.Tests.Components;

public abstract class BuiltOnTestBase : ComponentTestBase
{
    private static readonly (string Key, string Reads)[] Named = [(" charts passed (charts)", " passed"), ("Completed (several)", "Completed"), (" (next grade)", ""), ("Level Up", "Level up")];

    private protected SkylineNights Nights { get; set; } = new();

    protected Dictionary<Guid, int> PhoenixBests { get; } = [];

    private protected (IReadOnlyList<Built> Cards, string Sentence, string? News, BuiltWords Words, SkylineSession Session) Read(int? session = null, bool isYours = true)
    {
        var skyline = Nights.Skyline;
        var shown = session is { } at ? skyline.Sessions[at] : skyline.Latest!;
        var built = new WhatItBuiltOn(skyline, shown, SessionPlays.Of(skyline, shown, [], PhoenixBests));
        var words = new BuiltWords(Services.GetRequiredService<IStringLocalizer<App>>(), skyline, isYours);
        return (built.Cards, words.SentenceOf(shown, built), words.NewsOf(shown, built), words, shown);
    }

    protected string[] Cards(int? session = null)
    {
        var (cards, _, _, words, shown) = Read(session);
        return cards.Select((card, at) => (at == 0 && card.HasPast ? "LARGE " : "") + InTheMocksWords(words.On(card, shown))).ToArray();
    }

    protected string Sentence(int? session = null, bool isYours = true) => Read(session, isYours).Sentence;

    protected string? News(int? session = null) => Read(session).News;

    protected Chart Chart(ChartType type, int level, string song) => Nights.Chart(type, level, song);

    protected void Completed(Guid night, params IEnumerable<string> titles)
    {
        foreach (var title in titles) Nights.Moved(night, MilestoneKind.TitleCompleted, null, null, title: title);
    }

    protected void Singles(Guid night, double from, double to) => Nights.Moved(night, MilestoneKind.SinglesPumbilityGain, from, to);

    protected void Doubles(Guid night, double from, double to) => Nights.Moved(night, MilestoneKind.DoublesPumbilityGain, from, to);

    protected void Pumbility(Guid night, double from, double to) => Nights.Moved(night, MilestoneKind.PumbilityGain, from, to);

    protected void Folders(Guid night, params string[] moved)
    {
        foreach (var folder in moved) Nights.Moved(night, MilestoneKind.FolderProgress, null, null, folder);
    }

    protected void Debut(Chart chart, int place) => Nights.Earned(chart, HighlightFlags.FolderDebut, new HighlightDetail(FolderDebutOrdinal: place));

    protected static T In<T>(string language, Func<T> read) => In(CultureInfo.GetCultureInfo(language), read);

    protected static T In<T>(CultureInfo culture, Func<T> read)
    {
        var was = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = culture;
            return read();
        }
        finally
        {
            CultureInfo.CurrentUICulture = was;
        }
    }

    private static string InTheMocksWords(CardWords words)
    {
        var said = string.Join(" | ", new[] { string.Join(' ', new[] { words.Title, words.Tag }.OfType<string>()), words.Line, string.Join(' ', new[] { words.Value, words.Unit }.OfType<string>()) }.Where(part => part.Length > 0));
        return Named.Aggregate(said, (text, name) => text.Replace(name.Key, name.Reads));
    }
}
