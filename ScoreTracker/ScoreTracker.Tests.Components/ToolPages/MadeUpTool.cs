using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Tests.Components.ToolPages;

internal sealed class MadeUpTool
{
    public static readonly DateTimeOffset Now = new(2026, 12, 27, 15, 30, 0, TimeSpan.Zero);
    public static readonly Guid Id = Guid.Parse("7f3d9a52-6c1e-4b08-9d24-5a1c8e60b7f3");
    public static readonly Guid MakerId = Guid.Parse("c5a0f1d8-2b7e-4963-8e15-90d4b3a6c271");

    public static readonly Guid OtherId = Guid.Parse("2d9e4c70-81ab-4f36-b5d2-6e07c3f1a948");

    private readonly List<ToolActivityRecord> _activity = new();
    private readonly List<ApiKeyRecord> _keys = new();
    private int _clicks;
    private bool _isMakerBanned;
    private readonly List<ToolInviteLinkRecord> _links = new();
    private ToolNameRecord[] _others = Array.Empty<ToolNameRecord>();
    private ToolRecord _tool = new(Id, MakerId, "NIGHTJAR", "Arrow Almanac", "What to play next", "https://almanac.example", ToolVisibility.Private, true,
        WebhookMode.None, null, Array.Empty<MixEnum>(), 1116, Now.AddMonths(-4), null, null, null, null, false, false,
        "https://github.com/example/almanac", "example", Now.AddMonths(-4), true, "123456789012345678", "nightjar", ToolKind.Integrated, true, false);

    public MadeUpTool With(Func<ToolRecord, ToolRecord> change)
    {
        _tool = change(_tool);
        return this;
    }

    public MadeUpTool Listed(int clicks = 0)
    {
        _clicks = clicks;
        return With(t => t with { Visibility = ToolVisibility.Public, ApprovedAt = new DateTimeOffset(2026, 9, 3, 12, 0, 0, TimeSpan.Zero) });
    }

    public MadeUpTool TurnedDown(string reason = "The repository is empty.") => With(t => t with { Visibility = ToolVisibility.Rejected, RejectionReason = reason });

    public MadeUpTool WithoutDiscord() => With(t => t with { CanTakePlayers = false, MakerDiscordId = null, MakerDiscordHandle = null, ConnectedPlayers = 0 });

    public MadeUpTool OnlyASite() => With(t => t with { Kind = ToolKind.ListingOnly, Name = "Pad Finder", Url = "https://padfinder.example", ConnectedPlayers = 0, HasKeys = false });

    public MadeUpTool Sending(WebhookMode mode, bool isVerified = true) => With(t => t with
    {
        WebhookMode = mode, WebhookConfigured = true, WebhookUrl = "https://hooks.almanac.example/piu", WebhookUrlVerifiedAt = isVerified ? Now.AddMonths(-2) : null
    });

    public MadeUpTool WhoseMakerIsBanned()
    {
        _isMakerBanned = true;
        return With(t => t with { ConnectedPlayers = 0 });
    }

    public MadeUpTool WithLinks(int links)
    {
        for (var link = 0; link < links; link++) WithLink(Guid.NewGuid());
        return this;
    }

    public MadeUpTool WithLink(Guid code, string? note = null, DateTimeOffset? made = null)
    {
        _links.RemoveAll(link => link.Code == code);
        _links.Add(new ToolInviteLinkRecord(code, note, made ?? Now.AddDays(-9)));
        return this;
    }

    public MadeUpTool WithoutLink(Guid code)
    {
        _links.RemoveAll(link => link.Code == code);
        return this;
    }

    public MadeUpTool WithKey(string name = "production", DateTimeOffset? lastUsed = null, DateTimeOffset? expires = null, string last4 = "9f3e", DateTimeOffset? made = null)
    {
        _keys.Add(new ApiKeyRecord(Guid.NewGuid(), name, last4, made ?? Now.AddMonths(-3), expires, lastUsed, false));
        return this;
    }

    public MadeUpTool WithNewKey(Guid id, string name, string last4, DateTimeOffset? expires)
    {
        _keys.Insert(0, new ApiKeyRecord(id, name, last4, Now, expires, null, false));
        return this;
    }

    public MadeUpTool WithoutKey(Guid id)
    {
        _keys.RemoveAll(key => key.Id == id);
        return this;
    }

    public MadeUpTool BesideMine(string name, ToolVisibility visibility = ToolVisibility.Private)
    {
        _others = new[] { new ToolNameRecord(OtherId, name, visibility) };
        return this;
    }

    public MadeUpTool Ran(ToolActivityKind kind, TimeSpan ago, int count = 1, string? detail = null, int? answered = null, bool isWaiting = false)
    {
        _activity.Add(new ToolActivityRecord(Guid.NewGuid(), kind, Now - ago, null, count, detail, answered, null, null, false) { IsWaiting = isWaiting });
        return this;
    }

    public MadeUpTool Calls(int count, TimeSpan ago, string key = "production") => Ran(ToolActivityKind.KeyUsed, ago, count, key);

    public MadeUpTool Delivered(TimeSpan ago) => Ran(ToolActivityKind.DeliverySucceeded, ago, answered: 200);

    public MadeUpTool TimedOut(TimeSpan ago) => Ran(ToolActivityKind.DeliveryTimedOut, ago);

    public MadeUpTool Answered(int code, TimeSpan ago) => Ran(ToolActivityKind.DeliveryRejected, ago, answered: code);

    public MadeUpTool Waits(TimeSpan ago) => Ran(ToolActivityKind.DeliveryRejected, ago, isWaiting: true);

    public ToolPageRecord Page() => new(_tool, _isMakerBanned, _keys.ToArray(),
        _links.OrderBy(link => link.CreatedAt).ToArray(),
        _activity.OrderByDescending(line => line.OccurredAt).Take(ToolPageRecord.MostActivity).ToArray(), _clicks, _others);
}
