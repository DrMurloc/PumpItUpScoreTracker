using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using ScoreTracker.Components;

namespace ScoreTracker.Web.Components.Account.Settings;

public sealed record AccountSetting(string Name, Func<IStringLocalizer<App>, string> Title)
{
    public required Func<AccountAnswers, IStringLocalizer<App>, string> Answer { get; init; }

    public required RenderFragment<AccountAnswers> Picture { get; init; }

    public Func<AccountAnswers, bool> Warns { get; init; } = _ => false;

    public Type? Part { get; init; }

    public string? Tab { get; init; }

    public string Address => $"/Account?{(Part == null ? $"tab={Tab}" : $"open={Name}")}";
}

public sealed record SettingGroup(Func<IStringLocalizer<App>, string> Name, IconName Icon, IReadOnlyList<AccountSetting> Settings);
