using System.Globalization;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Web.Components.Account.Settings;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class AccountSettingsTests
{
    private static readonly AccountSetting[] All = AccountSettings.Groups.SelectMany(group => group.Settings).ToArray();

    [Fact]
    public void EverySettingHasItsWindowOrATabOfToday()
    {
        Assert.Equal(12, All.Select(setting => setting.Name).Distinct().Count());
        Assert.All(All, setting => Assert.True(setting.Part?.IsAssignableTo(typeof(IComponent)) ?? setting.Tab is "profile" or "signin" or "api" or "peers", setting.Name));
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-020")]
    [InlineData("?open=theme", "theme")]
    [InlineData("?open=LANGUAGE", "language")]
    [InlineData("?open=api", "api")]
    [InlineData("?open=name", "name")]
    [InlineData("?open=visibility", "visibility")]
    [InlineData("?open=Tools", "tools")]
    [InlineData("?open=data", "data")]
    [InlineData("?open=undo", "undo")]
    [InlineData("?open=delete", "delete")]
    [InlineData("?open=leave", "leave")]
    [InlineData("?open=signin", "signin")]
    [InlineData("?open=Merge", "merge")]
    [InlineData("?open=merged", "merged")]
    [InlineData("?tab=SignIn", "signin")]
    [InlineData("?linkResult=Linked", "signin")]
    [InlineData("?linkResult=AlreadyLinked&open=theme", "signin")]
    [InlineData("?tab=api&linkResult=Conflict&mergeWith=4b0c7a1e-59d2-4f7e-9b1a-c2d60e8f3a75", "signin")]
    [InlineData("?mergeWith=4b0c7a1e-59d2-4f7e-9b1a-c2d60e8f3a75", "signin")]
    [InlineData("?linkResult=linked", null)]
    [InlineData("?tab=api", "api")]
    [InlineData("?tab=API", "api")]
    [InlineData("?tab=peers", "peers")]
    [InlineData("", null)]
    [InlineData("?open=nonsense", null)]
    [InlineData("?tab=settings", null)]
    [InlineData("?linkResult=Failed", null)]
    [InlineData("?mergeWith=nobody", null)]
    public void AnAddressOpensItsSettingOrTheList(string query, string? opens)
    {
        Assert.False(AccountSettings.HasPageOfToday(query, out var setting));
        Assert.Equal(opens, setting?.Name);
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-020")]
    [InlineData("?tab=profile")]
    [InlineData("?tab=Profile&open=nonsense")]
    public void AnAddressOfASettingWithoutAWindowKeepsItsTab(string query)
    {
        Assert.True(AccountSettings.HasPageOfToday(query, out var setting));
        Assert.Null(setting);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-020")]
    public void ASettingBehindAnotherHasAnAddressAndStandsInTheOthersRow()
    {
        var undo = AccountSettings.Built("undo")!;

        Assert.Equal(("/Account?open=undo", "data"), (undo.Address, undo.Row.Name));
        Assert.DoesNotContain(undo, All);
        Assert.Equal(("delete", "data"), (AccountSettings.Built("leave")!.Under!.Name, AccountSettings.Built("leave")!.Row.Name));
        Assert.All(All, setting => Assert.Same(setting, setting.Row));
    }

    [Theory]
    [InlineData("en-US", "XX, Phoenix")]
    [InlineData("ja-JP", "XX、Phoenix")]
    public void AListIsWrittenAsItsLanguageWritesOne(string culture, string written)
    {
        var before = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo(culture);
            Assert.Equal(written, InWords.ListOf("XX", "Phoenix"));
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }
}
