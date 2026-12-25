namespace Qinti.Api.Domain;

// A photo a person sends, like the receipt of a transfer. Its type is read from its first bytes, never from what the
// sender says it is; 5 MB is WhatsApp's limit for an image.
public static class InboundImage
{
    public const int MaxBytes = 5 * 1024 * 1024;
    public const string Jpeg = "image/jpeg";
    public const string Png = "image/png";

    private static readonly byte[] JpegStart = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] PngStart = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static string? MimeTypeOf(ReadOnlySpan<byte> image) =>
        image.StartsWith(JpegStart) ? Jpeg : image.StartsWith(PngStart) ? Png : null;
}
