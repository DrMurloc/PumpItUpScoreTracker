using ScoreTracker.CommunityTools.Contracts;

namespace ScoreTracker.Web.Components.CommunityTools.Wires;

public enum ToolStanding
{
    Unconnected,
    Connected,
    Shared,
    Blocked,
    Disconnected,
    LostWithTheSwitch
}

public sealed record ToolLine(ToolOnMyPage Tool, ToolStanding Standing)
{
    public bool IsOn => Standing is ToolStanding.Connected or ToolStanding.Shared;

    public bool HasSwitch => IsOn || Standing == ToolStanding.Blocked;

    public bool IsOnlyASite => Tool.Listing?.Kind == ToolKind.ListingOnly;
}

public sealed class ToolLists
{
    private const int MostAtFirst = 10;
    private const int ShownOfMore = 8;

    private readonly Dictionary<Guid, ToolOnMyPage> _switchedOff = [];
    private readonly Dictionary<Guid, ToolOnMyPage> _putBack = [];

    private IReadOnlyList<ToolOnMyPage> _lost = [];

    public ToolLists(MyCommunityTools answer)
    {
        Learn(answer);
    }

    public MyCommunityTools Answer { get; private set; } = null!;

    public bool IsSharing { get; private set; }

    public IReadOnlyList<ToolLine> Connected { get; private set; } = [];

    public IReadOnlyList<ToolLine> Shared { get; private set; } = [];

    public IReadOnlyList<ToolLine> More { get; private set; } = [];

    public bool ShowsAll { get; set; }

    public IEnumerable<ToolLine> SharedShown => ShowsAll || Shared.Count <= MostAtFirst ? Shared : Shared.Take(ShownOfMore);

    public int SharedLeft => Shared.Count - SharedShown.Count();

    public int ReadThroughTheSwitch => Shared.Count(line => line.IsOn);

    public bool IsNoneLeft => Answer.Others.Count == 0 && Answer.ReadingMe.Any(tool => tool.Listing != null);

    public bool IsNoneListed => Answer.Others.Count == 0 && !IsNoneLeft;

    public ToolOnMyPage? Reading(Guid id) => Answer.ReadingMe.FirstOrDefault(tool => tool.Id == id) ?? _putBack.GetValueOrDefault(id);

    public ToolOnMyPage? SwitchedOff(Guid id) => _switchedOff.GetValueOrDefault(id);

    public void SwitchOff(ToolOnMyPage tool) => _switchedOff[tool.Id] = tool;

    public void PutBack(ToolOnMyPage tool)
    {
        _switchedOff.Remove(tool.Id);
        _putBack[tool.Id] = tool;
    }

    public void TurnSharing(bool on)
    {
        IsSharing = on;
        _lost = on ? [] : Answer.ReadingMe.Where(tool => tool.ConnectedAt == null).ToArray();
    }

    public void Learn(MyCommunityTools answer)
    {
        (Answer, IsSharing) = (answer, answer.SharesWithAllTools);
        _putBack.Clear();
        var reading = answer.ReadingMe.Select(tool => tool.Id).ToHashSet();
        var off = _switchedOff.Values.Where(tool => !reading.Contains(tool.Id)).ToArray();
        var lost = answer.SharesWithAllTools ? [] : _lost.Where(tool => !reading.Contains(tool.Id) && !_switchedOff.ContainsKey(tool.Id)).ToArray();
        var blocked = answer.SharesWithAllTools ? ToolStanding.Blocked : ToolStanding.LostWithTheSwitch;

        Connected = answer.ReadingMe.Where(tool => tool.ConnectedAt != null).Select(tool => new ToolLine(tool, ToolStanding.Connected))
            .Concat(off.Where(tool => tool.ConnectedAt != null).Select(tool => new ToolLine(tool, ToolStanding.Disconnected)))
            .OrderBy(line => line.Tool.Name, StringComparer.OrdinalIgnoreCase).ToArray();
        Shared = answer.ReadingMe.Where(tool => tool.ConnectedAt == null).Select(tool => new ToolLine(tool, ToolStanding.Shared))
            .Concat(off.Where(tool => tool.ConnectedAt == null).Select(tool => new ToolLine(tool, blocked)))
            .Concat(lost.Select(tool => new ToolLine(tool, ToolStanding.LostWithTheSwitch)))
            .OrderBy(line => line.Tool.Listing == null).ThenBy(line => line.Tool.Name, StringComparer.OrdinalIgnoreCase).ToArray();
        var above = Connected.Concat(Shared).Select(line => line.Tool.Id).ToHashSet();
        More = answer.Others.Where(tool => !above.Contains(tool.Id)).Select(tool => new ToolLine(tool, ToolStanding.Unconnected)).ToArray();
    }
}
