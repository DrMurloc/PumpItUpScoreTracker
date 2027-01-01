using System.Runtime.ExceptionServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.OfficialMirror.Infrastructure.Apis.Contracts;
using ScoreTracker.OfficialMirror.Wiring;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Infrastructure;

internal sealed class OfficialUpdateReader(IPiuGameApi piuGame, AccountLanguage language, IOptions<PiuGameConfiguration> configuration, ILogger<OfficialUpdateReader> logger) : IOfficialUpdateReader
{
    private const string AskForKorean = "kr";
    private const string Korean = "ko";

    private static readonly string[] Filters = ["20", "21", "22", "23", "24", "25", "26", "27over", "coop"];

    private HttpClient? _visitor;
    private HttpClient? _account;

    public IDisposable? TryKeepTheImportOut() => language.TryTake();

    public async Task<IReadOnlyList<UpdateNoticeTitle>> GetNotices(MixEnum mix, CancellationToken cancellationToken)
    {
        var notices = (await piuGame.GetUpdateNotices(mix, _visitor ??= piuGame.ClientForAVisitor(mix), cancellationToken))
            .Select(notice => (notice.Id, notice.Title, Version: NoticeReader.VersionIn(notice.Title))).Where(notice => notice.Version != null)
            .Select(notice => new UpdateNoticeTitle(notice.Id, notice.Title, notice.Version!)).ToArray();
        return notices.Length > 0 ? notices : throw new InvalidOperationException("PIUGAME’s list of updates names no Phoenix 2 update: its page looks different now.");
    }

    public async Task<UpdateNotice> GetNotice(MixEnum mix, int id, CancellationToken cancellationToken)
    {
        var lines = await piuGame.GetUpdateNotice(mix, _visitor ??= piuGame.ClientForAVisitor(mix), id, cancellationToken);
        return lines.Count > 0 ? NoticeReader.Read(lines) : throw new InvalidOperationException("PIUGAME’s notice has no text where it used to stand: its page looks different now.");
    }

    public async Task<IReadOnlyList<OfficialBoard>> GetBoards(MixEnum mix, CancellationToken cancellationToken)
    {
        var client = _account ??= await piuGame.SignInAsTheService(mix, configuration.Value, cancellationToken);
        var boards = new Dictionary<string, OfficialBoard>();
        foreach (var filter in Filters)
            for (var page = 1;; page++)
            {
                var listed = await piuGame.Get20AboveSongs(mix, page, cancellationToken, client, filter);
                Expect(ServiceAccount.English, listed.Language);
                var known = boards.Count;
                foreach (var song in listed.Results) boards.TryAdd(song.Id, new OfficialBoard(song.Id, song.Name, Uri.TryCreate(song.Jacket, UriKind.Absolute, out var jacket) ? jacket : null, new UpdateChart(Enum.Parse<ChartType>(song.Type), song.Difficulty)));
                await PauseAsync(cancellationToken);
                if (listed.IsEnd || boards.Count == known) break;
            }

        return boards.Values.ToArray();
    }

    public async Task<IReadOnlyDictionary<string, string>> GetKoreanNames(MixEnum mix, IReadOnlyCollection<string> boards, CancellationToken cancellationToken)
    {
        if (boards.Count == 0) return new Dictionary<string, string>();
        var client = _account ??= await piuGame.SignInAsTheService(mix, configuration.Value, cancellationToken);
        var names = new Dictionary<string, string>();
        ExceptionDispatchInfo? stopped = null;
        try
        {
            await piuGame.SetLanguage(mix, client, AskForKorean, cancellationToken);
            foreach (var board in boards)
            {
                names[board] = await ReadIn(Korean, mix, client, board, cancellationToken);
                await PauseAsync(cancellationToken);
            }
        }
        catch (Exception e)
        {
            stopped = ExceptionDispatchInfo.Capture(e);
        }

        try
        {
            await piuGame.SetLanguage(mix, client, ServiceAccount.English, CancellationToken.None);
            await ReadIn(ServiceAccount.English, mix, client, boards.First(), CancellationToken.None);
        }
        catch (Exception e)
        {
            logger.LogError(e, "PIUGAME's language may still be Korean for the service account; the next sign-in sets it to English first");
            stopped ??= ExceptionDispatchInfo.Capture(e);
        }

        stopped?.Throw();
        return names;
    }

    private async Task<string> ReadIn(string expected, MixEnum mix, HttpClient client, string board, CancellationToken cancellationToken)
    {
        var page = await piuGame.GetSongPage(mix, client, board, cancellationToken);
        Expect(expected, page.Language);
        return page.SongName;
    }

    private static void Expect(string language, string sent)
    {
        if (!sent.Equals(language, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException($"PIUGAME was asked for its pages in “{language}” and sent one in “{sent}”.");
    }

    private Task PauseAsync(CancellationToken cancellationToken) => configuration.Value.SweepRequestDelayMilliseconds is > 0 and var pause ? Task.Delay(pause, cancellationToken) : Task.CompletedTask;
}
