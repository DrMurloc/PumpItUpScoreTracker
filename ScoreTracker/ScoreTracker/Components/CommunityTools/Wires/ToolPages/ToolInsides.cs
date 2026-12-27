namespace ScoreTracker.Web.Components.CommunityTools.Wires.ToolPages;

public static class ToolInsides
{
    private static readonly IReadOnlyDictionary<ToolPart, Type> Built = new Dictionary<ToolPart, Type>
    {
        [ToolPart.Overview] = typeof(WhatRanInside),
        [ToolPart.WhatRan] = typeof(WhatRanInside),
        [ToolPart.Directory] = typeof(DirectoryInside),
        [ToolPart.SharingWithAll] = typeof(PlayersInside),
        [ToolPart.InviteLinks] = typeof(PlayersInside),
        [ToolPart.Deliveries] = typeof(DeliveriesInside),
        [ToolPart.Keys] = typeof(KeysInside),
        [ToolPart.Code] = typeof(CodeInside)
    };

    public static Type Of(ToolPart part) => Built[part];

    public static string[] AddressesOf(Guid toolId) => Built.Keys.Select(part => new ToolAddress(toolId, part).ToString()).ToArray();
}
