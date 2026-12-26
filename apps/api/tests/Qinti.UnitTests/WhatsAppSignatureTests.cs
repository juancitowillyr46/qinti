using System.Security.Cryptography;
using System.Text;
using Qinti.Api.Infrastructure.Channels;

namespace Qinti.UnitTests;

// docs/testing.md 2: Meta signs the raw body of each webhook request with the app's secret. Without this check,
// anyone who finds the tunnel could write to a business as any customer.
public sealed class WhatsAppSignatureTests
{
    private const string Secret = "app-secret";
    private static readonly byte[] Body = Encoding.UTF8.GetBytes("""{"object":"whatsapp_business_account","entry":[]}""");

    private static readonly Dictionary<string, (byte[] Body, string? Header, string? Secret)> Forged = new(StringComparer.Ordinal)
    {
        ["an altered body"] = ([.. Body, (byte)' '], SignatureOf(Body, Secret), Secret),
        ["no header"] = (Body, null, Secret),
        ["the wrong secret"] = (Body, SignatureOf(Body, "another-secret"), Secret),
        ["an API without the secret"] = (Body, SignatureOf(Body, ""), null),
    };

    public static TheoryData<string> Forgeries => [.. Forged.Keys];

    [Fact]
    public void Accepts_the_signature_Meta_computes_over_the_raw_body() =>
        Assert.True(WhatsAppSignature.IsValid(Body, SignatureOf(Body, Secret), Secret));

    [Theory]
    [MemberData(nameof(Forgeries))]
    public void Rejects_a_request_Meta_did_not_sign(string forgery)
    {
        (byte[] body, string? header, string? secret) = Forged[forgery];
        Assert.False(WhatsAppSignature.IsValid(body, header, secret));
    }

    private static string SignatureOf(byte[] body, string secret) =>
        "sha256=" + Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body));
}
