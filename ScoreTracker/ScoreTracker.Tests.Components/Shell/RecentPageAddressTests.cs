using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Bunit;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services.Navigation;
using Xunit;

namespace ScoreTracker.Tests.Components.Shell;

public sealed class RecentPageAddressTests : PanelTestBase
{
    private const string Friday = "77777777-7777-7777-7777-777777777777";

    private async Task<string?> HereAsync(string address, MixEnum mix = MixEnum.Phoenix2, bool isSignedIn = true)
    {
        return (await BuildAsync(mix, isSignedIn, address, tournaments: new[]
        {
            Tournament("Friday Bracket", id: Guid.Parse(Friday)), Tournament("Elsewhere Open", link: "https://example.test/open")
        })).Here;
    }

    [Theory]
    [InlineData("/Titles", "titles")]
    [InlineData("/titles/", "titles")]
    [InlineData("/Pumbility/Breakdown", "pumbility-pumbility-breakdown")]
    [InlineData("/Account?tab=api", "account-api")]
    [InlineData("/Communities?from=a-friend", "communities")]
    [InlineData("/PlayerRankings", "official-leaderboards-rankings")]
    [InlineData("/PumbilityCalculator/phoenix", "pumbility-calculator")]
    [InlineData("/Player/66666666-6666-6666-6666-666666666666", "your-page")]
    [InlineData("/Player/66666666-6666-6666-6666-666666666666/Sessions", "my-sessions")]
    [InlineData("/Tournament/" + Friday + "/Qualifiers", "tournament:" + Friday)]
    [InlineData("/Community/Leaderboard?CommunityName=Example%20Crew", "community:Example Crew")]
    [InlineData("/community/leaderboard?communityname=Example+Crew&sort=1", "community:Example Crew")]
    [InlineData("/TierLists/Double/22", "d22")]
    [InlineData("/tierlists/single/21/?TierListType=Pass", "s21")]
    [InlineData("/TierLists/CoOp/3", "c3")]
    [InlineData("/TierLists/Double/22/Breakdown?Lens=Score", "tier-lists-personalized-breakdown")]
    [InlineData("/TierLists?TierListType=Pass", "tier-lists-pass-difficulty")]
    [Trait("Verifies", "RECENT-003")]
    public async Task ThePageSaysWhichPageCommunityOrFolderItIs(string address, string id)
    {
        Assert.Equal(id, await HereAsync(address));
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Home")]
    [InlineData("/TierLists")]
    [InlineData("/TierLists/Triple/22")]
    [InlineData("/TierLists/Double/-1")]
    [Trait("Verifies", "RECENT-003")]
    public async Task HomeAndTheTierListsWithoutAFolderAreNothing(string address)
    {
        Assert.Null(await HereAsync(address));
    }

    [Theory]
    [InlineData("/Charts/phoenix-2/gargoyle/d22")]
    [InlineData("/Player/11111111-1111-1111-1111-111111111111")]
    [InlineData("/Player/11111111-1111-1111-1111-111111111111/Sessions")]
    [InlineData("/Player/11111111-1111-1111-1111-111111111111/PhoenixRecap")]
    [InlineData("/Player/Me")]
    [InlineData("/Login")]
    [InlineData("/Login?returnUrl=%2FTitles")]
    [InlineData("/PiuGameLogin")]
    [InlineData("/Welcome")]
    [InlineData("/Setup")]
    [InlineData("/Logout")]
    [InlineData("/Communities/Invite/3f1a5a1e-0000-0000-0000-000000000000")]
    [InlineData("/CommunityTools/Invite/3f1a5a1e-0000-0000-0000-000000000000")]
    [InlineData("/Rivals/Invite/ABC123")]
    [InlineData("/Tournament/Join/3f1a5a1e-0000-0000-0000-000000000000")]
    [InlineData("/Tournament/" + Friday + "/Qualifiers/Admin")]
    [InlineData("/Tournament/11111111-1111-1111-1111-111111111111/Qualifiers")]
    [InlineData("/Randomizer/Live/3f1a5a1e-0000-0000-0000-000000000000")]
    [InlineData("/Randomizer/Settings/3f1a5a1e-0000-0000-0000-000000000000")]
    [InlineData("/Community/Members?CommunityName=Example%20Crew")]
    [InlineData("/Community/Discord?CommunityName=Example%20Crew")]
    [InlineData("/Community/Leaderboard")]
    [InlineData("/Developers/3f1a5a1e-0000-0000-0000-000000000000/code")]
    [InlineData("/Admin")]
    [InlineData("/Admin/Toggles")]
    [InlineData("/Admin/Ratings")]
    [InlineData("/Admin/Ratings/rollup-season-stats")]
    [InlineData("/not-found")]
    [InlineData("/Error")]
    [InlineData("/nothing-here")]
    [Trait("Verifies", "RECENT-005")]
    public async Task NoneOfTheseIsAPageToGoBackTo(string address)
    {
        Assert.Null(await HereAsync(address));
        Assert.Null(await HereAsync(address, isSignedIn: false));
    }

    [Fact]
    [Trait("Verifies", "RECENT-005")]
    public async Task ASecretInAnAddressIsNotInWhatThePageSays()
    {
        Assert.Equal("communities", await HereAsync("/Communities?invite=3f1a5a1e"));
        Assert.Null(await HereAsync("/Player/66666666-6666-6666-6666-666666666666", isSignedIn: false));
    }

    [Theory]
    [InlineData("/TierLists", "tier-lists")]
    [InlineData("/TierLists/Double/22", null)]
    [Trait("Verifies", "RECENT-004")]
    public async Task AnOlderMixHasTheTierListsAndNoFolder(string address, string? id)
    {
        Assert.Equal(id, await HereAsync(address, MixEnum.XX));
        Assert.False((await BuildAsync(MixEnum.XX, address: address)).Facts.HasFolders);
        Assert.True((await BuildAsync(MixEnum.Rise)).Facts.HasFolders);
    }

    [Theory]
    [InlineData("/Leaderboards", FeatureState.Live, "piu-scores-leaderboards-overview")]
    [InlineData("/Leaderboards", FeatureState.SemiDark, null)]
    [InlineData("/Leaderboards", FeatureState.Dark, null)]
    [InlineData("/Community/Leaderboard?CommunityName=World", FeatureState.Live, null)]
    [InlineData("/Community/Leaderboard?CommunityName=world", FeatureState.Dark, "communities-world")]
    [Trait("Verifies", "RECENT-005")]
    [Trait("Verifies", "TOGGLE-002")]
    public async Task APageThatIsHiddenFromTheViewerDoesNotSayWhichItIs(string address, FeatureState leaderboards, string? id)
    {
        Toggles.Set(FeatureToggle.Leaderboards, leaderboards);

        Assert.Equal(id, await HereAsync(address));
    }

    [Theory]
    [InlineData("/Pumbility", MixEnum.XX)]
    [InlineData("/OfficialLeaderboards", MixEnum.Rise)]
    [InlineData("/Player/66666666-6666-6666-6666-666666666666/PhoenixRecap", MixEnum.Phoenix)]
    [Trait("Verifies", "RECENT-005")]
    public async Task APageTheViewerIsNotOfferedIsNotKept(string address, MixEnum mix)
    {
        Assert.Null(await HereAsync(address, mix));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "RECENT-008")]
    public async Task ThePanelSaysWhereYouAreAndWhoseListItIs(bool isSignedIn)
    {
        var model = await BuildAsync(isSignedIn: isSignedIn, address: "/Titles");

        var answers = RenderComponent<PanelBar>(p => p.Add(b => b.Model, model)).Find("[data-panel=answers]");

        Assert.Equal("titles", answers.GetAttribute("data-here"));
        var viewer = JsonDocument.Parse(answers.GetAttribute("data-known")!).RootElement.GetProperty("viewer");
        Assert.Equal(isSignedIn ? PlayerSix.Id.ToString() : null, viewer.GetString());
    }

    [Fact]
    [Trait("Verifies", "RECENT-003")]
    public void NoPagesIdReadsAsAFolder()
    {
        Assert.DoesNotContain(Destinations.All, d => d.Id.Length < 5 && d.Id[1..].All(char.IsAsciiDigit));
    }
}
