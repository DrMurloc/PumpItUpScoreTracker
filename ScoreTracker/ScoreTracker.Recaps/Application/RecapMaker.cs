using Microsoft.Extensions.Logging;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Application;

internal sealed class RecapMaker(ILogger<RecapMaker> logger)
{
    public (Morning Morning, IEnumerable<Recap> Recaps) Make(Everybody everybody,
        IReadOnlyDictionary<Guid, RecapSummary> before, DateTimeOffset now)
    {
        var crowd = new Crowd(everybody);
        var badges = Each(everybody.Players, player => Badges.Of(player, crowd));
        var others = new Others(everybody, crowd, badges, now);
        var numbers = Each(everybody.Players, badges, (player, badge) => new PlayersNumbers(
            new PlayersYear(player, crowd, badge), others, everybody.BestPasses[MixEnum.Phoenix2]));
        var achievements = Each(everybody.Players.Where(player => numbers.ContainsKey(player.Id)), badges,
            (player, badge) => Achievements.Of(player, badge, others));

        var compared = new Compared(everybody, others,
            numbers.Values.Where(player => player.IsCounted && achievements.ContainsKey(player.Year.Year.Player.Id)).ToArray());
        var who = Each(everybody.Players.Where(player => achievements.ContainsKey(player.Id)), numbers,
            (player, number) => compared.WhoIs(number.Year, before.GetValueOrDefault(player.Id)));
        var morning = new Morning(everybody, compared, everybody.Players
            .Where(player => who.ContainsKey(player.Id) && numbers[player.Id].IsCounted)
            .Select(player => (numbers[player.Id], achievements[player.Id], who[player.Id])).ToArray());
        return (morning, everybody.Players.Where(player => who.ContainsKey(player.Id))
            .Select(player => Try(player, () => RecapWriter.Write(numbers[player.Id].Year, who[player.Id], achievements[player.Id],
                morning))).OfType<Recap>());
    }

    public Recap? MakeOne(RecapPlayer player, RecapSummary? before, Morning morning)
    {
        return Try(player, () =>
        {
            var others = morning.Compared.Others;
            var badges = Badges.Of(player, others.Crowd);
            var year = new TheirYear(new PlayersYear(player, others.Crowd, badges));
            return RecapWriter.Write(year, morning.Compared.WhoIs(year, before), Achievements.Of(player, badges, others), morning);
        });
    }

    private Dictionary<Guid, T> Each<T>(IEnumerable<RecapPlayer> players, Func<RecapPlayer, T> workOut) where T : class
    {
        return players.Select(player => (player.Id, WorkedOut: Try(player, () => workOut(player))))
            .Where(player => player.WorkedOut != null).ToDictionary(player => player.Id, player => player.WorkedOut!);
    }

    private Dictionary<Guid, T> Each<TBefore, T>(IEnumerable<RecapPlayer> players, IReadOnlyDictionary<Guid, TBefore> before,
        Func<RecapPlayer, TBefore, T> workOut) where T : class
    {
        return Each(players.Where(player => before.ContainsKey(player.Id)), player => workOut(player, before[player.Id]));
    }

    private T? Try<T>(RecapPlayer player, Func<T> workOut) where T : class
    {
        try
        {
            return workOut();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Working out the recap of {UserId} failed", player.Id);
            return null;
        }
    }
}
