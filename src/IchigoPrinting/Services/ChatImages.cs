using IchigoPrinting.Models;
using ImageMagick;

namespace IchigoPrinting.Services;

public static class ChatImages
{
    public const int MaxBytes = 5 * 1024 * 1024;
    public const int RequestLimit = MaxBytes + 16384;
    private const int MaxPixels = 16_000_000;

    public static async Task<ChatMessageImage?> NormalizeAsync(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length is <= 0 or > MaxBytes) return null;
        await using var input = file.OpenReadStream();
        var signature = new byte[8];
        if (input.Length < signature.Length) return null;
        await input.ReadExactlyAsync(signature, ct);
        var format = signature.AsSpan().StartsWith(new byte[] { 0xff, 0xd8, 0xff }) ? MagickFormat.Jpeg
            : signature.AsSpan().SequenceEqual(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }) ? MagickFormat.Png : MagickFormat.Unknown;
        if (format == MagickFormat.Unknown) return null;

        try
        {
            input.Position = 0;
            var options = new MagickReadSettings { Format = format, FrameCount = 1 };
            var info = new MagickImageInfo(input, options);
            if (info.Width <= 0 || info.Height <= 0 || (long)info.Width * info.Height > MaxPixels) return null;

            input.Position = 0;
            using var image = new MagickImage(input, options);
            image.AutoOrient();
            if (image.Width > 1600 || image.Height > 1600) image.Resize(1600, 1600);

            // Encode decoded pixels only. No original filename, metadata or trailing bytes are retained.
            image.Strip();
            image.Quality = 85;
            var data = image.ToByteArray(format);
            return data.Length <= MaxBytes ? new ChatMessageImage { Bytes = data, MediaType = format == MagickFormat.Jpeg ? "image/jpeg" : "image/png" } : null;
        }
        catch (MagickException)
        {
            return null;
        }
    }
}
