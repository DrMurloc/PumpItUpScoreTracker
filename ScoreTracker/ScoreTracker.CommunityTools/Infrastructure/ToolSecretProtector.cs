using System.Security.Cryptography;
using System.Text;
using ScoreTracker.CommunityTools.Application;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.CommunityTools.Infrastructure;

internal sealed class ToolSecretProtector : IToolSecretProtector
{
    private const byte Version = 1;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int DataKeySize = 32;

    private readonly IKeyEnvelope _envelope;

    public ToolSecretProtector(IKeyEnvelope envelope)
    {
        _envelope = envelope;
    }

    public async Task<string> Protect(Guid toolId, string plaintext,
        CancellationToken cancellationToken = default)
    {
        var dataKey = RandomNumberGenerator.GetBytes(DataKeySize);
        try
        {
            var bytes = Encoding.UTF8.GetBytes(plaintext);
            var nonce = RandomNumberGenerator.GetBytes(NonceSize);
            var tag = new byte[TagSize];
            var cipher = new byte[bytes.Length];
            using (var aes = new AesGcm(dataKey, TagSize))
                aes.Encrypt(nonce, bytes, cipher, tag, AssociatedData(toolId));

            var wrapped = await _envelope.Wrap(dataKey, cancellationToken);

            var blob = new byte[1 + 2 + wrapped.Length + NonceSize + TagSize + cipher.Length];
            var at = 0;
            blob[at++] = Version;
            blob[at++] = (byte)(wrapped.Length >> 8);
            blob[at++] = (byte)(wrapped.Length & 0xFF);
            Buffer.BlockCopy(wrapped, 0, blob, at, wrapped.Length);
            at += wrapped.Length;
            Buffer.BlockCopy(nonce, 0, blob, at, NonceSize);
            at += NonceSize;
            Buffer.BlockCopy(tag, 0, blob, at, TagSize);
            at += TagSize;
            Buffer.BlockCopy(cipher, 0, blob, at, cipher.Length);

            return Convert.ToBase64String(blob);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(dataKey);
        }
    }

    public async Task<string?> Unprotect(Guid toolId, string? ciphertext,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ciphertext)) return null;

        byte[] blob;
        try
        {
            blob = Convert.FromBase64String(ciphertext);
        }
        catch (FormatException)
        {
            return null;
        }

        if (blob.Length < 1 + 2 || blob[0] != Version) return null;

        var wrappedLength = (blob[1] << 8) | blob[2];
        var at = 3;
        if (blob.Length < at + wrappedLength + NonceSize + TagSize) return null;

        var wrapped = blob[at..(at + wrappedLength)];
        at += wrappedLength;
        var nonce = blob[at..(at + NonceSize)];
        at += NonceSize;
        var tag = blob[at..(at + TagSize)];
        at += TagSize;
        var cipher = blob[at..];

        var dataKey = await _envelope.Unwrap(wrapped, cancellationToken);
        try
        {
            var plain = new byte[cipher.Length];
            using var aes = new AesGcm(dataKey, TagSize);
            aes.Decrypt(nonce, cipher, tag, plain, AssociatedData(toolId));
            return Encoding.UTF8.GetString(plain);
        }
        catch (CryptographicException)
        {
            return null;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(dataKey);
        }
    }

    private static byte[] AssociatedData(Guid toolId)
    {
        return Encoding.UTF8.GetBytes($"tool-outbound-header:{toolId:D}");
    }
}
