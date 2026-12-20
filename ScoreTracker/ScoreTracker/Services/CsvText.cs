using System.Globalization;
using System.Text;
using CsvHelper;
using Microsoft.JSInterop;

namespace ScoreTracker.Web.Services;

public static class CsvText
{
    private static readonly Encoding Utf8WithBom = new UTF8Encoding(true);

    public const string ContentType = "text/csv; charset=utf-8";

    public static byte[] ToBytes(string csv)
    {
        var preamble = Utf8WithBom.GetPreamble();
        var bytes = new byte[preamble.Length + Utf8WithBom.GetByteCount(csv)];
        preamble.CopyTo(bytes, 0);
        Utf8WithBom.GetBytes(csv, 0, csv.Length, bytes, preamble.Length);
        return bytes;
    }

    public static async Task<byte[]> ToBytesAsync<T>(IEnumerable<T> records)
    {
        var stream = new MemoryStream();
        await using (var writer = new StreamWriter(stream, Utf8WithBom))
        await using (var csv = new CsvWriter(writer, CultureInfo.InvariantCulture))
        {
            await csv.WriteRecordsAsync(records);
        }

        return stream.ToArray();
    }

    public static async Task DownloadAsync<T>(IJSRuntime js, string fileName, IEnumerable<T> records)
    {
        using var stream = new MemoryStream(await ToBytesAsync(records));
        using var streamRef = new DotNetStreamReference(stream);
        var module = await js.InvokeAsync<IJSObjectReference>("import", "./js/helpers.js");
        await module.InvokeVoidAsync("downloadFileFromStream", fileName, streamRef);
    }
}
