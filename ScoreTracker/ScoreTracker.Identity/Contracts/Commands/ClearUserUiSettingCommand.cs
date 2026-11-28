using MediatR;

namespace ScoreTracker.Identity.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record ClearUserUiSettingCommand(string SettingName) : IRequest
{
}
