using MediatR;
using ScoreTracker.Identity.Contracts.Queries;

namespace ScoreTracker.PlayerProgress.Contracts;

public static class HardmodeOptIn
{
    public const string SettingKey = "Universal__HardmodeOptIn";

    public static bool IsOn(IDictionary<string, string>? settings)
    {
        return settings != null && settings.TryGetValue(SettingKey, out var value) &&
               !string.IsNullOrWhiteSpace(value);
    }

    public static async Task<bool> Read(IMediator mediator, Guid userId, CancellationToken cancellationToken)
    {
        try
        {
            return IsOn(await mediator.Send(new GetUserUiSettingsQuery(userId), cancellationToken));
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }
}
