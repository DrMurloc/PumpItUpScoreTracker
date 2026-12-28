using ScoreTracker.Components;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services.Contracts;

namespace ScoreTracker.Web.Services;

public sealed class DifficultyGlow : IBubbleGlows
{
    public const string SettingKey = "Universal__HideHardmodeMark";

    private readonly Dictionary<MixEnum, GlowingCharts> _byMix = new();
    private readonly ICurrentUserAccessor _currentUser;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly IHardmodeChartReader _reader;
    private readonly IUiSettingsAccessor _settings;
    private bool? _enabled;

    public DifficultyGlow(IHardmodeChartReader reader, IUiSettingsAccessor settings,
        ICurrentUserAccessor currentUser)
    {
        _reader = reader;
        _settings = settings;
        _currentUser = currentUser;
    }

    public async Task<bool> IsEnabled(CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsLoggedIn) return true;
        await _lock.WaitAsync(cancellationToken);
        try
        {
            return _enabled ??= await _settings.GetSetting(SettingKey, cancellationToken) is null;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask<BubbleGlow> Of(MixEnum mix, Guid chart) => (await EndsShownOn(mix)).Of(chart);

    public async Task<GlowingCharts> EndsShownOn(MixEnum mix, CancellationToken cancellationToken = default)
    {
        return await IsEnabled(cancellationToken) ? await EndsOn(mix, cancellationToken) : GlowingCharts.None;
    }

    public async Task<GlowingCharts> EndsOn(MixEnum mix, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_byMix.TryGetValue(mix, out var cached)) return cached;
            var hard = (await _reader.GetQualifyingCharts(mix, cancellationToken))
                .Select(c => c.ChartId).ToHashSet();
            var easy = (await _reader.GetMostHeldCharts(mix, cancellationToken))
                .Select(c => c.ChartId).ToHashSet();
            var ends = new GlowingCharts(hard, easy);
            _byMix[mix] = ends;
            return ends;
        }
        finally
        {
            _lock.Release();
        }
    }
}
