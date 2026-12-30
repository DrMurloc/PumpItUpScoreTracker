using MediatR;
using ScoreTracker.Components;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Services;

public sealed class ScoreRecorder(IMediator mediator, ICurrentUserAccessor currentUser)
{
    public async Task<bool> TrySaveAsync(Guid chart, MixEnum mix, ScoreEntry typed)
    {
        if (!mix.UsesLegacyScoring())
            return await TrySaveAsync(chart, mix, typed.Number is { } score ? PhoenixScore.From(score) : null, typed.Result.Plate, typed.Result.IsBroken);

        await SaveAsync(chart, mix, typed.Grade is { } grade ? Enum.Parse<XXLetterGrade>(grade.ToString()) : null,
            typed.Number is { } points ? XXScore.From(points) : null, typed.Result.IsBroken);
        return true;
    }

    public async Task<bool> TrySaveAsync(Guid chart, MixEnum mix, PhoenixScore? score, PhoenixPlate? plate, bool isBroken)
    {
        if (currentUser.IsLoggedIn && await mediator.Send(new GetImportInProgressQuery(currentUser.User.Id, mix))) return false;

        await mediator.Send(new UpdatePhoenixBestAttemptCommand(chart, isBroken, score, plate, Mix: mix));
        return true;
    }

    public Task SaveAsync(Guid chart, MixEnum mix, XXLetterGrade? grade, XXScore? score, bool isBroken)
    {
        return mediator.Send(new UpdateXXBestAttemptCommand(chart, grade, isBroken, score, Mix: mix));
    }
}
