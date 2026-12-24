using System.Buffers.Binary;
using System.Numerics;
using System.Runtime.InteropServices;
using ScoreTracker.Domain.Services;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class SetWeekdays
{
    public const double ShareOfTwoWeekdays = 2 / 3.0;

    private const int DaysInAWeek = 7;
    private const double RarelyByChance = .05;
    private const double AsLopsided = 1e-9;

    public static double ShareOfTheTwoMostCommon(IReadOnlyCollection<DateOnly> days)
    {
        return CountsOf(days).OrderDescending().Take(2).Sum() / (double)days.Count;
    }

    public static bool Are(IReadOnlyCollection<DateOnly> days)
    {
        return ShareOfTheTwoMostCommon(days) >= ShareOfTwoWeekdays && ChanceOfBeingAsLopsided(days) < RarelyByChance;
    }

    public static double ChanceOfBeingAsLopsided(IReadOnlyCollection<DateOnly> days)
    {
        var deals = new Dictionary<ulong, double> { [0] = 1 };
        foreach (var daysOfTheWeek in days.GroupBy(PlayWeek.Of).Select(week => week.Count()))
            deals = Dealt(deals, daysOfTheWeek);

        var own = Lopsidedness(CountsOf(days), days.Count);
        return deals.Where(deal => Lopsidedness(CountsIn(deal.Key), days.Count) >= own - AsLopsided)
            .Sum(deal => deal.Value);
    }

    private static Dictionary<ulong, double> Dealt(Dictionary<ulong, double> deals, int daysOfTheWeek)
    {
        var hands = Enumerable.Range(0, 1 << DaysInAWeek)
            .Where(hand => BitOperations.PopCount((uint)hand) == daysOfTheWeek)
            .Select(hand => Enumerable.Range(0, DaysInAWeek).Where(weekday => (hand >> weekday & 1) == 1)
                .Aggregate(0ul, (counts, weekday) => counts | 1ul << 8 * (weekday + 1)))
            .ToArray();
        var next = new Dictionary<ulong, double>();
        foreach (var (dealt, chance) in deals.SelectMany(deal =>
                     hands.Select(hand => (InOrder(deal.Key + hand), deal.Value / hands.Length))))
            CollectionsMarshal.GetValueRefOrAddDefault(next, dealt, out _) += chance;
        return next;
    }

    private static ulong InOrder(ulong counts)
    {
        Span<byte> weekdays = stackalloc byte[sizeof(ulong)];
        BinaryPrimitives.WriteUInt64LittleEndian(weekdays, counts);
        weekdays.Sort();
        return BinaryPrimitives.ReadUInt64LittleEndian(weekdays);
    }

    private static IEnumerable<int> CountsIn(ulong counts)
    {
        return Enumerable.Range(1, DaysInAWeek).Select(weekday => (int)(counts >> 8 * weekday & byte.MaxValue));
    }

    private static IEnumerable<int> CountsOf(IEnumerable<DateOnly> days)
    {
        return days.GroupBy(day => day.DayOfWeek).Select(weekday => weekday.Count());
    }

    private static double Lopsidedness(IEnumerable<int> counts, int days)
    {
        return counts.Where(count => count > 0).Sum(count => count * Math.Log(count / (days / (double)DaysInAWeek)));
    }
}
