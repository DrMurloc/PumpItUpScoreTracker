using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services.Contracts;

namespace ScoreTracker.Web.Services;

public enum DifficultyGlowKind
{
    None,

    Hard,

    Easy
}

public sealed class DifficultyGlow
{
    public const string SettingKey = "Universal__HideHardmodeMark";

    private readonly Dictionary<MixEnum, Ends> _byMix = new();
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

    public async Task<DifficultyGlowKind> GlowFor(MixEnum mix, Guid chartId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsEnabled(cancellationToken)) return DifficultyGlowKind.None;
        var ends = await EndsFor(mix, cancellationToken);
        return ends.Hard.Contains(chartId) ? DifficultyGlowKind.Hard
            : ends.Easy.Contains(chartId) ? DifficultyGlowKind.Easy
            : DifficultyGlowKind.None;
    }

    private async Task<Ends> EndsFor(MixEnum mix, CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_byMix.TryGetValue(mix, out var cached)) return cached;
            var hard = (await _reader.GetQualifyingCharts(mix, cancellationToken))
                .Select(c => c.ChartId).ToHashSet();
            var easy = (await _reader.GetMostHeldCharts(mix, cancellationToken))
                .Select(c => c.ChartId).ToHashSet();
            var ends = new Ends(hard, easy);
            _byMix[mix] = ends;
            return ends;
        }
        finally
        {
            _lock.Release();
        }
    }

    private sealed record Ends(IReadOnlySet<Guid> Hard, IReadOnlySet<Guid> Easy);
}
