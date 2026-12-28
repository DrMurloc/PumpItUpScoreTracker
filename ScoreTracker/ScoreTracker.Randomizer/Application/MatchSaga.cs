using MediatR;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Commands;
using ScoreTracker.Randomizer.Contracts.Events;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.Randomizer.Domain;

namespace ScoreTracker.Randomizer.Application
{
    internal sealed class MatchSaga(IDrawRepository draws, IMediator mediator, ICurrentUserAccessor currentUser,
        IDateTimeOffsetAccessor clock) :
        IRequestHandler<DrawMatchCommand, DrawDto>,
        IRequestHandler<KeepMatchCommand>,
        IRequestHandler<EditMatchCommand>,
        IRequestHandler<EndMatchCommand>,
        IRequestHandler<RestoreMatchCommand>,
        IRequestHandler<DeleteMatchCommand, DrawDto>,
        IRequestHandler<PutBackMatchCommand>
    {
        private static readonly TimeSpan CanBeTakenBack = TimeSpan.FromMinutes(1);

        private readonly Staff _staff = new(mediator, currentUser);

        public async Task<DrawDto> Handle(DrawMatchCommand request, CancellationToken cancellationToken)
        {
            await _staff.EnsureCanOperateDraws(request.TournamentId, cancellationToken);
            var draw = request.Draw.Cards.Count > 0
                ? request.Draw
                : await mediator.Send(new DealDrawQuery(request.Draw), cancellationToken);
            if (draw.Cards.Count == 0) throw new RandomizerException("Nothing to draw");

            var match = await draws.DrawMatch(request.TournamentId, draw, NamesOfDraws.NumberedFor(request.NamedFor),
                Typed.In(request.WhosPlaying, NamesOfDraws.MostOfWhosPlaying), cancellationToken);
            Tell(match.Id, match.Slug, request.TournamentId);
            return match;
        }

        public async Task Handle(KeepMatchCommand request, CancellationToken cancellationToken)
        {
            await Change(request.DrawId, () => draws.KeepMatch(request.DrawId, request.Draw, cancellationToken),
                cancellationToken);
        }

        public async Task Handle(EditMatchCommand request, CancellationToken cancellationToken)
        {
            var name = Typed.In(request.Name, NamesOfDraws.MostLetters)
                       ?? throw new RandomizerException("Give it a name.");
            await Change(request.DrawId, () => draws.EditMatch(request.DrawId, name,
                Typed.In(request.WhosPlaying, NamesOfDraws.MostOfWhosPlaying), cancellationToken), cancellationToken);
        }

        public async Task Handle(EndMatchCommand request, CancellationToken cancellationToken)
        {
            await Change(request.DrawId, () => draws.EndMatch(request.DrawId, cancellationToken), cancellationToken);
        }

        public async Task Handle(RestoreMatchCommand request, CancellationToken cancellationToken)
        {
            await Change(request.DrawId,
                () => draws.RestoreMatch(request.DrawId, request.TakesBackTheEnd, cancellationToken), cancellationToken);
        }

        public async Task<DrawDto> Handle(DeleteMatchCommand request, CancellationToken cancellationToken)
        {
            var match = await draws.GetDraw(request.DrawId, cancellationToken);
            if (match?.TournamentId is not { } tournament) throw Gone();
            await _staff.EnsureCanOperateDraws(tournament, cancellationToken);
            if (!HasJustBeenDrawn(match))
                await _staff.EnsureOrganizer(tournament, "delete this tournament's matches", cancellationToken);

            await draws.DeleteDraw(match.Id, cancellationToken);
            Tell(match.Id, match.Slug, tournament);
            return match;
        }

        public async Task Handle(PutBackMatchCommand request, CancellationToken cancellationToken)
        {
            if (request.Match.TournamentId is not { } tournament) throw Gone();
            await _staff.EnsureOrganizer(tournament, "delete this tournament's matches", cancellationToken);
            await draws.PutBackMatch(request.Match, cancellationToken);
            Tell(request.Match.Id, request.Match.Slug, tournament);
        }

        private static RandomizerException Gone()
        {
            return new RandomizerException("This draw no longer exists.");
        }

        private bool HasJustBeenDrawn(DrawDto match)
        {
            return match.UpdatedAt == match.CreatedAt && match.DoneAt == null &&
                   clock.Now - match.CreatedAt < CanBeTakenBack;
        }

        private async Task Change(Guid drawId, Func<Task> change, CancellationToken cancellationToken)
        {
            var owner = await draws.GetOwner(drawId, cancellationToken);
            if (owner?.TournamentId is not { } tournament) throw Gone();
            await _staff.EnsureCanOperateDraws(tournament, cancellationToken);
            await change();
            Tell(drawId, owner.Slug, tournament);
        }

        private void Tell(Guid drawId, Guid slug, Guid tournament)
        {
            _ = mediator.Publish(new DrawUpdatedEvent(drawId, slug, tournament), CancellationToken.None);
        }
    }
}
