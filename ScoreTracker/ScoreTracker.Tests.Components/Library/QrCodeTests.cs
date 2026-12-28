using System.Collections;
using System.Text;
using System.Text.RegularExpressions;
using Bunit;
using QRCoder;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class QrCodeTests : ComponentTestBase
{
    private const int Free = 4;
    private const int FirstColumnOfTheMask = 2;
    private const int MaskOverTheFormat = 0b101;

    private static readonly Regex Runs = new(@"M(?<from>\d+) (?<row>\d+)h(?<many>\d+)v1h-\d+z", RegexOptions.Compiled, TimeSpan.FromSeconds(1));

    [Theory]
    [InlineData(53, 3)]
    [InlineData(54, 4)]
    [InlineData(78, 4)]
    [InlineData(79, 5)]
    [InlineData(106, 5)]
    [InlineData(107, 6)]
    [InlineData(134, 6)]
    public void ItsSquaresAreThoseOfTheShareCardsOnceBothMasksAreOff(int letters, int version)
    {
        var address = "https://piuscores.arroweclip.se/Tournament/3f9a61c4-7d1e-4b52-9c0f-8a26d5e7b013/Match/3f9a61c4-7d1e-4b52-9c0f-8a26d5e7b013?from=the-code-on-the-poster".PadRight(letters, '7')[..letters];
        var mine = Drawn(address);
        var theirs = Theirs(address, version);
        var mask = MaskOf(theirs);

        Assert.Equal(theirs.Length, mine.Length);
        Assert.Empty(from row in Enumerable.Range(0, mine.Length)
                     from column in Enumerable.Range(0, mine.Length)
                     where !SaysWhichMask(row, column, mine.Length)
                     where (mine[row][column] ^ (IsData(row, column, mine.Length) && Masks(0, row, column))) != (theirs[row][column] ^ (IsData(row, column, mine.Length) && Masks(mask, row, column)))
                     select (row, column));
    }

    [Theory]
    [InlineData(135, 1)]
    [InlineData(0, 1)]
    [InlineData(45, 3)]
    public void AnAddressThatIsTooLongIsDrawnAsNothing(int letters, int bytesEach)
    {
        var letter = bytesEach == 1 ? "a" : "펌";

        Assert.Equal(bytesEach, Encoding.UTF8.GetByteCount(letter));
        Assert.Equal("", RenderComponent<QrCode>(p => p.Add(c => c.Address, string.Concat(Enumerable.Repeat(letter, letters))).Add(c => c.Label, "Code")).Markup.Trim());
    }

    [Fact]
    public void ItSaysWhatItOpensAndHasFourFreeSquaresAround()
    {
        var code = RenderComponent<QrCode>(p => p.Add(c => c.Address, "https://example.com").Add(c => c.Label, "Code for this match")).Find("svg");

        Assert.Equal(("img", "Code for this match", "-4 -4 37 37"), (code.GetAttribute("role"), code.GetAttribute("aria-label"), code.GetAttribute("viewBox")));
    }

    private bool[][] Drawn(string address)
    {
        var code = RenderComponent<QrCode>(p => p.Add(c => c.Address, address).Add(c => c.Label, "Code"));
        var wide = int.Parse(code.Find("svg").GetAttribute("viewBox")!.Split(' ')[^1]) - 2 * Free;
        var squares = Enumerable.Range(0, wide).Select(_ => new bool[wide]).ToArray();
        foreach (Match run in Runs.Matches(code.Find("path").GetAttribute("d")!)) Array.Fill(squares[Number(run, "row")], true, Number(run, "from"), Number(run, "many"));
        return squares;
    }

    private static int Number(Match run, string part) => int.Parse(run.Groups[part].Value);

    private static bool[][] Theirs(string address, int version)
    {
        using var made = new QRCodeGenerator().CreateQrCode(address, QRCodeGenerator.ECCLevel.L, requestedVersion: version);
        return made.ModuleMatrix.Skip(Free).SkipLast(Free).Select(row => row.Cast<bool>().Skip(Free).SkipLast(Free).ToArray()).ToArray();
    }

    private static int MaskOf(bool[][] squares) => MaskOverTheFormat ^ Enumerable.Range(0, 3).Sum(at => squares[8][FirstColumnOfTheMask + at] ? 4 >> at : 0);

    private static bool SaysWhichMask(int row, int column, int wide) => (row == 8 && (column < 9 || column >= wide - 8)) || (column == 8 && (row < 9 || row >= wide - 8));

    private static bool IsData(int row, int column, int wide) =>
        !((row < 9 && (column < 9 || column >= wide - 8)) || (row >= wide - 8 && column < 9) || row == 6 || column == 6 || (row >= wide - 9 && row <= wide - 5 && column >= wide - 9 && column <= wide - 5));

    private static bool Masks(int mask, int row, int column) => mask switch
    {
        0 => (row + column) % 2 == 0,
        1 => row % 2 == 0,
        2 => column % 3 == 0,
        3 => (row + column) % 3 == 0,
        4 => (row / 2 + column / 3) % 2 == 0,
        5 => row * column % 2 + row * column % 3 == 0,
        6 => (row * column % 2 + row * column % 3) % 2 == 0,
        _ => ((row + column) % 2 + row * column % 3) % 2 == 0
    };
}
