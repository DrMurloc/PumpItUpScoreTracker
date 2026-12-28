using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Domain;

internal interface IImportConcurrencyGuard
{
    ImportSlot Look(Guid userId, MixEnum mix, DateTimeOffset now);

    ImportSlot TryBegin(Guid userId, MixEnum mix, DateTimeOffset now, bool cooldownApplies);

    void Started(Guid userId, MixEnum mix, DateTimeOffset at);

    void End(Guid userId);

    bool IsRunning(Guid userId, MixEnum mix);

    bool TryBeginDeepScan();

    void EndDeepScan();
}

internal readonly record struct ImportSlot(ImportSlotOutcome Outcome, TimeSpan RetryAfter = default)
{
    public static readonly ImportSlot Free = new(ImportSlotOutcome.Free);
    public static readonly ImportSlot Taken = new(ImportSlotOutcome.Taken);
    public static readonly ImportSlot AlreadyRunning = new(ImportSlotOutcome.AlreadyRunning);
}

internal enum ImportSlotOutcome
{
    Taken = 0,
    AlreadyRunning,
    CoolingDown,
    Free
}
