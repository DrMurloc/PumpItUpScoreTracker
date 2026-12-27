using ScoreTracker.Communities.Contracts;
using ScoreTracker.Domain.Records;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Communities.Domain;

internal static class ActivityCounter
{
    private const int LitForDays = 7;

    public const int DaysRead = ActivityPicture.DaysShown + LitForDays;

    private static readonly int Stats = Enum.GetValues<ActivityStat>().Length;

    public static readonly ActivityRecord Nothing = Total([]);

    public static DateTimeOffset ReadsSince(DateTimeOffset now)
    {
        return new DateTimeOffset(now.UtcDateTime.Date.AddDays(1 - DaysRead), TimeSpan.Zero);
    }

    public static ActivityPicture Draw(DateTimeOffset now, IEnumerable<PlayedSession> played,
        IEnumerable<SessionGainsRecord> gains, IReadOnlyList<CommunityOnRecord> communities)
    {
        var gainsOf = gains.ToLookup(gain => gain.SessionId);
        var sessions = played.Select(session => Count(session, session.StoredSessionIds.SelectMany(id => gainsOf[id]).ToArray()))
            .ToLookup(session => session.UserId);
        var days = sessions.ToDictionary(player => player.Key, player => new PlayerDays(player, now));

        var living = communities
            .Where(community => community.People.Place != null)
            .ToDictionary(community => community.People.Place!.Name, community => (IReadOnlyCollection<CommunityPerson>)
                community.People.Members.Where(community.People.IsAtHome).ToArray());
        var countries = Places.All.Where(place => place.IsCountry && living.ContainsKey(place.Name)).ToArray();
        var everywhere = PeopleOf(countries);

        return new ActivityPicture(now, sessions,
            communities.ToDictionary(community => community.Id, community => community.People switch
            {
                { IsWorld: true } world => new CountedPlayersRecord(world.Members.Count, Sum(everywhere)),
                { Place: { Kind: PlaceKind.BigRegion } region } => CountOf(
                    PeopleOf(countries.Where(country => country.BigRegion == region.Name))),
                { Place: { } place } => CountOf(living[place.Name]),
                var made => CountOf(made.Members)
            }),
            CountOf((living.GetValueOrDefault(Places.UnitedStates) ?? []).Where(person => person.State == null)));

        IReadOnlyCollection<CommunityPerson> PeopleOf(IEnumerable<Place> of)
        {
            return of.SelectMany(country => living[country.Name]).ToArray();
        }

        CountedPlayersRecord CountOf(IEnumerable<CommunityPerson> people)
        {
            var all = people as IReadOnlyCollection<CommunityPerson> ?? people.ToArray();
            return new CountedPlayersRecord(all.Count, Sum(all));
        }

        ActivityRecord Sum(IEnumerable<CommunityPerson> people)
        {
            return Total(people.Select(person => days.GetValueOrDefault(person.UserId)).OfType<PlayerDays>().ToArray());
        }
    }

    private static CountedSession Count(PlayedSession session, IReadOnlyCollection<SessionGainsRecord> gains)
    {
        var sums = new double[Stats];
        sums[(int)ActivityStat.Played] = 1;
        if (!session.IsFirst)
        {
            sums[(int)ActivityStat.Titles] = gains.Sum(gain => gain.Titles);
            sums[(int)ActivityStat.Pumbility] = gains.Sum(gain => gain.Pumbility);
            sums[(int)ActivityStat.Passes] = session.NewPasses;
            sums[(int)ActivityStat.Folders] = gains.Sum(gain => gain.FoldersCleared);
            sums[(int)ActivityStat.Levels] = gains.Sum(gain => gain.LevelsReached);
        }

        return new CountedSession(session.UserId, session.StoredSessionIds, session.LastActivityAt, session.IsFirst,
            session.IsFirst ? 0 : session.Upscores, sums, new PumbilityRise(gains.Sum(gain => gain.Pumbility),
                gains.Sum(gain => gain.SinglesPumbility), gains.Sum(gain => gain.DoublesPumbility)));
    }

    private static ActivityRecord Total(IReadOnlyCollection<PlayerDays> players)
    {
        return new ActivityRecord(
            Moment(stat => new ActivityCount(
                stat == 0 ? players.Count(player => player.Week[stat] > 0) : players.Sum(player => player.Week[stat]),
                players.Count(player => player.On(stat, 0)),
                players.Count(player => player.Week[stat] > 0 && !player.On(stat, 0)))),
            Enumerable.Range(0, ActivityPicture.DaysShown).Select(ago => Moment(stat => new ActivityCount(
                stat == 0 ? players.Count(player => player.On(stat, ago)) : players.Sum(player => player.Days[stat, ago]),
                players.Count(player => player.On(stat, ago)),
                players.Count(player => !player.On(stat, ago) &&
                                        Enumerable.Range(ago + 1, LitForDays - 1).Any(before => player.On(stat, before))))))
                .ToArray());

        static ActivityMoment Moment(Func<int, ActivityCount> count)
        {
            return new ActivityMoment(Enumerable.Range(0, Stats).Select(count).ToArray());
        }
    }

    private sealed class PlayerDays
    {
        public PlayerDays(IEnumerable<CountedSession> sessions, DateTimeOffset now)
        {
            var today = DateOnly.FromDateTime(now.UtcDateTime);
            foreach (var session in sessions)
            {
                var ago = today.DayNumber - session.Day.DayNumber;
                if (ago is < 0 or >= DaysRead) continue;
                for (var stat = 0; stat < Stats; stat++)
                {
                    Days[stat, ago] += session.Sums[stat];
                    if (session.At > now.AddDays(-LitForDays)) Week[stat] += session.Sums[stat];
                }
            }
        }

        public double[,] Days { get; } = new double[Stats, DaysRead];

        public double[] Week { get; } = new double[Stats];

        public bool On(int stat, int ago)
        {
            return Days[stat, ago] > 0;
        }
    }
}
