using MediatR;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Commands;
using ScoreTracker.Randomizer.Contracts.Events;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.Randomizer.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Randomizer.Application
{
    internal sealed class DrawSaga :
        IRequestHandler<CreateDrawCommand, DrawDto>,
        IRequestHandler<RedrawCardsCommand, DrawDto>,
        IRequestHandler<RenameDrawCommand>,
        IRequestHandler<DeleteDrawCommand>,
        IRequestHandler<SetDrawCardStateCommand>,
        IRequestHandler<ClearVetoedCardsCommand, DrawDto>,
        IRequestHandler<AddChartToDrawCommand, DrawDto>,
        IRequestHandler<KeepDrawCommand, DrawDto>,
        IRequestHandler<MarkCardsCommand>,
        IRequestHandler<GetActiveDrawQuery, DrawDto?>,
        IRequestHandler<SaveTournamentRandomSettingsCommand>,
        IRequestHandler<DeleteTournamentRandomSettingsCommand>,
        IRequestHandler<CreateSettingsShareLinkCommand, Guid>,
        IRequestHandler<PushDrawToDiscordCommand>
    {
        private const string SiteBase = "https://piuscores.arroweclip.se";
        private const int MostOfWhosPlaying = 250;

        private readonly IDrawRepository _draws;
        private readonly IRandomizerRepository _settings;
        private readonly ICurrentUserAccessor _currentUser;
        private readonly IMediator _mediator;
        private readonly IChartRepository _charts;
        private readonly IBotClient _bot;

        public DrawSaga(IDrawRepository draws, IRandomizerRepository settings, ICurrentUserAccessor currentUser,
            IMediator mediator, IChartRepository charts, IBotClient bot)
        {
            _draws = draws;
            _settings = settings;
            _currentUser = currentUser;
            _mediator = mediator;
            _charts = charts;
            _bot = bot;
        }

        public async Task<DrawDto> Handle(CreateDrawCommand request, CancellationToken cancellationToken)
        {
            await EnsureCanOperateDraws(request.TournamentId, cancellationToken);
            DrawDto draw;
            if (request.TournamentId == null)
            {
                draw = await _draws.ReplacePersonalDraw(_currentUser.User.Id, request.Mix, request.ChartIds,
                    cancellationToken);
            }
            else
            {
                if (string.IsNullOrWhiteSpace(request.MatchName))
                    throw new RandomizerException("Give the match a name.");

                draw = await _draws.CreateTournamentDraw(request.TournamentId.Value, request.MatchName.Trim(),
                    request.Mix, request.ChartIds, cancellationToken);
            }

            await _mediator.Publish(new DrawUpdatedEvent(draw.Id, draw.Slug), cancellationToken);
            return draw;
        }

        public async Task<DrawDto> Handle(RedrawCardsCommand request, CancellationToken cancellationToken)
        {
            var draw = await AuthorizeDraw(request.DrawId, cancellationToken);
            var result = await _draws.RedrawCards(request.DrawId, request.Mix, request.ChartIds, cancellationToken);
            await _mediator.Publish(new DrawUpdatedEvent(draw.Id, draw.Slug), cancellationToken);
            return result;
        }

        public async Task Handle(RenameDrawCommand request, CancellationToken cancellationToken)
        {
            var draw = await _draws.GetDraw(request.DrawId, cancellationToken)
                       ?? throw new RandomizerException("This draw no longer exists.");
            if (draw.TournamentId == null)
                throw new RandomizerException("Only tournament matches have names.");
            if (string.IsNullOrWhiteSpace(request.NewName))
                throw new RandomizerException("Give the match a name.");

            await EnsureOrganizer(draw.TournamentId.Value, "rename this tournament's matches", cancellationToken);
            await _draws.RenameDraw(request.DrawId, request.NewName.Trim(), cancellationToken);
            await _mediator.Publish(new DrawUpdatedEvent(draw.Id, draw.Slug), cancellationToken);
        }

        public async Task Handle(DeleteDrawCommand request, CancellationToken cancellationToken)
        {
            var draw = await AuthorizeDraw(request.DrawId, cancellationToken);
            if (draw.TournamentId != null)
                await EnsureOrganizer(draw.TournamentId.Value, "delete this tournament's matches", cancellationToken);
            await _draws.DeleteDraw(request.DrawId, cancellationToken);
            await _mediator.Publish(new DrawUpdatedEvent(draw.Id, draw.Slug), cancellationToken);
        }

        public async Task Handle(SetDrawCardStateCommand request, CancellationToken cancellationToken)
        {
            var draw = await AuthorizeDraw(request.DrawId, cancellationToken);
            await _draws.SetCardState(request.DrawId, request.PullId, request.State, cancellationToken);
            await _mediator.Publish(new DrawUpdatedEvent(draw.Id, draw.Slug), cancellationToken);
        }

        public async Task<DrawDto> Handle(ClearVetoedCardsCommand request, CancellationToken cancellationToken)
        {
            var draw = await AuthorizeDraw(request.DrawId, cancellationToken);
            var result = await _draws.ClearVetoed(request.DrawId, cancellationToken);
            await _mediator.Publish(new DrawUpdatedEvent(draw.Id, draw.Slug), cancellationToken);
            return result;
        }

        public async Task<DrawDto> Handle(AddChartToDrawCommand request, CancellationToken cancellationToken)
        {
            var draw = await AuthorizeDraw(request.DrawId, cancellationToken);
            var result = await _draws.AddChart(request.DrawId, request.ChartId, cancellationToken);
            await _mediator.Publish(new DrawUpdatedEvent(draw.Id, draw.Slug), cancellationToken);
            return result;
        }

        public async Task<DrawDto> Handle(KeepDrawCommand request, CancellationToken cancellationToken)
        {
            if (!_currentUser.IsLoggedIn) throw new UserNotLoggedInException();

            var draw = await _draws.Keep(_currentUser.User.Id, request.Draw,
                Written(request.Name, NamesOfDraws.MostLetters), Written(request.WhosPlaying, MostOfWhosPlaying),
                request.SlugOfAFirstOne, cancellationToken);
            _ = _mediator.Publish(new DrawUpdatedEvent(draw.Id, draw.Slug), CancellationToken.None);
            return draw;
        }

        public async Task Handle(MarkCardsCommand request, CancellationToken cancellationToken)
        {
            var owner = await _draws.GetOwner(request.DrawId, cancellationToken)
                        ?? throw new RandomizerException("This draw no longer exists.");
            await EnsureCanOperateDraws(owner.TournamentId, cancellationToken);
            if (owner.TournamentId == null && owner.UserId != _currentUser.User.Id)
                throw new NotAuthorizedException("mark the cards of somebody else's draw");

            await _draws.Mark(request.DrawId, request.Marks, cancellationToken);
            _ = _mediator.Publish(new DrawUpdatedEvent(request.DrawId, owner.Slug), CancellationToken.None);
        }

        public async Task<DrawDto?> Handle(GetActiveDrawQuery request, CancellationToken cancellationToken)
        {
            if (!_currentUser.IsLoggedIn) return null;

            return await _draws.GetActiveDraw(request.TournamentId == null ? _currentUser.User.Id : null,
                request.TournamentId, cancellationToken);
        }

        public async Task Handle(SaveTournamentRandomSettingsCommand request, CancellationToken cancellationToken)
        {
            await EnsureCanManageSettings(request.TournamentId, cancellationToken);
            await _settings.SaveTournamentSettings(request.TournamentId, request.SettingsName, request.Settings,
                request.Mix, cancellationToken);
        }

        public async Task Handle(DeleteTournamentRandomSettingsCommand request, CancellationToken cancellationToken)
        {
            await EnsureCanManageSettings(request.TournamentId, cancellationToken);
            await _settings.DeleteTournamentSettings(request.TournamentId, request.SettingsName, cancellationToken);
        }

        public async Task<Guid> Handle(CreateSettingsShareLinkCommand request, CancellationToken cancellationToken)
        {
            if (!_currentUser.IsLoggedIn) throw new UserNotLoggedInException();

            return await _settings.EnsureShareToken(_currentUser.User.Id, request.SettingsName, request.Mix,
                request.IdOfAFirstOne, cancellationToken);
        }

        public async Task Handle(PushDrawToDiscordCommand request, CancellationToken cancellationToken)
        {
            var draw = await _draws.GetDraw(request.DrawId, cancellationToken)
                       ?? throw new RandomizerException("This draw no longer exists.");
            if (draw.TournamentId == null)
                throw new RandomizerException("Only tournament matches push to Discord.");

            await EnsureCanOperateDraws(draw.TournamentId, cancellationToken);
            var channelId = await _mediator.Send(new GetTournamentDiscordChannelQuery(draw.TournamentId.Value),
                cancellationToken);
            if (channelId == null)
                throw new RandomizerException("No Discord channel is configured for this tournament.");

            var tournament = await _mediator.Send(new GetTournamentQuery(draw.TournamentId.Value), cancellationToken);
            var charts = (await _charts.GetCharts(draw.Mix,
                    chartIds: draw.Cards.Select(c => c.ChartId).Distinct().ToArray(),
                    cancellationToken: cancellationToken))
                .ToDictionary(c => c.Id);

            var message = ComposeDrawCard(tournament.Name, draw, charts);
            await _bot.SendRichMessages(new[] { message }, new[] { channelId.Value }, cancellationToken);
        }

        private static RichBotMessage ComposeDrawCard(Name tournamentName, DrawDto draw,
            IDictionary<Guid, Chart> charts)
        {
            var known = draw.Cards.Where(c => charts.ContainsKey(c.ChartId)).OrderBy(c => c.Order).ToArray();
            var playing = known.Where(c => !c.State.IsVetoed()).ToArray();
            var vetoed = known.Where(c => c.State.IsVetoed()).ToArray();

            var blocks = new List<IRichBotBlock>();
            blocks.AddRange(playing.Select(card =>
            {
                var chart = charts[card.ChartId];
                var held = card.State == DrawCardState.Protected ? " · 🛡️ HELD" : string.Empty;
                return (IRichBotBlock)new RichBotSection(
                    $"`{card.Order}` {EmojiTokens.Difficulty(chart)} **{chart.Song.Name}**{held}",
                    chart.Song.ImagePath);
            }));

            if (vetoed.Any())
            {
                blocks.Add(new RichBotDivider());
                blocks.Add(new RichBotText("-# VETOED\n" + string.Join("\n", vetoed.Select(card =>
                {
                    var chart = charts[card.ChartId];
                    return $"{EmojiTokens.Difficulty(chart)} ~~{chart.Song.Name}~~";
                }))));
            }

            blocks.Add(new RichBotDivider());
            var heldCount = playing.Count(c => c.State == DrawCardState.Protected);
            blocks.Add(new RichBotText($"{playing.Length} to play · {vetoed.Length} vetoed · {heldCount} held"));

            return new RichBotMessage(
                new RichBotSection($"-# 🏆 {tournamentName}\n### {draw.Name}", null),
                blocks,
                $"#MIX|{draw.Mix}# {draw.Mix.GetName()} · Chart Randomizer",
                draw.Mix.GetAccentColor(),
                new[] { new RichBotLink("Spectate live", new Uri($"{SiteBase}/Randomizer/Live/{draw.Slug}")) });
        }

        private static string? Written(string? words, int mostLetters)
        {
            return words?.Trim() is { Length: > 0 } written ? written[..Math.Min(written.Length, mostLetters)] : null;
        }

        private async Task<DrawDto> AuthorizeDraw(Guid drawId, CancellationToken cancellationToken)
        {
            var draw = await _draws.GetDraw(drawId, cancellationToken)
                       ?? throw new RandomizerException("This draw no longer exists.");
            await EnsureCanOperateDraws(draw.TournamentId, cancellationToken);
            return draw;
        }

        private async Task EnsureCanOperateDraws(Guid? tournamentId, CancellationToken cancellationToken)
        {
            if (!_currentUser.IsLoggedIn) throw new UserNotLoggedInException();
            if (tournamentId == null || _currentUser.IsLoggedInAsAdmin) return;

            var roles = await _mediator.Send(new GetTournamentRolesQuery(tournamentId.Value), cancellationToken);
            if (roles.All(r => r.UserId != _currentUser.User.Id))
                throw new NotAuthorizedException("operate this tournament's draws");
        }

        private Task EnsureCanManageSettings(Guid tournamentId, CancellationToken cancellationToken)
        {
            return EnsureOrganizer(tournamentId, "manage this tournament's randomizer settings", cancellationToken);
        }

        private async Task EnsureOrganizer(Guid tournamentId, string action, CancellationToken cancellationToken)
        {
            if (!_currentUser.IsLoggedIn) throw new UserNotLoggedInException();
            if (_currentUser.IsLoggedInAsAdmin) return;

            var roles = await _mediator.Send(new GetTournamentRolesQuery(tournamentId), cancellationToken);
            var allowed = roles.Any(r => r.UserId == _currentUser.User.Id &&
                                         r.Role is TournamentRole.HeadTournamentOrganizer
                                             or TournamentRole.TournamentOrganizer);
            if (!allowed) throw new NotAuthorizedException(action);
        }
    }
}
