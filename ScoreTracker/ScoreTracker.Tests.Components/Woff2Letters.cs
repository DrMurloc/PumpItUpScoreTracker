using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using Xunit;

namespace ScoreTracker.Tests.Components;

internal static class Woff2Letters
{
    private const int HeaderLength = 48;
    private const int CharacterMap = 0;
    private const int Glyphs = 10;
    private const int GlyphPlaces = 11;
    private const int TagWrittenOut = 63;

    public static IReadOnlySet<Rune> In(byte[] font)
    {
        Assert.True(font.AsSpan(0, 4).SequenceEqual("wOF2"u8), "not a WOFF2 font");
        var at = HeaderLength;
        var before = 0;
        (int Start, int Length)? map = null;
        for (var tables = Short(font, 12); tables > 0; tables--)
        {
            var flags = font[at++];
            var (tag, transform) = (flags & 0x3f, flags >> 6);
            if (tag == TagWrittenOut) at += 4;
            var length = Number(font, ref at);
            if (tag is Glyphs or GlyphPlaces ? transform != 3 : transform != 0) length = Number(font, ref at);
            if (tag == CharacterMap) map = (before, length);
            before += length;
        }

        using var packed = new BrotliStream(new MemoryStream(font, at, Long(font, 20)), CompressionMode.Decompress);
        using var tablesTogether = new MemoryStream();
        packed.CopyTo(tablesTogether);
        return Letters(tablesTogether.ToArray().AsSpan(map!.Value.Start, map.Value.Length));
    }

    private static HashSet<Rune> Letters(ReadOnlySpan<byte> map)
    {
        var letters = new HashSet<Rune>();
        for (var i = 0; i < Short(map, 2); i++)
        {
            var table = map[Long(map, 4 + 8 * i + 4)..];
            foreach (var (first, last) in Short(table, 0) switch
                     {
                         4 => InFormat4(table),
                         12 => InFormat12(table),
                         _ => Array.Empty<(int, int)>()
                     })
                for (var letter = first; letter <= last; letter++)
                    if (Rune.IsValid(letter)) letters.Add(new Rune(letter));
        }

        return letters;
    }

    private static (int First, int Last)[] InFormat4(ReadOnlySpan<byte> table)
    {
        var segments = Short(table, 6) / 2;
        var found = new (int, int)[segments];
        for (var i = 0; i < segments; i++)
            found[i] = (Short(table, 16 + 2 * segments + 2 * i), Short(table, 14 + 2 * i));
        return found.Where(s => s.Item1 != ushort.MaxValue).ToArray();
    }

    private static (int First, int Last)[] InFormat12(ReadOnlySpan<byte> table)
    {
        var found = new (int, int)[Long(table, 12)];
        for (var i = 0; i < found.Length; i++) found[i] = (Long(table, 16 + 12 * i), Long(table, 20 + 12 * i));
        return found;
    }

    private static int Number(ReadOnlySpan<byte> font, ref int at)
    {
        var number = 0;
        byte part;
        do
        {
            part = font[at++];
            number = (number << 7) | (part & 0x7f);
        } while ((part & 0x80) != 0);

        return number;
    }

    private static int Short(ReadOnlySpan<byte> bytes, int at)
    {
        return BinaryPrimitives.ReadUInt16BigEndian(bytes[at..]);
    }

    private static int Long(ReadOnlySpan<byte> bytes, int at)
    {
        return (int)BinaryPrimitives.ReadUInt32BigEndian(bytes[at..]);
    }
}
