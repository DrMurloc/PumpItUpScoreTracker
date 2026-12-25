using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Microsoft.Playwright;

namespace ScoreTracker.Tests.E2E.Storybook;

internal sealed class MadeUpInternet
{
    private const string Picture = """<svg xmlns="http://www.w3.org/2000/svg" width="320" height="180"><rect width="320" height="180" fill="gray"/></svg>""";
    private const string Fonts = "fonts.googleapis.com";
    private const string EndOfHead = "\r\n\r\n";
    private const int LongestHead = 65_536;

    private readonly X509Certificate2 _certificate = Certificate();
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

    public MadeUpInternet()
    {
        _listener.Start();
        Address = $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}";
        _ = TakeAsync();
    }

    public string Address { get; }

    public static bool Answers(string address, string kind) => kind == "image" || IsForFonts(address);

    public static Task AnswerAsync(IRoute route)
    {
        var (type, body) = Answer(IsForFonts(route.Request.Url));
        return route.FulfillAsync(new RouteFulfillOptions { ContentType = type, Body = body });
    }

    private static bool IsForFonts(string address) => address.StartsWith($"https://{Fonts}/", StringComparison.Ordinal);

    private static (string Type, string Body) Answer(bool isForFonts) => isForFonts ? ("text/css", "") : ("image/svg+xml", Picture);

    private async Task TakeAsync()
    {
        while (true) _ = AnswerAsync(await _listener.AcceptTcpClientAsync());
    }

    private async Task AnswerAsync(TcpClient client)
    {
        using var _ = client;
        try
        {
            client.NoDelay = true;
            Stream line = client.GetStream();
            var head = await HeadAsync(line);
            if (head.StartsWith("CONNECT ", StringComparison.Ordinal))
            {
                await line.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK{EndOfHead}"));
                var secret = new SslStream(line);
                await secret.AuthenticateAsServerAsync(_certificate);
                line = secret;
                head = await HeadAsync(line);
            }

            for (; head.Length > 0; head = await HeadAsync(line)) await line.WriteAsync(AnswerTo(head));
        }
        catch (Exception gone) when (gone is IOException or SocketException or AuthenticationException)
        {
        }
    }

    private static async Task<string> HeadAsync(Stream line)
    {
        var head = new byte[LongestHead];
        for (var length = 0; length < head.Length;)
        {
            var read = await line.ReadAsync(head.AsMemory(length));
            if (read == 0) return "";
            length += read;
            if (head.AsSpan(0, length).EndsWith("\r\n\r\n"u8)) return Encoding.ASCII.GetString(head, 0, length);
        }

        return "";
    }

    private static byte[] AnswerTo(string head)
    {
        var (type, body) = Answer(head.Contains($"\r\nhost: {Fonts}", StringComparison.OrdinalIgnoreCase));
        return Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Type: {type}\r\nContent-Length: {body.Length}\r\nCache-Control: public, max-age=31536000, immutable\r\nAccess-Control-Allow-Origin: *{EndOfHead}{body}");
    }

    private static X509Certificate2 Certificate()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var made = new CertificateRequest("CN=nobody", key, HashAlgorithmName.SHA256).CreateSelfSigned(DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch.AddYears(200));
        return X509CertificateLoader.LoadPkcs12(made.Export(X509ContentType.Pkcs12), null);
    }
}
