using System.Globalization;
using ScoreTracker.Components;

namespace ScoreTracker.Storybook;

public static class SampleArcade
{
    private const string Bookings = "bookings";
    private const string Deliveries = "deliveries";
    private const string Machines = "machines";
    private const string Prices = "prices";
    private const string Hours = "hours";
    private const string Prizes = "prizes";
    private const string Screens = "screens";
    private const string Newsletter = "newsletter";
    private const string Members = "members";
    private const string Server = "server";
    private const string Cards = "cards";
    private const string Mail = "mail";

    private const int ADay = 24;
    private const int TwoWeeks = 14 * ADay;
    private const int AMonth = 30;

    public static readonly DateOnly Today = new(2026, 12, 24);

    private static readonly DateTimeOffset Now = new(2026, 12, 24, 10, 0, 0, TimeSpan.Zero);

    private static readonly (string From, string To)[] HangsOn =
    [
        (Cards, Bookings), ("office", Bookings), ("supplier", Deliveries), ("maker", Machines), (Bookings, Prices), (Bookings, Hours), (Bookings, Screens), (Bookings, Members), (Deliveries, Prizes), (Machines, Prices), (Machines, Hours),
        (Hours, Screens), (Hours, Newsletter), (Prizes, Newsletter), ("network", Screens), (Mail, Newsletter)
    ];

    public static readonly ArcadeMap Fine = Map(figures: [new("240 ms", "slowest 1 in 20 pages"), new("0", "database timeouts, 24 hours"), new("1", "restarts, last Tuesday")], bars: [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]);

    public static readonly ArcadeMap SlowDatabase = Map(
        new Dictionary<string, MapNews[]>
        {
            [Bookings] = [new(Condition.Broken, "Reminders crashed 9:57 AM"), new(Condition.WaitsForYou, "2 refunds to approve")], [Prices] = [new(Condition.Broken, "Weekend prices crashed 5:45 AM")], [Members] = [new(Condition.Broken, "Birthday vouchers crashed twice, 6:30 AM")],
            [Newsletter] = [new(Condition.NeedsALook, "Loses over half of its mails")], [Deliveries] = [new(Condition.WaitsForYou, "5 boxes without a shelf")]
        },
        new MapCause(Server, "The database takes this with it"), [Bookings, Prices, Members],
        [(Server, Bookings, Condition.Broken), (Server, Prices, Condition.Broken), (Server, Members, Condition.Broken), (Mail, Newsletter, Condition.NeedsALook)],
        [new("691 ms", "slowest 1 in 20 pages"), new("37", "database timeouts, 24 hours") { Condition = Condition.Broken }, new("3", "restarts, last 9:47 AM")], [1, 1, 2, 0, 0, 1, 2, 0, 1, 2, 4, 16], Condition.Broken, (Mail, "1 in 2 fails", Condition.NeedsALook));

    public static readonly ArcadeMap IfCardsStop = Map(
        new Dictionary<string, MapNews[]>
        {
            [Bookings] = [new(Condition.Broken, "Nobody can book or get a refund")], [Hours] = [new(Condition.AtItsHour, "Counts Sunday’s bookings at 11:30 AM")], [Prices] = [new(Condition.GoesOn, "Keeps yesterday’s prices")], [Screens] = [new(Condition.GoesOn, "No new names at the doors")], [Members] = [new(Condition.GoesOn, "No points for new bookings")]
        },
        new MapCause(Cards, "Card payments take this with them") { WhatIf = true }, [Bookings, Hours, Prices, Screens, Members],
        [(Cards, Bookings, Condition.Broken), (Bookings, Hours, Condition.AtItsHour), (Bookings, Prices, Condition.GoesOn), (Bookings, Screens, Condition.GoesOn), (Bookings, Members, Condition.GoesOn)]);

    public static readonly ArcadeMap NoTelemetry = Map(
        new Dictionary<string, MapNews[]> { [Bookings] = [new(Condition.WaitsForYou, "2 refunds to approve")], [Deliveries] = [new(Condition.Unknown, "Can’t tell when the next one comes")] },
        figures: [new("Answers", "the database, just now"), new("1", "restarts in 24 hours"), new("Can’t tell", "speed and timeouts") { Condition = Condition.Unknown }], bars: [], words: "Can’t tell");

    public static readonly IReadOnlyDictionary<string, int> FoundForWeekend = new Dictionary<string, int> { [Prices] = 2, [Hours] = 1 };

    public static readonly IReadOnlyList<WallAmounts> WhatWentOn =
    [
        new("Database timeouts", Days(at => at is >= 26 or 11 ? new AmountBar(at == 29 ? 32 : 22 + at % 4) { Tone = Tone.Caution } : new AmountBar(at % 5 == 0 ? 0 : at % 7))) { Top = 32, Now = "32 today" },
        new("Restarts", Days(at => new AmountBar(at switch { 8 or 21 => 1, 14 => 2, 29 => 3, _ => 0 }) { Tone = Tone.Info })) { Top = 4, Now = "3 today" }
    ];

    public static readonly IReadOnlyList<WallGroup> EveryJob =
    [
        new("Bookings", [Daily("Reminders", "9:57 AM", 14, 29) with { LastBroke = true }, Daily("Left carts", "10:00 AM"), Daily("Seats nobody came for", "7:10 AM")]),
        new("Deliveries", [Weekly("Stocktake", "Sun", 26), Weekly("Order for next week", "Mon", 27)]),
        new("Prices", [Daily("Weekend prices", "5:45 AM", 28, 29) with { LastBroke = true }, Daily("Prices at the doors", "4:30 AM", 11, 15, 16, 17), new("Price of a token", "#", [.. Enumerable.Repeat(WallDay.Ran, 9)]) { Last = "3:00 AM" }]),
        new("Members", [Daily("Birthday vouchers", "6:45 AM", 9, 11, 29), new("Points that run out", "#", Days(at => at == 6 ? WallDay.Ran : WallDay.None)) { Last = "1 Dec" }, new("Thank-you cards", "#", []), Weekly("Newsletter to everybody who was here", "Fri", 24, broke: 17)])
    ];

    public static readonly DateTimeOffset DayFrom = Now.AddHours(1 - ADay);

    public static readonly IReadOnlyList<TrackHour> Day = Hour(DayFrom, ADay, at => IsGap(at) ? ["Nobody knows: the telemetry was down"] :
        [Count(TimeoutsAt(at), "timeout"), $"slowest 1 in 20 pages: {Milliseconds(SpeedAt(at))}", .. at switch { 11 => ["restarted 10:20 PM"], 20 => ["restarted 7:03 AM"], 22 => ["restarted 9:47 AM", "Reminders crashed 9:57 AM"], 18 => ["Weekend prices crashed 5:45 AM"], 19 => ["Birthday vouchers crashed 6:30 AM"], _ => Array.Empty<string>() }]);

    public static readonly IReadOnlyList<HourGraph> DayGraphs =
    [
        new("Database timeouts", Each(ADay, at => IsGap(at) ? null : new AmountBar(TimeoutsAt(at)) { Tone = TimeoutsAt(at) >= 10 ? Tone.Danger : Tone.Plain, Figure = TimeoutsAt(at) >= 5 ? $"{TimeoutsAt(at)}" : null })),
        new("Slowest 1 in 20 pages", Each(ADay, at => IsGap(at) ? null : new AmountBar(SpeedAt(at)) { Tone = SpeedAt(at) >= 5000 ? Tone.Danger : SpeedAt(at) >= 1500 ? Tone.Caution : Tone.Plain, Figure = SpeedAt(at) >= 1500 ? Milliseconds(SpeedAt(at)) : null })) { Top = 3000 }
    ];

    public static readonly IReadOnlyList<HourMarks> DayMarks =
    [
        new("Restarts", IconName.Restart, [At(11, 20, "10:20 PM"), At(20, 3, "7:03 AM"), At(22, 47, "9:47 AM")]), new("Crashes", IconName.Wrong, [At(18, 45), At(19, 30), At(22, 57)]) { Tone = Tone.Danger }
    ];

    public static readonly DateTimeOffset FortnightFrom = Now.AddHours(1 - TwoWeeks);

    public static readonly IReadOnlyList<TrackHour> Fortnight = Hour(FortnightFrom, TwoWeeks, at => [Count(at * 7 % 11 == 0 ? 3 : 0, "timeout")], everyDays: 2);

    public static readonly IReadOnlyList<HourGraph> FortnightGraphs = [new("Database timeouts", Each<AmountBar?>(TwoWeeks, at => new AmountBar(at is > 300 and < 306 ? 14 : at * 7 % 11 == 0 ? 3 : 0) { Tone = at is > 300 and < 306 ? Tone.Danger : Tone.Plain }))];

    public static readonly IReadOnlyList<TickStep> Delivery =
    [
        new("Read the delivery note") { Note = "12 boxes, 340 tokens" }, new("Find a shelf for each") { Note = "11 have one, 1 goes to the cellar" }, new("Look up what each prize costs") { Note = "38 prizes" }, new("Compare with the order") { Note = "Nothing is missing" }, new("Print the labels") { Note = "38 labels" }, new("Put them on the door screens") { Note = "All 38 are up" }
    ];

    public static readonly IReadOnlyList<double> Jams = [0, 2, 3, 0, 2, 0, 1, 0, 9, 16, 5, 10, 0, 2];

    public static readonly IReadOnlyList<double> OnceOnly = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0];

    public static readonly IReadOnlyList<double> EveryDay = [3, 2, 1, 2, 7, 3, 9, 4, 3, 3, 8, 4, 10, 2];

    public static readonly IReadOnlyList<Hanging> BookingsNeeds =
    [
        new("Card payments", IconName.OfficialPlace, "#", "Stops without it"), new("Ticket office", IconName.OfficialPlace, "#", "Goes on without it"), new("The database", IconName.Server, "#", "Crashes when it takes over 30 s") { Condition = Condition.Broken }
    ];

    public static readonly IReadOnlyList<Hanging> BookingsFeeds =
    [
        new("Prices", IconName.Calculator, "#", "Keeps yesterday’s prices") { Condition = Condition.Broken }, new("Opening hours", IconName.Timer, "#", "Counts nobody on Sunday"), new("Door screens", IconName.Table, "#", "No new names at the doors") { Condition = Condition.NeedsALook }, new("Members", IconName.Communities, "#", "No points for new bookings")
    ];

    public static IReadOnlyList<TickStep> DeliveryAt(int step, bool failed = false) => Delivery.Select((each, at) => at < step ? each with { State = TickState.Done } : at > step ? each : failed ? each with { State = TickState.Failed, Note = "The price list didn’t open. Nothing was printed." } : each with { State = TickState.Running }).ToArray();

    private static ArcadeMap Map(IReadOnlyDictionary<string, MapNews[]>? news = null, MapCause? cause = null, string[]? taken = null, (string From, string To, Condition Condition)[]? lit = null, MapFigure[]? figures = null, int[]? bars = null, Condition ground = Condition.Plain, (string Id, string Words, Condition Condition)? server = null, string words = "Answers")
    {
        return new ArcadeMap(
            [
                new("What comes in", [Part(Bookings, "Bookings", IconName.Event, "Tickets, refunds, reminders"), Part(Deliveries, "Deliveries", IconName.Download, "Tokens, prizes, spare parts"), Part(Machines, "Machines", IconName.Game, "What runs, what’s broken")]),
                new("What’s made of it", [Part(Prices, "Prices", IconName.Calculator, "Tokens, weekends, groups"), Part(Hours, "Opening hours", IconName.Timer, "Weeks, holidays"), Part(Prizes, "Prizes", IconName.Compete, "What’s on the shelf")]),
                new("Who gets it", [Part(Screens, "Door screens", IconName.Table, "Names, prices, the queue"), Part(Newsletter, "Newsletter", IconName.Sent, "Fridays, vouchers"), Part(Members, "Members", IconName.Communities, "Points, birthdays")])
            ],
            new("Other people’s servers", [Outside(Cards, "Card payments"), Outside("office", "Ticket office"), Outside("supplier", "The supplier"), Outside("maker", "The machines’ maker")]), new("Other people’s servers", [Outside("network", "The screens’ network"), Outside(Mail, "Mail")]),
            new(Server, "The server", IconName.Server, "#") { Holds = "Every job, the database. Everything stands on it", Condition = ground, Figures = figures ?? [new("320 ms", "slowest 1 in 20 pages"), new("4", "database timeouts, 24 hours"), new("1", "restarts, last Tuesday")], Bars = (bars ?? [0, 0, 1, 0, 0, 0, 2, 0, 0, 1, 0, 0]).Select(count => new AmountBar(count) { Tone = count >= 10 ? Tone.Danger : Tone.Plain }).ToArray(), Top = Math.Max(6, (bars ?? []).DefaultIfEmpty().Max()) },
            HangsOn.Select(tie => new MapTie(tie.From, tie.To) { Condition = (lit ?? []).FirstOrDefault(each => each.From == tie.From && each.To == tie.To).Condition }).Concat((lit ?? []).Where(each => each.From == Server).Select(each => new MapTie(each.From, each.To) { Condition = each.Condition })).ToArray(), cause);

        MapPart Part(string id, string name, IconName icon, string holds) => new(id, name, icon, "#") { Holds = holds, News = news?.GetValueOrDefault(id) ?? [], Taken = taken?.Contains(id) == true };

        MapServer Outside(string id, string name) => server is { } one && one.Id == id ? new(id, name, one.Words, "#") { Condition = one.Condition } : new(id, name, id == "maker" ? "Not measured" : words, "#");
    }

    private static T[] Each<T>(int many, Func<int, T> make) => Enumerable.Range(0, many).Select(make).ToArray();

    private static T[] Days<T>(Func<int, T> make) => Each(AMonth, make);

    private static WallRow Daily(string name, string last, params int[] broke) => new(name, "#", Days(at => broke.Contains(at) ? WallDay.Broke : WallDay.Ran)) { Last = last };

    private static WallRow Weekly(string name, string last, int on, int? broke = null) => new(name, "#", Days(at => (on - at) % 7 != 0 ? WallDay.None : at == broke ? WallDay.Broke : WallDay.Ran)) { Last = last };

    private static TrackHour[] Hour(DateTimeOffset from, int many, Func<int, string[]> held, int everyDays = 0) => Each(many, at =>
    {
        var begins = from.AddHours(at);
        var isTick = everyDays == 0 ? begins.Hour % 4 == 0 : begins.Hour == 0 && begins.Day % everyDays == 0;
        return new TrackHour(FormattableString.Invariant($"{begins:d MMM, h tt} to {begins.AddHours(1):h tt}"), held(at)) { Tick = !isTick ? null : begins.ToString(begins.Hour == 0 ? "d MMM" : "h tt", CultureInfo.InvariantCulture) };
    });

    private static bool IsGap(int at) => at is 14 or 15 or 16;

    private static int TimeoutsAt(int at) => at switch { 22 => 16, 0 or 8 or 20 or 21 => 2, 5 or 12 => 1, _ => 0 };

    private static int SpeedAt(int at) => at switch { 9 => 1620, 11 => 9700, 22 => 691, _ => 250 + at * 37 % 240 };

    private static string Milliseconds(int time) => time < 1000 ? $"{time} ms" : FormattableString.Invariant($"{time / 1000d:0.0} s");

    private static string Count(int many, string one) => many == 1 ? $"1 {one}" : $"{many} {one}s";

    private static HourMark At(int hour, int minute, string? words = null) => new(DayFrom.AddHours(hour).AddMinutes(minute)) { Words = words };
}

public sealed record ArcadeMap(IReadOnlyList<MapColumn> Columns, MapEdge Left, MapEdge Right, MapGround Ground, IReadOnlyList<MapTie> Ties, MapCause? Cause);
