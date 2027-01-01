using ScoreTracker.Operations.Contracts;

namespace ScoreTracker.Web.Pages.Admin.Parts;

public sealed record AzureAnswer(bool HasCome, TelemetryRecord? Telemetry)
{
    public static readonly AzureAnswer IsAsked = new(false, null);

    public static readonly AzureAnswer Nothing = new(true, null);

    public bool IsSilent => HasCome && Telemetry == null;

    public bool IsSilentOnErrors => HasCome && Telemetry?.Logged == null;

    public AzureAnswer At(DateTimeOffset now) => Telemetry?.HoldsTheLastHour(now) == false ? Nothing : this;
}
