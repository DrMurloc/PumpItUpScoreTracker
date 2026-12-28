using System.Buffers.Text;
using System.Globalization;
using Microsoft.AspNetCore.WebUtilities;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services.Navigation;

namespace ScoreTracker.Web.Components.Randomizer;

public sealed record LinkedDraw(OpenDraw Draw, bool HasItsCards);

public static class DrawLink
{
    public const string Page = "/ChartRandomizer";

    private const string Bucket = "b", Card = "c", Order = "o", Song = "s", Twice = "t", Yes = "1", No = "0", OneEach = "each";
    private const char Between = '~', BetweenLevels = '_', BetweenParts = '-', BetweenCards = '.', IsKept = 'k';
    private const int LettersOfAnId = 22;
    private const int MostCards = 400;
    private const int MostLettersOfASignIn = 1000;

    public static string To(OpenDraw draw)
    {
        return $"{MixChoices.AddressOf(draw.Mix, Page)}#{Write(draw)}";
    }

    public static string ForASignIn(OpenDraw draw)
    {
        var page = MixChoices.AddressOf(draw.Mix, Page);
        return new[] { To(draw), $"{page}#{Write(draw, withCards: false)}", page }.First(link => link.Length <= MostLettersOfASignIn || link == page);
    }

    public static string Write(OpenDraw draw, bool withCards = true)
    {
        var plan = draw.Plan;
        var places = plan.Buckets.Select((bucket, i) => (bucket.Number, Place: i + 1)).ToDictionary(one => one.Number, one => one.Place);
        var parts = plan.Buckets.Select(bucket => (Name: Bucket, Value: $"{bucket.Cards}{Between}{SpreadOf(bucket)}{Between}{bucket.Filter}")).ToList();
        if (plan.Order != DrawOrder.Shuffled) parts.Add((Order, plan.Order.ToString()));
        if (!plan.OneChartPerSong) parts.Add((Song, No));
        if (plan.ChartsCanComeTwice) parts.Add((Twice, Yes));
        if (withCards) parts.Add((Card, string.Join(BetweenCards, draw.Cards.Select(card =>
            $"{Base64Url.EncodeToString(card.ChartId.ToByteArray())}{(card.Bucket is { } bucket ? places[bucket] : null)}{(card.IsKept ? IsKept : null)}"))));
        return string.Join('&', parts.Select(part => $"{part.Name}={Uri.EscapeDataString(part.Value)}"));
    }

    public static LinkedDraw? Read(string address, MixEnum mix)
    {
        if (new Uri(address).Fragment is not { Length: > 1 } fragment) return null;
        try
        {
            var parts = new QueryCollection(QueryHelpers.ParseQuery(fragment[1..]));
            var plan = DrawPlan.From(parts[Bucket].Select((bucket, i) => BucketOf(bucket!, i + 1)),
                Enum.TryParse<DrawOrder>(parts[Order], out var order) ? order : DrawOrder.Shuffled, parts[Song] != No,
                parts[Twice] == Yes);
            return new LinkedDraw(new OpenDraw(mix, plan, parts[Card].ToString().Split(BetweenCards, MostCards)
                .Select(card => CardOf(card, plan)).OfType<OpenCard>().ToArray()), parts.ContainsKey(Card));
        }
        catch (Exception e) when (e is RandomizerException or FormatException or IndexOutOfRangeException or OverflowException)
        {
            return null;
        }
    }

    private static string SpreadOf(DrawBucket bucket)
    {
        return bucket.OneEach ? OneEach : bucket.Odds == null ? "" : string.Join(BetweenLevels, bucket.Odds.Select(level =>
            $"{(int)level.Key.Side}{BetweenParts}{level.Key.Number}{BetweenParts}{level.Value}"));
    }

    private static DrawBucket BucketOf(string text, int number)
    {
        var parts = text.Split(Between, 3);
        return DrawBucket.From(number, NumberIn(parts[0]), parts[2], parts[1] == OneEach, parts[1] is "" or OneEach
            ? null
            : parts[1].Split(BetweenLevels).Select(level => level.Split(BetweenParts).Select(NumberIn).ToArray())
                .DistinctBy(level => (level[0], level[1]))
                .ToDictionary(level => new FilterLevel((ChartTypeCategory)level[0], level[1]), level => level[2]));
    }

    private static OpenCard? CardOf(string text, DrawPlan plan)
    {
        var id = new byte[16];
        if (text.Length < LettersOfAnId || !Base64Url.TryDecodeFromChars(text.AsSpan(0, LettersOfAnId), id, out var read) || read < id.Length)
            return null;
        var from = text[LettersOfAnId..].TrimEnd(IsKept);
        var bucket = from == "" ? null : plan.Find(NumberIn(from));
        return new OpenCard(Guid.NewGuid(), new Guid(id), bucket, bucket != null && text.EndsWith(IsKept));
    }

    private static int NumberIn(string text)
    {
        return int.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture);
    }
}
