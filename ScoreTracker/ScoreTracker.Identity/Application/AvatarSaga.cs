using MediatR;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Identity.Application;

internal sealed class AvatarSaga :
    IRequestHandler<PinAvatarCommand>,
    IRequestHandler<UnpinAvatarCommand>,
    IRequestHandler<GetMyAvatarQuery, MyAvatarRecord>
{
    private const string AllowedPrefix = "https://piuimages.arroweclip.se/avatars/";

    private readonly ICurrentUserAccessor _currentUser;
    private readonly IMediator _mediator;
    private readonly IUserRepository _users;

    public AvatarSaga(ICurrentUserAccessor currentUser, IUserRepository users, IMediator mediator)
    {
        _currentUser = currentUser;
        _users = users;
        _mediator = mediator;
    }

    public async Task Handle(PinAvatarCommand request, CancellationToken cancellationToken)
    {
        if (!IsAllowed(request.ImageUrl)) throw new InvalidAvatarException();

        var user = await Current(cancellationToken);
        await Show(user with { ProfileImage = request.ImageUrl, AvatarIsPinned = true },
            cancellationToken);
    }

    public async Task Handle(UnpinAvatarCommand request, CancellationToken cancellationToken)
    {
        var user = await Current(cancellationToken);

        var restored = user.ImportedProfileImage ?? user.ProfileImage;
        await Show(user with { ProfileImage = restored, AvatarIsPinned = false }, cancellationToken);
    }

    public async Task<MyAvatarRecord> Handle(GetMyAvatarQuery request, CancellationToken cancellationToken)
    {
        var user = await Current(cancellationToken);
        return new MyAvatarRecord(user.ProfileImage, user.AvatarIsPinned, user.ImportedProfileImage);
    }

    private static bool IsAllowed(Uri url)
    {
        return url.IsAbsoluteUri
               && url.ToString().StartsWith(AllowedPrefix, StringComparison.Ordinal);
    }

    private async Task<User> Current(CancellationToken cancellationToken)
    {
        return await _users.GetUser(_currentUser.User.Id, cancellationToken)
               ?? throw new UserNotFoundException(_currentUser.User.Id);
    }

    private async Task Show(User user, CancellationToken cancellationToken)
    {
        await _users.SaveUser(user, cancellationToken);
        await _mediator.Send(new SaveUserUiSettingCommand("ProfileImage", user.ProfileImage.ToString()),
            cancellationToken);
    }
}
