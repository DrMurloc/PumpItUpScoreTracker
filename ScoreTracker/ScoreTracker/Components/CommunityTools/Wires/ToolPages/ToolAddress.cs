namespace ScoreTracker.Web.Components.CommunityTools.Wires.ToolPages;

public sealed record ToolAddress(Guid ToolId, ToolPart Part = ToolPart.Overview, string? Fragment = null)
{
    public const string List = "/Developers";
    public const string AnotherTool = "/Developers?new";
    public const string Failed = "failed";

    private const string DirectoryFragment = "directory";
    private const string SharingWithAllFragment = "all";

    public static ToolAddress? Read(string address)
    {
        var at = new Uri(address);
        var steps = at.AbsolutePath.Trim('/').Split('/');
        if (steps.Length is not (2 or 3) || !$"/{steps[0]}".Equals(List, StringComparison.OrdinalIgnoreCase)
            || !Guid.TryParse(steps[1], out var toolId)) return null;

        var fragment = at.Fragment.Length > 1 ? at.Fragment[1..] : null;
        var section = steps.Length == 3 ? steps[2].ToLowerInvariant() : "";
        return (section, fragment) switch
        {
            ("", DirectoryFragment) => new ToolAddress(toolId, ToolPart.Directory),
            ("", _) => new ToolAddress(toolId),
            ("players", SharingWithAllFragment) => new ToolAddress(toolId, ToolPart.SharingWithAll),
            ("players", _) => new ToolAddress(toolId, ToolPart.InviteLinks),
            ("insights", _) => new ToolAddress(toolId, ToolPart.WhatRan),
            ("api", _) => new ToolAddress(toolId, ToolPart.Keys, fragment),
            ("webhooks", _) => new ToolAddress(toolId, ToolPart.Deliveries, fragment),
            ("code", _) => new ToolAddress(toolId, ToolPart.Code),
            _ => null
        };
    }

    public ToolAddress At(ToolPart part, string? fragment = null) => new(ToolId, part, fragment);

    public ToolAddress SamePartOf(Guid toolId) => new(toolId, Part);

    public override string ToString() => $"{List}/{ToolId}" + Part switch
    {
        ToolPart.Directory => $"#{DirectoryFragment}",
        ToolPart.SharingWithAll => $"/players#{SharingWithAllFragment}",
        ToolPart.InviteLinks => "/players",
        ToolPart.WhatRan => "/insights",
        ToolPart.Keys => $"/api{End}",
        ToolPart.Deliveries => $"/webhooks{End}",
        ToolPart.Code => "/code",
        _ => ""
    };

    private string End => Fragment == null ? "" : $"#{Fragment}";
}
