using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Web.Services.Contracts;

namespace ScoreTracker.Web.Services.Theming;

public sealed class ScoreColorPreferences(IUiSettingsAccessor settings, ICurrentUserAccessor currentUser)
{
    private Task<Loaded>? _load;

    public async Task<ScoreColorSettings> GetColors() => (await Load()).Colors;

    public async Task<PeerSourceSelection> GetSources() => (await Load()).Sources;

    public async Task Save(ScoreColorSettings colors, PeerSourceSelection sources)
    {
        await settings.SetSetting(ScoreColorSettings.SettingKey, colors.Serialize());
        await settings.SetSetting(PeerSourceSelection.SettingKey, sources.Serialize());
        _load = Task.FromResult(new Loaded(colors, sources));
    }

    private sealed record Loaded(ScoreColorSettings Colors, PeerSourceSelection Sources);

    private Task<Loaded> Load()
    {
        return _load ??= ReadAsync();
    }

    private async Task<Loaded> ReadAsync()
    {
        if (!currentUser.IsLoggedIn) return new Loaded(ScoreColorSettings.Default, PeerSourceSelection.Default);
        var colors = ScoreColorSettings.Parse(await settings.GetSetting(ScoreColorSettings.SettingKey));
        var sources = PeerSourceSelection.Parse(await settings.GetSetting(PeerSourceSelection.SettingKey));
        return new Loaded(colors, sources);
    }
}
