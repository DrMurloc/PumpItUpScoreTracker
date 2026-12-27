using System.Globalization;
using MediatR;
using Microsoft.JSInterop;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Dtos;

namespace ScoreTracker.Web.Services;

public static class OwnScoresFile
{
    private const string FileName = "scores.csv";

    public static async Task DownloadAsync(IMediator mediator, IJSRuntime js, Guid userId, MixEnum mix)
    {
        await CsvText.DownloadAsync(js, FileName, mix.UsesLegacyScoring()
            ? await LegacyRows(mediator, userId, mix)
            : await Rows(mediator, userId, mix));
    }

    private static async Task<object[]> LegacyRows(IMediator mediator, Guid userId, MixEnum mix)
    {
        return (await mediator.Send(new GetXXBestChartAttemptsQuery(userId, mix)))
            .OrderBy(s => s.Chart.Level).ThenBy(s => s.Chart.Type).Select(s => new XXSpreadsheetScoreDto
            {
                Difficulty = s.Chart.DifficultyString,
                IsBroken = s.BestAttempt?.IsBroken.ToString() ?? "",
                LetterGrade = s.BestAttempt?.LetterGrade.ToString() ?? "",
                Score = s.BestAttempt?.Score?.ToString() ?? "",
                Song = s.Chart.Song.Name
            }).ToArray();
    }

    private static async Task<object[]> Rows(IMediator mediator, Guid userId, MixEnum mix)
    {
        var scores = await mediator.Send(new GetPhoenixRecordsQuery(userId, mix, IncludeGhosts: true));
        var charts = (await mediator.Send(new GetChartsQuery(mix, IncludeGhosts: true))).ToDictionary(c => c.Id);
        return scores.OrderBy(s => charts[s.ChartId].Level).ThenBy(s => charts[s.ChartId].Type)
            .Select(s => new
            {
                Difficulty = charts[s.ChartId].DifficultyString,
                RecordedDate = s.RecordedDate.ToString("d"),
                Song = charts[s.ChartId].Song.Name.ToString(),
                IsBroken = s.IsBroken.ToString(),
                LetterGrade = s.Score?.LetterGradeFor(mix).GetName(),
                Score = s.Score is { } score ? ((int)score).ToString(CultureInfo.InvariantCulture) : null,
                Plate = s.Plate?.GetShorthand(mix)
            }).ToArray();
    }
}
