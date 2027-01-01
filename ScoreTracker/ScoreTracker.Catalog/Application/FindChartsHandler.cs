using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Pql;

namespace ScoreTracker.Catalog.Application;

internal sealed class FindChartsHandler(PqlFactReader facts) : IRequestHandler<FindChartsQuery, FoundCharts>
{
    public async Task<FoundCharts> Handle(FindChartsQuery request, CancellationToken cancellationToken)
    {
        var mixes = await facts.GetMixes(request.Mixes, cancellationToken);
        var question = PqlQuestion.Of(request, mixes);
        if (question.Mistake != null) return FoundCharts.Refused(question.Mistake);

        var player = request.UserId is { } userId
            ? await facts.GetPlayer(mixes, userId, question.Fields, cancellationToken)
            : PqlPlayer.Nobody;
        return question.Answer(player);
    }
}
