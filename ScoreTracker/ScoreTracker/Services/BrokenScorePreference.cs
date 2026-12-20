using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services.Contracts;

namespace ScoreTracker.Web.Services;

public sealed class BrokenScorePreference
{
    public const string SettingKey = "Universal__RecordBrokenAsBest";

    private readonly IUiSettingsAccessor _uiSettings;

    public BrokenScorePreference(IUiSettingsAccessor uiSettings)
    {
        _uiSettings = uiSettings;
    }

    public static bool DefaultFor(MixEnum mix)
    {
        return mix == MixEnum.Phoenix2;
    }

    public async Task<bool?> GetChoice(CancellationToken cancellationToken = default)
    {
        var stored = await _uiSettings.GetSetting(SettingKey, cancellationToken);
        return bool.TryParse(stored, out var choice) ? choice : null;
    }

    public async Task<bool> AppliesTo(MixEnum mix, CancellationToken cancellationToken = default)
    {
        return await GetChoice(cancellationToken) ?? DefaultFor(mix);
    }

    public Task Choose(bool recordBroken, CancellationToken cancellationToken = default)
    {
        return _uiSettings.SetSetting(SettingKey, recordBroken.ToString(), cancellationToken);
    }

    public Task FollowTheMix(CancellationToken cancellationToken = default)
    {
        return _uiSettings.ClearSetting(SettingKey, cancellationToken);
    }

    public Task Set(bool? choice, CancellationToken cancellationToken = default)
    {
        return choice == null ? FollowTheMix(cancellationToken) : Choose(choice.Value, cancellationToken);
    }
}
