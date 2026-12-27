using MassTransit;
using MediatR;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Events;

namespace ScoreTracker.Identity.Application;

internal sealed class DisconnectExternalProviderHandler : IRequestHandler<DisconnectExternalProviderCommand>
{
    private static readonly SemaphoreSlim OneAtATime = new(1, 1);

    private readonly IBus _bus;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IUserRepository _users;

    public DisconnectExternalProviderHandler(ICurrentUserAccessor currentUser, IUserRepository users,
        IBus bus)
    {
        _currentUser = currentUser;
        _users = users;
        _bus = bus;
    }

    public async Task Handle(DisconnectExternalProviderCommand request, CancellationToken cancellationToken)
    {
        await OneAtATime.WaitAsync(cancellationToken);
        try
        {
            await Disconnect(request, cancellationToken);
        }
        finally
        {
            OneAtATime.Release();
        }
    }

    private async Task Disconnect(DisconnectExternalProviderCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUser.User.Id;
        var logins = (await _users.GetExternalLogins(userId, cancellationToken)).ToArray();
        var mine = logins.Where(l =>
                l.LoginProviderName.Equals(request.LoginProviderName, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        if (!mine.Any()) return;

        var providerCount = logins.Select(l => l.LoginProviderName.ToLowerInvariant()).Distinct().Count();
        if (providerCount == 1) throw new CannotRemoveLastExternalLoginException();

        foreach (var login in mine)
            await _users.RemoveExternalLogin(userId, login.LoginProviderName, login.ExternalId, cancellationToken);

        await _bus.Publish(new ExternalLoginRemovedEvent(userId, request.LoginProviderName),
            cancellationToken);
    }
}
