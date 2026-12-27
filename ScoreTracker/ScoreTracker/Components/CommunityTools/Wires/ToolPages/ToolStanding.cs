using Microsoft.Extensions.Localization;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.Components;

namespace ScoreTracker.Web.Components.CommunityTools.Wires.ToolPages;

public sealed class ToolStanding
{
    private const int NewestLines = 10;

    private static readonly TimeSpan OneDay = TimeSpan.FromDays(1);
    private static readonly TimeSpan TwoDays = TimeSpan.FromDays(2);

    private readonly ToolAddress _address;
    private readonly DateTimeOffset _now;
    private readonly ToolPageRecord _page;
    private readonly Guid? _notSavedYet;
    private readonly IStringLocalizer L;

    public ToolStanding(ToolPageRecord page, bool isMine, DateTimeOffset now, IStringLocalizer texts, Guid? notSavedYet = null)
    {
        (_page, IsMine, _now, L, _address, _notSavedYet) = (page, isMine, now, texts, new ToolAddress(page.Tool.Id), notSavedYet);
        Ran = new WhatRan(page.Activity, now);
        In = IsOnlyASite ? new[] { Directory() } : new[] { Directory(), SharingWithAll(), InviteLinks() };
        Out = IsOnlyASite ? new[] { Visit() } : Keys().Append(Deliveries()).ToArray();
        Needs = WhatNeedsTheMaker().ToArray();
        Newest = page.Activity.Take(NewestLines).Select(Line).ToArray();
    }

    public ToolRecord Tool => _page.Tool;

    public bool IsMine { get; }

    public bool IsOnlyASite => Tool.Kind == ToolKind.ListingOnly;

    public bool HasAKeyThatEndsSoon => _page.Keys.Any(key => key.IsExpiringSoon(_now));

    public bool WaitsForMyDiscord => IsMine && !Tool.CanTakePlayers;

    public WhatRan Ran { get; }

    public IReadOnlyList<ToolLine> In { get; }

    public IReadOnlyList<ToolLine> Out { get; }

    public IReadOnlyList<ToolNeed> Needs { get; }

    public IReadOnlyList<RanLine> Newest { get; }

    public (string Words, Tone Tone) Listing => ListingOf(Tool.Visibility, L);

    public string WhoShares => (Tool.ConnectedPlayers, IsMine) switch
    {
        (0, true) => L["Community Tools: only you"],
        (0, false) => L["nobody shares with it"],
        (1, true) => L["shares with it, besides you"],
        (1, false) => L["shares with it"],
        (_, true) => L["share with it, besides you"],
        _ => L["share with it"]
    };

    public string WhoseTool => (IsOnlyASite, IsMine) switch
    {
        (true, true) => L["Your site"],
        (true, false) => L["{0}’s site", Tool.OwnerName],
        (false, true) => L["Your tool"],
        _ => L["{0}’s tool", Tool.OwnerName]
    };

    public string? WhereItRuns => (IsOnlyASite ? Tool.Url : Tool.WebhookUrl ?? Tool.Url) is { } address
        ? new Uri(address).Authority
        : IsOnlyASite ? L["No link yet"] : null;

    public string? StillOpen(string? description, string? link, string? source)
    {
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(description)) missing.Add(L["a description"]);
        if (IsOnlyASite && string.IsNullOrWhiteSpace(link)) missing.Add(L["a link"]);
        if (string.IsNullOrWhiteSpace(source)) missing.Add(L["a source link"]);
        if (!Tool.CanTakePlayers) missing.Add(IsMine ? L["your Discord"] : L["its maker’s Discord"]);
        return missing.Count > 0 ? And(missing) : null;
    }

    public (string Words, Tone Tone)? EndOf(ApiKeyRecord key) => key.IsExpired(_now) ? (L["Community Tools: Expired"], Tone.Danger)
        : key.IsExpiringSoon(_now) ? (DaysLeft(key) == 1 ? L["Expires in {0} day", 1] : L["Community Tools: Expires in {0} days", DaysLeft(key)], Tone.Caution)
        : null;

    public static (string Words, Tone Tone) ListingOf(ToolVisibility visibility, IStringLocalizer L) => visibility switch
    {
        ToolVisibility.Public => (L["Listed"], Tone.Good),
        ToolVisibility.PendingApproval => (L["Community Tools: Awaiting review"], Tone.Caution),
        ToolVisibility.Rejected => (L["Turned down"], Tone.Danger),
        _ => (L["Community Tools: Not listed"], Tone.Plain)
    };

    private bool IsShut => !Tool.CanTakePlayers || _page.IsMakerBanned;

    private string WhatItWaitsFor => _page.IsMakerBanned ? L["Its maker is banned"] : IsMine ? L["Waits for your Discord"] : L["Waits for its maker’s Discord"];

    private bool IsASessionTool => Tool.WebhookMode == WebhookMode.PiuGameSession;

    private bool TakesEverybody => Tool.AcceptsAllToolsShare && !IsASessionTool;

    private bool SendsNothing => Tool.WebhookMode == WebhookMode.None;

    private bool IsVerified => Tool.WebhookUrlVerifiedAt != null;

    private int Days => Ran.WholeDays.Count;

    private static string N(int number) => number.ToString("N0");

    private string And(IReadOnlyList<string> words) => words.Count == 1 ? words[0] : L["Community Tools: {0} and {1}", WithCommas(words.SkipLast(1)), words[^1]];

    private string WithCommas(IEnumerable<string> words) => words.Aggregate((all, word) => L["{0}, {1}", all, word]);

    private ToolLine Directory()
    {
        var (words, tone) = Listing;
        var line = new ToolLine("directory", _address.At(ToolPart.Directory), L["Community Tools: Directory"], LineKind.CouldBe, new Said(words), new Said(""))
        {
            Tone = tone == Tone.Good ? Tone.Plain : tone
        };
        return Tool.Visibility switch
        {
            ToolVisibility.Public when !Tool.CanTakePlayers && !_page.IsMakerBanned => line with { Kind = LineKind.Broken, Note = new Said(WhatItWaitsFor) },
            ToolVisibility.Public => line with { Kind = LineKind.Picked, Note = SinceItWasListed, Bars = Bars(day => new SmallBar(day.Clicks)) },
            ToolVisibility.PendingApproval => line with { Kind = LineKind.Waiting, Note = new Said(IsMine ? L["Give them a nudge on Discord"] : L["It’s in your queue"]) },
            ToolVisibility.Rejected => line with { Kind = LineKind.Broken, Note = new Said(Tool.RejectionReason ?? "") },
            _ => line with { Note = new Said(WhatAListingNeeds) }
        };
    }

    private Said SinceItWasListed => new(Singular.Takes(_page.Clicks) ? L["Since {0} · {1} click in all", "{0}", _page.Clicks] : L["Since {0} · {1} clicks in all", "{0}", N(_page.Clicks)], Tool.ApprovedAt, TimeStyle.Date);

    private string WhatAListingNeeds => StillOpen(Tool.Description, Tool.Url, Tool.RepositoryUrl) is { } missing ? L["Needs {0}", missing]
        : IsMine ? L["Ready: message DrMurloc"] : L["Ready to be listed"];

    private ToolLine SharingWithAll()
    {
        var (kind, state, note) = (IsASessionTool, Tool.AcceptsAllToolsShare) switch
        {
            (true, _) => (LineKind.CouldBe, L["Community Tools: Never"].Value, L["Not for a PIUGame session tool"].Value),
            (_, false) => (LineKind.CouldBe, L["Community Tools: Off"], L["Only who connects directly"]),
            _ => IsShut ? (LineKind.Broken, L["On"], WhatItWaitsFor) : (LineKind.Picked, L["On"], L["They come in by themselves"])
        };
        return new ToolLine("all", _address.At(ToolPart.SharingWithAll), L["Sharing with all tools"], kind, new Said(state), new Said(note));
    }

    private ToolLine InviteLinks()
    {
        var links = _page.InviteLinks.Count;
        var (kind, note) = links == 0 ? (LineKind.CouldBe, L["For players asked one by one"].Value)
            : IsShut ? (LineKind.Broken, WhatItWaitsFor) : (LineKind.Picked, L["Whoever has one can connect"]);
        return new ToolLine("links", _address.At(ToolPart.InviteLinks), L["Community Tools: Invite links"], kind, new Said(links == 0 ? L["None yet, beside “Invite links”"] : L["Community Tools: {0} open", N(links)]), new Said(note));
    }

    private IEnumerable<ToolLine> Keys() => _page.Keys.Count > 0
        ? _page.Keys.Select(Key)
        : new[] { new ToolLine("key", _address.At(ToolPart.Keys), L["Community Tools: Key"], LineKind.CouldBe, new Said(L["None yet, beside “Key”"]), new Said(L["Your tool needs one to ask"])) };

    private ToolLine Key(ApiKeyRecord key)
    {
        var (turnedAway, calls) = (Ran.TurnedAwayWithin(OneDay, key), Ran.CallsOf(key));
        var line = new ToolLine($"key-{key.Id}", _address.At(ToolPart.Keys, key.Id.ToString()), key.Name, key.LastUsedAt == null ? LineKind.CouldBe : LineKind.Picked,
            key.LastUsedAt == null ? new Said(L["Community Tools: Never used"]) : new Said(L["Asked {0}"], key.LastUsedAt),
            new Said(turnedAway > 0 ? turnedAway == 1 ? L["Turned away {0} time in 24 hours", 1] : L["Turned away {0} times in 24 hours", N(turnedAway)]
                : key.LastUsedAt == null ? L["Waits for its first call"] : HowOften(calls.Sum())))
        {
            Last4 = key.Last4,
            Bars = Ran.Days.Zip(calls, (day, count) => new SmallBar(count) { Unknown = !day.IsWhole }).ToArray()
        };
        if (key.IsExpired(_now))
            return line with { Kind = LineKind.Broken, Tone = Tone.Danger, State = new Said(EndOf(key)!.Value.Words), Note = new Said(L["Whatever still uses it is turned away"]), InShort = L["{0}: expired", key.Name] };
        if (key.Id == _notSavedYet)
            return line with { Kind = LineKind.Waiting, Tone = Tone.Caution, State = new Said(L["Not saved yet"]), Note = new Said(L["It’s shown until you say you have it"]) };
        if (key.IsExpiringSoon(_now))
            return line with
            {
                Kind = LineKind.Picked, Tone = Tone.Caution,
                State = new Said(EndOf(key)!.Value.Words),
                InShort = DaysLeft(key) == 1 ? L["{0}: expires in {1} day", key.Name, 1] : L["{0}: expires in {1} days", key.Name, DaysLeft(key)]
            };
        return turnedAway > 0
            ? line with { Kind = LineKind.Picked, Tone = Tone.Caution, InShort = turnedAway == 1 ? L["{0}: turned away {1} time", key.Name, 1] : L["{0}: turned away {1} times", key.Name, N(turnedAway)] }
            : line;
    }

    private int DaysLeft(ApiKeyRecord key) => (int)(key.ExpiresAt!.Value - _now).TotalDays;

    private string HowOften(int times) => (times, Days) switch
    {
        (0, 1) => L["Nothing today"],
        (0, _) => L["Nothing in {0} days", Days],
        (1, 1) => L["{0} time today", 1],
        (1, _) => L["{0} time in {1} days", 1, Days],
        (_, 1) => L["{0} times today", N(times)],
        _ => L["{0} times in {1} days", N(times), Days]
    };

    private ToolLine Deliveries()
    {
        var name = Tool.WebhookMode switch
        {
            WebhookMode.ScorePush => L["Community Tools: Score Push"],
            WebhookMode.PlayerPing => L["Player ping"],
            WebhookMode.PiuGameSession => L["Community Tools: PIUGame session"],
            _ => L["Community Tools: Deliveries"].Value
        };
        var line = new ToolLine("hooks", _address.At(ToolPart.Deliveries), name, LineKind.CouldBe, new Said(L["Nothing is sent"]), new Said(L["PIU Scores can call it instead"]));
        if (SendsNothing) return line;
        if (!IsVerified)
            return line with { Kind = LineKind.Broken, Tone = Tone.Danger, State = new Said(L["Not verified"]), Note = new Said(L["Nothing is sent until you verify it"]), InShort = L["{0}: not verified", name] };

        line = line with { Bars = Bars(day => new SmallBar(day.Delivered, day.Failed)) };
        if (Ran.IsBroken)
            return line with { Kind = LineKind.Broken, Tone = Tone.Danger, State = new Said(L["Failing"]), Note = new Said(L["Your server {0}", And(Ran.LastFailed.Select(WhatItsServerDid).Distinct().ToArray())]), InShort = L["{0}: failing", name] };
        return Ran.Deliveries.Count == 0
            ? line with { State = new Said(L["Nothing sent yet"]), Note = new Said(L["Waits for the next import"]) }
            : line with { Kind = IsASessionTool ? LineKind.Careful : LineKind.Picked, State = new Said(L["Sent {0}"], Ran.Deliveries[0].OccurredAt), Note = new Said(WhatArrived) };
    }

    private string WhatArrived
    {
        get
        {
            var (delivered, failed) = (Ran.WholeDays.Sum(day => day.Delivered), Ran.WholeDays.Sum(day => day.Failed));
            return (failed, Days) switch
            {
                (0, 1) => L["{0} delivered today", N(delivered)],
                (0, _) => L["{0} delivered in {1} days", N(delivered), Days],
                (_, 1) => L["{0} delivered, {1} failed today", N(delivered), N(failed)],
                _ => L["{0} delivered, {1} failed in {2} days", N(delivered), N(failed), Days]
            };
        }
    }

    private string WhatItsServerDid(ToolActivityRecord failed) => failed switch
    {
        { Kind: ToolActivityKind.DeliveryTimedOut } => L["timed out"],
        { Kind: ToolActivityKind.DeliveryUnreachable } => L["couldn’t be reached"],
        { RemoteStatusCode: { } code } => L["answered {0}", code],
        _ => L["didn’t take it"]
    };

    private ToolLine Visit() => new("visits", _address.At(ToolPart.WhatRan), L["Visit"], Tool is { Visibility: ToolVisibility.Public, Url: not null } ? LineKind.Picked : LineKind.CouldBe,
        Tool.Url == null ? new Said(L["No link yet"]) : null, new Said(Tool.Visibility == ToolVisibility.Public ? L["Players leave for your site"] : L["Opens once it’s listed"]));

    private SmallBar[] Bars(Func<DayThatRan, SmallBar> of) => Ran.Days.Select(day => of(day) with { Unknown = !day.IsWhole }).ToArray();

    private IEnumerable<ToolNeed> WhatNeedsTheMaker()
    {
        if (WaitsForMyDiscord && !IsOnlyASite)
            yield return new ToolNeed(Tone.Caution, L["Community Tools: Only you can use this tool right now."], string.Join(" ", new[]
            {
                L["Community Tools: Link your Discord to let other players share their scores with this tool. It guarantees DrMurloc can contact you if anything goes wrong, for your players or for you."].Value,
                TakesEverybody ? L["Everybody who shares with all tools comes in at once, unless you turn that line off first."] : null,
                L["Community Tools: Discord asks you to confirm, then brings you back here."]
            }.OfType<string>()), L["Link Discord"], null);

        var whatBecomesOfIt = IsASessionTool ? L["A session is handed over once, never again."] : L["After five tries one isn’t sent again, but its scores are still in the API."];
        if (Ran.IsBroken)
            yield return new ToolNeed(Tone.Danger, HowManyFailed, whatBecomesOfIt, L["See them"], _address.At(ToolPart.Deliveries, ToolAddress.Failed))
            {
                Since = new Said(L["Since {0}: {1}.", "{0}", WithCommas(Ran.LastFailed.GroupBy(HowItFailed).Select(how => HowManyOf(how.Key, how.Count())))], Ran.LastFailed[^1].OccurredAt, TimeStyle.Date)
            };
        else if (!SendsNothing && IsVerified && Ran.FailedWithin(TwoDays) is > 0 and var lost)
            yield return new ToolNeed(Tone.Caution, lost == 1 ? L["{0} delivery failed in the last 2 days", 1] : L["{0} deliveries failed in the last 2 days", N(lost)],
                $"{L["Your server answers again."]} {whatBecomesOfIt}", L["See them"], _address.At(ToolPart.Deliveries, ToolAddress.Failed));

        if (!SendsNothing && !IsVerified)
            yield return new ToolNeed(Tone.Danger, L["Your server isn’t verified"], L["Nothing is being sent to it until it is."], L["Verify it"], _address.At(ToolPart.Deliveries));

        if (Tool.Visibility == ToolVisibility.Rejected)
            yield return new ToolNeed(Tone.Danger, L["The listing was turned down"], Tool.RejectionReason ?? "", L["Change it"], _address.At(ToolPart.Directory));

        foreach (var key in _page.Keys.Where(key => key.IsExpired(_now) || key.IsExpiringSoon(_now))) yield return KeyThatEnds(key);

        if (Ran.TurnedAwayWithin(OneDay) is > 0 and var turnedAway)
            yield return new ToolNeed(Tone.Caution, turnedAway == 1 ? L["Turned away {0} time in 24 hours for asking too fast", 1] : L["Turned away {0} times in 24 hours for asking too fast", N(turnedAway)],
                L["A key can ask 600 times a minute. Wait for what Retry-After says, then ask again."], L["The key"], _address.At(ToolPart.Keys));
    }

    private string HowManyFailed => (Ran.LastFailed.Count, Ran.LastAnswered.Count) switch
    {
        (1, 1) => L["The last delivery failed"],
        var (failed, all) when failed == all => L["The last {0} deliveries failed", all],
        var (failed, all) => L["{0} of the last {1} deliveries failed", failed, all]
    };

    private static (ToolActivityKind Kind, int? StatusCode) HowItFailed(ToolActivityRecord failed) => (failed.Kind, failed.Kind == ToolActivityKind.DeliveryRejected ? failed.RemoteStatusCode : null);

    private string HowManyOf((ToolActivityKind Kind, int? StatusCode) how, int many) => how switch
    {
        (ToolActivityKind.DeliveryTimedOut, _) => L["{0} timed out", many],
        (ToolActivityKind.DeliveryUnreachable, _) => L["{0} couldn’t reach it", many],
        (_, { } code) => L["{0} got a {1}", many, code],
        _ => L["{0} didn’t arrive", many]
    };

    private ToolNeed KeyThatEnds(ApiKeyRecord key)
    {
        var hasAnother = _page.Keys.Any(other => !other.IsExpired(_now) && !other.IsExpiringSoon(_now));
        if (key.IsExpired(_now))
            return new ToolNeed(Tone.Danger, L["{0} has expired", key.Name], L["Whatever still uses it is turned away."], L["See it"], _address.At(ToolPart.Keys));
        return new ToolNeed(Tone.Caution, DaysLeft(key) == 1 ? L["{0} expires in {1} day", key.Name, 1] : L["Community Tools: {0} expires in {1} days", key.Name, DaysLeft(key)],
            hasAnother ? L["You have another key already. Once nothing uses this one any more, revoke it."]
                : $"{L["No email goes out when one expires — this page is the whole warning."]} {L["Create a replacement now and run both until you’ve swapped it over."]}",
            hasAnother ? L["See it"] : L["Create one"], _address.At(ToolPart.Keys));
    }

    private RanLine Line(ToolActivityRecord line)
    {
        var (icon, words) = line switch
        {
            { IsWaiting: true } => (IconName.Sent, L["On its way"].Value),
            { Kind: ToolActivityKind.DeliverySucceeded } => (IconName.Sent, L["Community Tools: Delivered"]),
            { Kind: ToolActivityKind.DeliveryTimedOut } => (IconName.Sent, L["Community Tools: Delivery timed out"]),
            { Kind: ToolActivityKind.DeliveryRejected } => (IconName.Sent, L["Community Tools: Delivery rejected"]),
            { Kind: ToolActivityKind.DeliveryUnreachable } => (IconName.Sent, L["Community Tools: Couldn’t reach your server"]),
            { Kind: ToolActivityKind.KeyUsed } => (IconName.Key, line.Count == 1 ? L["{0}: {1} API call", line.Detail!, 1] : L["{0}: {1} API calls", line.Detail!, N(line.Count)]),
            { Kind: ToolActivityKind.RateLimited } => (IconName.Key, line.Count == 1 ? L["{0}: turned away {1} time", line.Detail!, 1] : L["{0}: turned away {1} times", line.Detail!, N(line.Count)]),
            { Kind: ToolActivityKind.KeyExpired } => (IconName.Key, line.Count == 1 ? L["{0} has expired: turned away {1} time", line.Detail!, 1] : L["{0} has expired: turned away {1} times", line.Detail!, N(line.Count)]),
            { Kind: ToolActivityKind.DirectoryClicked } => (IconName.CommunityTools, line.Count == 1 ? L["{0} click in the directory", 1] : L["{0} clicks in the directory", N(line.Count)]),
            _ => (IconName.Info, line.Kind.ToString())
        };
        return new RanLine(line.Id, icon, words, line.OccurredAt)
        {
            StatusCode = line.RemoteStatusCode,
            IsBad = WhatRan.HasFailed(line) || line.Kind is ToolActivityKind.RateLimited or ToolActivityKind.KeyExpired
        };
    }
}
