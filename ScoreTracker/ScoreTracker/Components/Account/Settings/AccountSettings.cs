using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using ScoreTracker.Components;

namespace ScoreTracker.Web.Components.Account.Settings;

public static class AccountSettings
{
    private static readonly string[] BackFromSigningIn = { "Linked", "AlreadyLinked", "Conflict" };

    public static readonly IReadOnlyList<SettingGroup> Groups = new SettingGroup[]
    {
        new(l => l["You and other players"], IconName.Communities, new[]
        {
            NameSetting.Setting,
            VisibilitySetting.Setting,
            ToolsSetting.Setting,
            PeersSetting.Setting
        }),
        new(l => l["Your scores"], IconName.Graph, new[]
        {
            ColorsSetting.Setting,
            HardmodeSetting.Setting,
            RiseSetting.Setting,
            DataSetting.Setting
        }),
        new(l => l["Site and account"], IconName.Settings, new[]
        {
            ThemeSetting.Setting,
            LanguageSetting.Setting,
            SignInSetting.Setting,
            ApiSetting.Setting
        })
    };

    private static readonly AccountSetting[] BehindAnother = { UndoSetting.Setting, DeleteSetting.Setting, LeaveSetting.Setting, MergeSetting.Setting, MergedSetting.Setting };

    private static readonly AccountSetting[] All = Groups.SelectMany(group => group.Settings).Concat(BehindAnother).ToArray();

    public static readonly AccountSetting First = All[0];

    public static AccountSetting? Built(string? name)
    {
        return All.FirstOrDefault(setting => setting.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    public static AccountSetting? AskedFor(string query)
    {
        var asked = QueryHelpers.ParseQuery(query);
        if (BackFromSigningIn.Contains(Asked("linkResult")) || Guid.TryParse(Asked("mergeWith"), out _)) return SignInSetting.Setting;

        return Built(Asked("open")) ?? All.FirstOrDefault(setting => setting.Tab != null && setting.Tab.Equals(Asked("tab"), StringComparison.OrdinalIgnoreCase));

        string? Asked(string key) => asked.GetValueOrDefault(key, StringValues.Empty).LastOrDefault();
    }
}
