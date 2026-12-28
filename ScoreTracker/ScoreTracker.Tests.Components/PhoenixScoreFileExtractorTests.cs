using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Components.Forms;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Dtos;
using ScoreTracker.Web.Services;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class PhoenixScoreFileExtractorTests
{
    private const string Header = "Song,Difficulty,Score,LetterGrade,Plate,IsBroken\r\n";

    private const char ByteOrderMark = (char)0xFEFF;

    private readonly Mock<IMediator> _mediator = new();

    public PhoenixScoreFileExtractorTests()
    {
        var chart = new Chart(Guid.NewGuid(), MixEnum.Phoenix2,
            new Song("Arcana Force", SongType.Arcade, new Uri("https://piu.test/art.png"),
                TimeSpan.FromMinutes(2), "Artist", Bpm.From(170, 170)),
            ChartType.Double, 20, MixEnum.Phoenix2, null, 1200);
        _mediator.Setup(m => m.Send(It.IsAny<GetChartQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(chart);
    }

    [Fact]
    [Trait("Verifies", "SHEET-003")]
    public async Task ABrokenRowNeedsNoPlateAndKeepsNone()
    {
        var (scores, errors) = await Extract(Header + "\"Arcana Force\",D20,590032,x_d,,true\r\n");

        var score = Assert.Single(scores);
        Assert.Empty(errors);
        Assert.True(score.IsBroken);
        Assert.Null(score.Plate);
        Assert.Equal(590032, (int)score.Score!.Value);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "SHEET-003")]
    public async Task APassingRowOnAPlateMixStillNeedsAPlate(MixEnum mix)
    {
        var (scores, errors) = await Extract(Header + "\"Arcana Force\",D20,990032,sss,,false\r\n", mix);

        Assert.Empty(scores);
        Assert.Single(errors);
    }

    [Fact]
    [Trait("Verifies", "SHEET-003")]
    public async Task ARiseClearWithNoMarkImportsWithNone()
    {
        var (scores, errors) = await Extract(Header + "\"Arcana Force\",S16,950032,aa,,false\r\n", MixEnum.Rise);

        var score = Assert.Single(scores);
        Assert.Empty(errors);
        Assert.False(score.IsBroken);
        Assert.Null(score.Plate);
    }

    [Fact]
    [Trait("Verifies", "SHEET-003")]
    public async Task ARiseMarkImportsAsThePlateItIsStoredUnder()
    {
        var (scores, errors) = await Extract(Header + "\"Arcana Force\",HD16,990032,ss,NM,false\r\n", MixEnum.Rise);

        Assert.Empty(errors);
        Assert.Equal(PhoenixPlate.SuperbGame, Assert.Single(scores).Plate);
    }

    [Fact]
    [Trait("Verifies", "SHEET-002")]
    public async Task AFileWithoutTheIsBrokenColumnReadsEveryRowAsAPass()
    {
        var (scores, errors) = await Extract(
            "Song,Difficulty,Score,LetterGrade,Plate\r\n\"Arcana Force\",D20,990032,sss,fg\r\n");

        var score = Assert.Single(scores);
        Assert.Empty(errors);
        Assert.False(score.IsBroken);
        Assert.Equal(PhoenixPlate.FairGame, score.Plate);
    }

    [Fact]
    [Trait("Verifies", "SHEET-003")]
    public async Task ABlankIsBrokenCellReadsAsAPass()
    {
        var (scores, errors) = await Extract(Header + "\"Arcana Force\",D20,990032,sss,fg,\r\n");

        var score = Assert.Single(scores);
        Assert.Empty(errors);
        Assert.False(score.IsBroken);
    }

    [Fact]
    [Trait("Verifies", "SHEET-003")]
    public async Task AnUnreadableIsBrokenCellFailsItsOwnRowAndTheRestStillImport()
    {
        var (scores, errors) = await Extract(Header
                                             + "\"Arcana Force\",D20,990032,sss,fg,FALSO\r\n"
                                             + "\"Arcana Force\",D20,590032,x_d,,true\r\n");

        Assert.True(Assert.Single(scores).IsBroken);
        Assert.Single(errors);
    }

    [Fact]
    [Trait("Verifies", "SHEET-003")]
    public async Task ChartsResolveInTheMixTheFileIsUploadedTo()
    {
        await Extract(Header + "\"Arcana Force\",D20,990032,sss,fg,false\r\n", MixEnum.Phoenix2);

        _mediator.Verify(m => m.Send(
            It.Is<GetChartQuery>(q => q.Mix == MixEnum.Phoenix2 && q.Type == ChartType.Double && (int)q.Level == 20),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SHEET-003")]
    public async Task AQuotedTitleWithACommaReadsAsOneSong()
    {
        var (scores, errors) = await Extract(Header + "\"Dizzy Dance, Street Light\",D24,990032,sss,fg,false\r\n");

        Assert.Single(scores);
        Assert.Empty(errors);
        _mediator.Verify(m => m.Send(
            It.Is<GetChartQuery>(q => q.SongName.ToString() == "Dizzy Dance, Street Light" && (int)q.Level == 24),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("Dual Racing", "Dual Racing <RED vs BLUE>")]
    [InlineData("Dual Racing <RED vs BLUE>", "Dual Racing <RED vs BLUE>")]
    [InlineData("ヨロピク ピクヨロ！\nYoropiku Pikuyoro !", "Yoropiku Pikuyoro !")]
    [InlineData("Yoropiku Pikuyoro !", "Yoropiku Pikuyoro !")]
    [Trait("Verifies", "SHEET-004")]
    public async Task ACoOpRowIsLookedUpByItsCatalogName(string cell, string catalogName)
    {
        var (scores, errors) = await Extract(Header + $"\"{cell}\",C2,978147,aaa+,fg,false\r\n");

        Assert.Single(scores);
        Assert.Empty(errors);
        _mediator.Verify(m => m.Send(
            It.Is<GetChartQuery>(q => q.SongName.ToString() == catalogName && q.Type == ChartType.CoOp &&
                                      (int)q.Level == 2),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SHEET-002")]
    public async Task AFileStartingWithAByteOrderMarkStillFindsItsColumns()
    {
        var (scores, errors) = await Extract(ByteOrderMark + Header + "\"Arcana Force\",D20,990032,sss,fg,false\r\n");

        Assert.Single(scores);
        Assert.Empty(errors);
    }

    private Task<(IEnumerable<RecordedPhoenixScore> Scores, IEnumerable<SpreadsheetScoreErrorDto> Errors)> Extract(
        string csv, MixEnum mix = MixEnum.Phoenix2)
    {
        return new PhoenixScoreFileExtractor(_mediator.Object).GetScores(new CsvFile(csv), mix,
            CancellationToken.None);
    }

    private sealed class CsvFile : IBrowserFile
    {
        private readonly byte[] _bytes;

        public CsvFile(string content)
        {
            _bytes = Encoding.UTF8.GetBytes(content);
        }

        public string Name => "piu-scores.csv";
        public DateTimeOffset LastModified => DateTimeOffset.UnixEpoch;
        public long Size => _bytes.Length;
        public string ContentType => "text/csv";

        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default)
        {
            return new MemoryStream(_bytes);
        }
    }
}
