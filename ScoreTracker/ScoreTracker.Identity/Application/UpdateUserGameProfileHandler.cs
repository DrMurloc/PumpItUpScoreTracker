using MediatR;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Commands;

namespace ScoreTracker.Identity.Application;

internal sealed class UpdateUserGameProfileHandler : IRequestHandler<UpdateUserGameProfileCommand>
{
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IMediator _mediator;
    private readonly IUserRepository _users;

    public UpdateUserGameProfileHandler(ICurrentUserAccessor currentUser, IUserRepository users, IMediator mediator)
    {
        _currentUser = currentUser;
        _users = users;
        _mediator = mediator;
    }

    public async Task Handle(UpdateUserGameProfileCommand request, CancellationToken cancellationToken)
    {
        var user = await _users.GetUser(_currentUser.User.Id, cancellationToken)
                   ?? throw new UserNotFoundException(_currentUser.User.Id);

        var imported = request.AvatarUrl ?? user.ImportedProfileImage;
        var shown = user.AvatarIsPinned ? user.ProfileImage : request.AvatarUrl ?? user.ProfileImage;

        await _users.SaveUser(
            user with
            {
                GameTag = request.GameTag,
                ProfileImage = shown,
                ImportedProfileImage = imported
            },
            cancellationToken);

        if (request.AvatarUrl != null)
            await _mediator.Send(new SaveUserUiSettingCommand("ProfileImage", shown.ToString()),
                cancellationToken);
    }
}
