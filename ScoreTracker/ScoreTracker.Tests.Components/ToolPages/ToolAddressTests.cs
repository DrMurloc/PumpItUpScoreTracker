using ScoreTracker.Web.Components.CommunityTools.Wires.ToolPages;
using Xunit;

namespace ScoreTracker.Tests.Components.ToolPages;

public sealed class ToolAddressTests
{
    private const string Tool = "7f3d9a52-6c1e-4b08-9d24-5a1c8e60b7f3";

    [Theory]
    [Trait("Verifies", "CONSOLE-011")]
    [InlineData("", ToolPart.Overview)]
    [InlineData("#directory", ToolPart.Directory)]
    [InlineData("/players#all", ToolPart.SharingWithAll)]
    [InlineData("/players", ToolPart.InviteLinks)]
    [InlineData("/insights", ToolPart.WhatRan)]
    [InlineData("/api", ToolPart.Keys)]
    [InlineData("/api#c5a0f1d8-2b7e-4963-8e15-90d4b3a6c271", ToolPart.Keys, "c5a0f1d8-2b7e-4963-8e15-90d4b3a6c271")]
    [InlineData("/webhooks", ToolPart.Deliveries)]
    [InlineData("/webhooks#failed", ToolPart.Deliveries, "failed")]
    [InlineData("/code", ToolPart.Code)]
    public void EveryPartHasAnAddressOfItsOwnAndIsReadFromIt(string end, ToolPart part, string? fragment = null)
    {
        var address = new ToolAddress(Guid.Parse(Tool), part, fragment);

        Assert.Equal($"/Developers/{Tool}{end}", address.ToString());
        Assert.Equal(address, ToolAddress.Read($"https://site.example/Developers/{Tool}{end}"));
        Assert.Equal(address, ToolAddress.Read($"https://site.example/developers/{Tool.ToUpperInvariant()}{end}"));
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-028")]
    [InlineData("?new#directory", ToolPart.Directory)]
    [InlineData("/players?new", ToolPart.InviteLinks)]
    [InlineData("/api?new", ToolPart.Keys)]
    [InlineData("/webhooks?new", ToolPart.Deliveries)]
    public void ANewToolsAddressSaysThatItLeadsOnAndALineOfItDoesNot(string end, ToolPart part)
    {
        var address = new ToolAddress(Guid.Parse(Tool), part) { LeadsOn = true };

        Assert.Equal($"/Developers/{Tool}{end}", address.ToString());
        Assert.Equal(address, ToolAddress.Read($"https://site.example/Developers/{Tool}{end}"));
        Assert.False(address.At(part).LeadsOn);
        Assert.False(ToolAddress.Read($"https://site.example{address.At(part)}")!.LeadsOn);
    }

    [Fact]
    public void HowAnAddressIsWrittenMakesNoDifference()
    {
        Assert.Equal(ToolPart.WhatRan, ToolAddress.Read($"https://site.example/Developers/{Tool}/Insights/?new")!.Part);
    }

    [Theory]
    [InlineData("/Developers")]
    [InlineData("/Developers/not-a-tool")]
    [InlineData($"/Developers/{Tool}/guide")]
    [InlineData($"/CommunityTools/{Tool}")]
    [InlineData($"/Developers/{Tool}/api/more")]
    public void AnotherAddressIsNoPartOfATool(string address)
    {
        Assert.Null(ToolAddress.Read($"https://site.example{address}"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-011")]
    public void AnotherToolIsOpenedAtTheSameLineWithoutAKeyOfThisOne()
    {
        var (here, other) = (Guid.Parse(Tool), Guid.NewGuid());

        Assert.Equal($"/Developers/{other}/api", new ToolAddress(here, ToolPart.Keys, "c5a0f1d8-2b7e-4963-8e15-90d4b3a6c271").SamePartOf(other).ToString());
        Assert.Equal($"/Developers/{other}#directory", new ToolAddress(here, ToolPart.Directory).SamePartOf(other).ToString());
    }
}
