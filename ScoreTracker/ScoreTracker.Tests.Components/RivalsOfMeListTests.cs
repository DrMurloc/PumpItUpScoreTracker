using System;
using System.Collections.Generic;
using System.Linq;
using Bunit;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Web.Components.Rivals;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RivalsOfMeListTests : ComponentTestBase
{
    private const string AddLabel = "Add as rival";

    private static readonly Guid PublicStranger = Guid.NewGuid();

    private static RivalOfMeRecord Rival(Guid userId, string name, bool isPublic = true,
        bool sharesCommunity = false, bool isMutual = false) =>
        new(Guid.NewGuid(), userId, name, new Uri("https://piu.test/avatar.png"), isPublic,
            sharesCommunity, isMutual, DateTimeOffset.Parse("2026-07-01T00:00:00Z"));

    private IRenderedComponent<RivalsOfMeList> Render(IReadOnlyList<RivalOfMeRecord> rivals,
        Action<RivalOfMeRecord>? onAdd = null) =>
        RenderComponent<RivalsOfMeList>(p => p
            .Add(c => c.Rivals, rivals)
            .Add(c => c.Blocked, Array.Empty<BlockedPlayerRecord>())
            .Add(c => c.OnAdd, onAdd ?? (_ => { })));

    private static IEnumerable<string> ButtonLabels(IRenderedComponent<RivalsOfMeList> cut) =>
        cut.FindAll("button").Select(b => b.TextContent.Trim());

    [Fact]
    [Trait("Verifies", "RIVAL-009")]
    public void APublicPlayerWhoRivalsYouCanBeRivalledBackFromTheRow()
    {
        var cut = Render(new[] { Rival(PublicStranger, "ALICE") });

        Assert.Contains(AddLabel, ButtonLabels(cut));
    }

    [Fact]
    public void AddingBackHandsTheWholeRowUpSoTheCallerCanNameThePlayer()
    {
        RivalOfMeRecord? added = null;
        var cut = Render(new[] { Rival(PublicStranger, "ALICE") }, r => added = r);

        cut.FindAll("button").First(b => b.TextContent.Trim() == AddLabel).Click();

        Assert.Equal(PublicStranger, added?.UserId);
    }

    [Fact]
    [Trait("Verifies", "RIVAL-009")]
    public void SomebodyYouAlreadyRivalIsNotOfferedAgain()
    {
        var cut = Render(new[] { Rival(PublicStranger, "ALICE", isMutual: true) });

        Assert.DoesNotContain(AddLabel, ButtonLabels(cut));
    }

    [Fact]
    [Trait("Verifies", "RIVAL-008")]
    [Trait("Verifies", "RIVAL-009")]
    public void APrivateStrangerIsListedButNotOffered()
    {
        var cut = Render(new[] { Rival(Guid.NewGuid(), "GHOSTLY", false) });

        Assert.Contains("GHOSTLY", cut.Markup);
        Assert.DoesNotContain(AddLabel, ButtonLabels(cut));
    }

    [Fact]
    [Trait("Verifies", "RIVAL-009")]
    public void APrivateClubmateIsOffered()
    {
        var cut = Render(new[] { Rival(Guid.NewGuid(), "CLUBMATE", false, true) });

        Assert.Contains(AddLabel, ButtonLabels(cut));
    }

    [Fact]
    [Trait("Verifies", "RIVAL-008")]
    public void EveryRowKeepsRemoveAndBlock()
    {
        var cut = Render(new[]
        {
            Rival(PublicStranger, "ALICE"),
            Rival(Guid.NewGuid(), "GHOSTLY", false),
            Rival(Guid.NewGuid(), "MUTUAL", isMutual: true)
        });

        var labels = ButtonLabels(cut).ToArray();
        Assert.Equal(3, labels.Count(l => l == "Remove"));
        Assert.Equal(3, labels.Count(l => l == "Block"));
    }
}
