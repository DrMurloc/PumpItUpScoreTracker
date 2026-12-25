using MediatR;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Identity.Application;

internal sealed class SaveUserUiSettingHandler : IRequestHandler<SaveUserUiSettingCommand>
{
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IUserRepository _users;

    public SaveUserUiSettingHandler(IUserRepository users, ICurrentUserAccessor currentUser)
    {
        _users = users;
        _currentUser = currentUser;
    }

    public async Task Handle(SaveUserUiSettingCommand request, CancellationToken cancellationToken)
    {
        await _users.SaveUserUiSetting(_currentUser.User.Id, request.SettingName, request.NewValue, cancellationToken);
    }
}