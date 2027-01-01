using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.OfficialMirror.Infrastructure;
using ScoreTracker.OfficialMirror.Infrastructure.Apis.Contracts;
using ScoreTracker.OfficialMirror.Infrastructure.Apis.Dtos;
using ScoreTracker.OfficialMirror.Wiring;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class OfficialUpdateReaderTests
{
    private const string TheJacket = "https://piugame.com/data/song_img2/aaaa.png";

    private readonly List<string> _asked = [];
    private readonly Mock<IPiuGameApi> _api = new();
    private readonly AccountLanguage _gate = new();
    private string _language = "ko";

    public OfficialUpdateReaderTests()
    {
        _api.Setup(a => a.GetSessionId(MixEnum.Phoenix2, "service", "secret", It.IsAny<CancellationToken>())).Callback(() => _asked.Add("sign in")).ReturnsAsync(() => (new HttpClient(), "sid"));
        _api.Setup(a => a.SetLanguage(MixEnum.Phoenix2, It.IsAny<HttpClient>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns((MixEnum _, HttpClient _, string language, CancellationToken cancelled) =>
        {
            cancelled.ThrowIfCancellationRequested();
            _language = language == "kr" ? "ko" : language;
            _asked.Add(language);
            return Task.CompletedTask;
        });
        _api.Setup(a => a.GetSongPage(MixEnum.Phoenix2, It.IsAny<HttpClient>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((MixEnum _, HttpClient _, string board, CancellationToken cancelled) => PageOf(board, cancelled));
        _api.Setup(a => a.Get20AboveSongs(MixEnum.Phoenix2, It.IsAny<int>(), It.IsAny<CancellationToken>(), It.IsAny<HttpClient>(), It.IsAny<string>()))
            .ReturnsAsync((MixEnum _, int page, CancellationToken _, HttpClient _, string filter) => Listed(page, filter));
    }

    private Func<string, CancellationToken, PiuGameGetSongPageResult>? Instead { get; set; }

    private OfficialUpdateReader Reader => new(_api.Object, _gate, Options.Create(new PiuGameConfiguration { ServiceUsername = "service", ServicePassword = "secret", SweepRequestDelayMilliseconds = 0 }), NullLogger<OfficialUpdateReader>.Instance);

    private PiuGameGetSongPageResult PageOf(string board, CancellationToken cancelled)
    {
        _asked.Add($"{board} in {_language}");
        return Instead?.Invoke(board, cancelled) ?? new PiuGameGetSongPageResult { Language = _language, SongName = _language == "ko" ? $"이름 {board}" : $"Name {board}" };
    }

    private PiuGameGetSongsResult Listed(int page, string filter)
    {
        _asked.Add($"{filter} page {page}");
        return new PiuGameGetSongsResult { Language = _language, IsEnd = filter == "20" && page == 2, Results = [new PiuGameGetSongsResult.SongDto { Id = $"{filter}-{(filter == "20" ? page : 1)}", Name = $"Song of {filter}", Type = filter == "coop" ? "CoOp" : "Double", Difficulty = filter == "coop" ? 2 : 20 + page, Jacket = TheJacket }] };
    }

    private Task<IReadOnlyDictionary<string, string>> ReadKorean(CancellationToken cancelled = default, params string[] boards) => Reader.GetKoreanNames(MixEnum.Phoenix2, boards, cancelled);

    [Fact]
    [Trait("Verifies", "PATCH-003")]
    public async Task EveryBoardIsReadInEnglishFilterByFilterUntilAPageBringsNothingNew()
    {
        var boards = await Reader.GetBoards(MixEnum.Phoenix2, CancellationToken.None);

        Assert.Equal(["sign in", "en", "20 page 1", "20 page 2", "21 page 1", "21 page 2"], _asked.Take(6));
        Assert.Equal(["27over page 1", "27over page 2", "coop page 1", "coop page 2"], _asked.TakeLast(4));
        Assert.Equal(20, _asked.Count);
        Assert.Equal(10, boards.Count);
        Assert.Equal(("Song of coop", TheJacket, "CO-OP x2"), (boards[^1].Song, boards[^1].Jacket.ToString(), boards[^1].Chart.ToString()));
    }

    [Fact]
    [Trait("Verifies", "PATCH-003")]
    public async Task BoardsThatComeInKoreanAreNeverTakenForTheSitesOwnNames()
    {
        _api.Setup(a => a.SetLanguage(MixEnum.Phoenix2, It.IsAny<HttpClient>(), "en", It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var failed = await Assert.ThrowsAsync<InvalidOperationException>(() => Reader.GetBoards(MixEnum.Phoenix2, CancellationToken.None));

        Assert.Equal("PIUGAME was asked for its pages in “en” and sent one in “ko”.", failed.Message);
    }

    [Fact]
    [Trait("Verifies", "PATCH-003")]
    [Trait("Verifies", "PATCH-005")]
    public async Task KoreanNamesAreReadAsTheyStandAndTheAccountIsInEnglishAgain()
    {
        var names = await ReadKorean(default, "one", "two");

        Assert.Equal(["이름 one", "이름 two"], [names["one"], names["two"]]);
        Assert.Equal(["sign in", "en", "kr", "one in ko", "two in ko", "en", "one in en"], _asked);
    }

    [Fact]
    [Trait("Verifies", "PATCH-005")]
    public async Task APageThatFailsHalfwayLeavesTheAccountInEnglishAndSaysWhatFailed()
    {
        Instead = (board, _) => board == "two" ? throw new HttpRequestException("PIUGAME didn't answer in time") : null!;

        var failed = await Assert.ThrowsAsync<HttpRequestException>(() => ReadKorean(default, "one", "two", "three"));

        Assert.Equal("PIUGAME didn't answer in time", failed.Message);
        Assert.Equal(["kr", "one in ko", "two in ko", "en", "one in en"], _asked.Skip(2));
    }

    [Fact]
    [Trait("Verifies", "PATCH-005")]
    public async Task APlanThatIsCancelledLeavesTheAccountInEnglish()
    {
        using var cancelling = new CancellationTokenSource();
        Instead = (board, cancelled) =>
        {
            if (_language == "ko") cancelling.Cancel();
            cancelled.ThrowIfCancellationRequested();
            return null!;
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ReadKorean(cancelling.Token, "one", "two"));

        Assert.Equal(["kr", "one in ko", "en", "one in en"], _asked.Skip(2));
    }

    [Fact]
    [Trait("Verifies", "PATCH-005")]
    public async Task ALanguageThatDidNotChangeIsNeverTakenForKorean()
    {
        Instead = (_, _) => new PiuGameGetSongPageResult { Language = "en", SongName = "Name" };

        var failed = await Assert.ThrowsAsync<InvalidOperationException>(() => ReadKorean(default, "one"));

        Assert.Equal("PIUGAME was asked for its pages in “ko” and sent one in “en”.", failed.Message);
        Assert.Equal("en", _asked[^2]);
    }

    [Fact]
    [Trait("Verifies", "PATCH-005")]
    public async Task AnAccountThatStaysInKoreanIsAFailureEvenWithEveryNameRead()
    {
        Instead = (board, _) => new PiuGameGetSongPageResult { Language = "ko", SongName = $"이름 {board}" };

        var failed = await Assert.ThrowsAsync<InvalidOperationException>(() => ReadKorean(default, "one"));

        Assert.Equal("PIUGAME was asked for its pages in “en” and sent one in “ko”.", failed.Message);
    }

    [Fact]
    [Trait("Verifies", "PATCH-005")]
    public async Task TheAccountIsHadOnlyWhileNoImportReads()
    {
        using (await _gate.KeepEnglish(CancellationToken.None)) Assert.Null(Reader.TryKeepTheImportOut());

        using var hold = Reader.TryKeepTheImportOut();

        Assert.NotNull(hold);
        Assert.False(_gate.KeepEnglish(CancellationToken.None).IsCompleted);
    }

    [Fact]
    [Trait("Verifies", "PATCH-001")]
    public async Task AListWithoutAnUpdateOfPhoenix2IsNeverTakenForNothingNew()
    {
        _api.Setup(a => a.GetUpdateNotices(MixEnum.Phoenix2, It.IsAny<HttpClient>(), It.IsAny<CancellationToken>())).ReturnsAsync([(318, "PIU PHOENIX v2.12.0 update Notice")]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => Reader.GetNotices(MixEnum.Phoenix2, CancellationToken.None));
    }
}
