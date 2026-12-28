using System.Collections.Concurrent;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Infrastructure;

internal sealed class ImportConcurrencyGuard : IImportConcurrencyGuard
{
    public static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(5);

    private const int ConcurrentDeepScans = 2;

    private readonly ConcurrentDictionary<Guid, MixEnum> _running = new();
    private readonly ConcurrentDictionary<(Guid UserId, MixEnum Mix), DateTimeOffset> _lastStarted = new();
    private readonly SemaphoreSlim _deepScans = new(ConcurrentDeepScans, ConcurrentDeepScans);

    public ImportSlot Look(Guid userId, MixEnum mix, DateTimeOffset now)
    {
        if (_running.ContainsKey(userId)) return ImportSlot.AlreadyRunning;
        return _lastStarted.TryGetValue((userId, mix), out var started) && now - started < Cooldown
            ? new ImportSlot(ImportSlotOutcome.CoolingDown, Cooldown - (now - started))
            : ImportSlot.Free;
    }

    public ImportSlot TryBegin(Guid userId, MixEnum mix, DateTimeOffset now, bool cooldownApplies)
    {
        var slot = Look(userId, mix, now);
        if (slot.Outcome == ImportSlotOutcome.AlreadyRunning ||
            cooldownApplies && slot.Outcome == ImportSlotOutcome.CoolingDown) return slot;
        return _running.TryAdd(userId, mix) ? ImportSlot.Taken : ImportSlot.AlreadyRunning;
    }

    public void Started(Guid userId, MixEnum mix, DateTimeOffset at)
    {
        _lastStarted[(userId, mix)] = at;
    }

    public void End(Guid userId)
    {
        _running.TryRemove(userId, out _);
    }

    public bool IsRunning(Guid userId, MixEnum mix)
    {
        return _running.TryGetValue(userId, out var running) && running == mix;
    }

    public bool TryBeginDeepScan()
    {
        return _deepScans.Wait(0);
    }

    public void EndDeepScan()
    {
        try
        {
            _deepScans.Release();
        }
        catch (SemaphoreFullException)
        {
        }
    }
}
