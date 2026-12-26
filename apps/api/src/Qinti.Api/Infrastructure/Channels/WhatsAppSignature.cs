using System.Buffers;
using System.Security.Cryptography;
using System.Text;

namespace Qinti.Api.Infrastructure.Channels;

// Meta signs the raw body of each webhook request: "sha256=" and the HMAC-SHA256 of the body with the app's secret, in hex.
internal static class WhatsAppSignature
{
    public const string Header = "X-Hub-Signature-256";

    private const string Prefix = "sha256=";

    public static bool IsValid(byte[] body, string? header, string? appSecret)
    {
        ArgumentNullException.ThrowIfNull(body);
        Span<byte> signature = stackalloc byte[HMACSHA256.HashSizeInBytes];
        if (string.IsNullOrEmpty(appSecret) || !TryRead(header, signature))
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(signature, HMACSHA256.HashData(Encoding.UTF8.GetBytes(appSecret), body));
    }

    private static bool TryRead(string? header, Span<byte> signature) =>
        header is not null
        && header.StartsWith(Prefix, StringComparison.Ordinal)
        && Convert.FromHexString(header.AsSpan(Prefix.Length), signature, out _, out int written) == OperationStatus.Done
        && written == signature.Length;
}
