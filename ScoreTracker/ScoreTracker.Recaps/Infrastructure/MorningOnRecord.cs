using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Infrastructure;

internal static class MorningOnRecord
{
    private const int StampLength = SHA256.HashSizeInBytes;

    private static readonly Forms Forms = new(typeof(ChartsOfTheYear), typeof(IReadOnlyList<RecapPlayer>),
        typeof(IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, Chart>>));

    public static readonly string MadeOf = $"{RulesOf2026.Version}\n{Forms.ShapeOf(typeof(Morning))}";

    public static byte[] Write(Morning morning)
    {
        return Write(morning, MadeOf);
    }

    public static byte[] Write(Morning morning, string madeOf)
    {
        using var written = new MemoryStream();
        written.Write(new byte[StampLength]);
        using (var to = new BinaryWriter(new BufferedStream(new BrotliStream(written, CompressionLevel.Optimal, true))))
            Forms.Of(typeof(Morning)).Write(morning, new Pen(to));

        var stamped = written.ToArray();
        StampOf(stamped, madeOf).CopyTo(stamped, 0);
        return stamped;
    }

    public static Morning? Read(byte[] written)
    {
        if (written.Length < StampLength
            || !StampOf(written, MadeOf).AsSpan().SequenceEqual(written.AsSpan(0, StampLength)))
            return null;

        using var from = new BinaryReader(new BufferedStream(new BrotliStream(
            new MemoryStream(written, StampLength, written.Length - StampLength), CompressionMode.Decompress)));
        return (Morning)Forms.Of(typeof(Morning)).Read(new Eye(from))!;
    }

    private static byte[] StampOf(byte[] written, string madeOf)
    {
        using var stamp = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        stamp.AppendData(Encoding.UTF8.GetBytes(madeOf));
        stamp.AppendData(written.AsSpan(StampLength));
        return stamp.GetHashAndReset();
    }
}
