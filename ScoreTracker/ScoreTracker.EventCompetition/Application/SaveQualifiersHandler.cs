using MediatR;
using ScoreTracker.EventCompetition.Contracts.Commands;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.EventCompetition.Infrastructure;

namespace ScoreTracker.EventCompetition.Application
{
    internal sealed class SaveQualifiersHandler : IRequestHandler<SaveQualifiersCommand>
    {
        private readonly IQualifiersRepository _qualifiers;
        private readonly IBotClient _botClient;

        public SaveQualifiersHandler(IQualifiersRepository qualifiers, IBotClient botClient)
        {
            _botClient = botClient;
            _qualifiers = qualifiers;
        }

        public async Task Handle(SaveQualifiersCommand request, CancellationToken cancellationToken)
        {
            var previousLeaderboard =
                (await _qualifiers.GetAllUserQualifiers(request.TournamentId, request.Qualifiers.Configuration,
                    cancellationToken)).ToArray();
            await _qualifiers.SaveQualifiers(request.TournamentId, request.Qualifiers, cancellationToken);

            var config = await _qualifiers.GetQualifiersConfiguration(request.TournamentId, cancellationToken);
            var user = request.Qualifiers.UserName;
            var orderedOldLeaderboard = previousLeaderboard.Where(q => q.CalculateScore() > .001)
                .OrderByDescending(q => q.CalculateScore())
                .Select((q, i) => (q, i + 1)).ToArray();

            var newLeaderboard = previousLeaderboard.Where(q => q.UserName != user)
                .Append(request.Qualifiers);

            var orderedNewLeaderboard = newLeaderboard.Where(q => q.CalculateScore() > .001)
                .OrderByDescending(q => q.CalculateScore())
                .Select((q, i) => (q, i + 1)).ToArray();

            var placed = orderedNewLeaderboard.FirstOrDefault(kv => kv.q.UserName == user);
            if (placed.q == null) return;

            var newPlace = placed.Item2;
            if (orderedOldLeaderboard.All(o => o.q.UserName != user))
            {
                await _botClient.SendMessage(
                    $"A new challenger approaches! Welcome {user} to the [Qualifier Leaderboard](https://piuscores.arroweclip.se/Tournament/{request.TournamentId}/Qualifiers)!",
                    config.NotificationChannel, cancellationToken);
            }
            else if (request.Qualifiers.Submissions.Count >= request.Qualifiers.Configuration.PlayCount)
            {
                var oldPlace = orderedOldLeaderboard.First(kv => kv.q.UserName == user).Item2;
                if (oldPlace != newPlace)
                {
                    var message =
                        $"{user} has progressed to {newPlace} on the [Leaderboard](https://piuscores.arroweclip.se/Tournament/{request.TournamentId}/Qualifiers)!";
                    foreach (var best in request.Qualifiers.BestCharts())
                        message += $@"
- {best.Chart.Song.Name} {EmojiTokens.Difficulty(best.Chart)} - {best.Score} #LETTERGRADE|{best.Score.LetterGradeFor(best.Chart.Mix)}# ({best.Rating:0.##} rating)";

                    await _botClient.SendMessage(
                        message,
                        config.NotificationChannel,
                        cancellationToken);
                }
            }
        }
    }
}
