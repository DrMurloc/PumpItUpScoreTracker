using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services.UiNotifications;

public interface IUiNotificationHub
{
    IDisposable Subscribe<T>(string topic, Func<T, Task> handler);

    Task PublishAsync<T>(string topic, T message);
}

public sealed record ImportCredentialChanged(Guid UserId);

public sealed record ImportStarted(Guid UserId, MixEnum Mix);

public sealed record AdminNewsChanged;

public static class UiTopics
{
    public static string User(Guid userId) => $"user:{userId:N}";

    public const string Draws = "draws";

    public const string Runs = "runs";

    public const string AdminNews = "admin-news";

    public const string NewPatch = "new-patch";

    public const string StepCharts = "step-charts";

    public static string Draw(Guid slug) => $"draw:{slug:N}";

    public static string Tournament(Guid tournamentId) => $"tournament:{tournamentId:N}";
}
