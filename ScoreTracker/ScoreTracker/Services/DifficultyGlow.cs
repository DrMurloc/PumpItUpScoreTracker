using ScoreTracker.Components;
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

    private readonly Dictionary<MixEnum, DifficultyGlowEnds> _byMix = new();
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
        return (await EndsShownOn(mix, cancellationToken)).KindOf(chartId);
    }

    public async Task<DifficultyGlowEnds> EndsShownOn(MixEnum mix, CancellationToken cancellationToken = default)
    {
        return await IsEnabled(cancellationToken) ? await EndsOn(mix, cancellationToken) : DifficultyGlowEnds.None;
    }

    public async Task<DifficultyGlowEnds> EndsOn(MixEnum mix, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_byMix.TryGetValue(mix, out var cached)) return cached;
            var hard = (await _reader.GetQualifyingCharts(mix, cancellationToken))
                .Select(c => c.ChartId).ToHashSet();
            var easy = (await _reader.GetMostHeldCharts(mix, cancellationToken))
                .Select(c => c.ChartId).ToHashSet();
            var ends = new DifficultyGlowEnds(hard, easy);
            _byMix[mix] = ends;
            return ends;
        }
        finally
        {
            _lock.Release();
        }
    }
}

public sealed record DifficultyGlowEnds(IReadOnlySet<Guid> Hard, IReadOnlySet<Guid> Easy)
{
    public static readonly DifficultyGlowEnds None = new(new HashSet<Guid>(), new HashSet<Guid>());

    public BubbleGlow GlowOf(Guid chartId) => KindOf(chartId) switch
    {
        DifficultyGlowKind.Hard => BubbleGlow.Rare,
        DifficultyGlowKind.Easy => BubbleGlow.Held,
        _ => BubbleGlow.None
    };

    public DifficultyGlowKind KindOf(Guid chartId)
    {
        return Hard.Contains(chartId) ? DifficultyGlowKind.Hard
            : Easy.Contains(chartId) ? DifficultyGlowKind.Easy
            : DifficultyGlowKind.None;
    }
}
