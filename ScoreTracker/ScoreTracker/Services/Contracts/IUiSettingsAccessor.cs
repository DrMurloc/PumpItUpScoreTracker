using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services.Contracts;

public interface IUiSettingsAccessor
{
    const MixEnum DefaultMix = MixEnum.Phoenix2;

    const string MixSettingKey = "Universal__CurrentMix";

    const string SetupCompletedSettingKey = "Universal__SetupCompleted";

    Task<MixEnum> GetSelectedMix(CancellationToken cancellationToken = default);

    Task SetSelectedMix(MixEnum mix, CancellationToken cancellationToken = default);
    Task<string?> GetSetting(string key, CancellationToken cancellationToken = default, Guid? userId = null);
    Task SetSetting(string key, string value, CancellationToken cancellationToken = default);

    Task ClearSetting(string key, CancellationToken cancellationToken = default);
}