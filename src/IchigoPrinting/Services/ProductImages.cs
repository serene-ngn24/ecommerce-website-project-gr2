namespace IchigoPrinting.Services;

public sealed class ProductImages(IWebHostEnvironment environment, IConfiguration configuration)
{
    public const string PublicPath = "product-images";
    public const int MaximumBytes = 5 * 1024 * 1024;
    public const int MaximumRequestBytes = 6 * 1024 * 1024;

    public string DirectoryPath { get; } = Path.GetFullPath(
        configuration["CatalogImages:Directory"] ?? Path.Combine("App_Data", "ProductImages"), environment.ContentRootPath);

    public async Task<string?> StoreAsync(IFormFile image, CancellationToken cancellationToken)
    {
        if (image.Length <= 0 || image.Length > MaximumBytes) return null;

        var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
        if (extension == ".jpeg") extension = ".jpg";
        if (extension is not (".jpg" or ".png")) return null;

        await using var input = image.OpenReadStream();
        var bytes = new byte[(int)image.Length];
        await input.ReadExactlyAsync(bytes, cancellationToken);
        if (!HasImageFormat(bytes, extension)) return null;

        Directory.CreateDirectory(DirectoryPath);
        var name = Guid.NewGuid().ToString("N") + extension;
        var destination = Path.Combine(DirectoryPath, name);
        var temporary = destination + ".upload";
        try
        {
            await File.WriteAllBytesAsync(temporary, bytes, cancellationToken);
            File.Move(temporary, destination);
            return $"{PublicPath}/{name}";
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    internal void DiscardNewUpload(string relativePath) =>
        File.Delete(Path.Combine(DirectoryPath, Path.GetFileName(relativePath)));

    private static bool HasImageFormat(ReadOnlySpan<byte> bytes, string extension) => extension switch
    {
        ".png" => bytes.Length >= 45 && bytes.StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })
            && bytes.Slice(12, 4).SequenceEqual("IHDR"u8)
            && bytes.EndsWith(new byte[] { 0, 0, 0, 0, 73, 69, 78, 68, 174, 66, 96, 130 }),
        ".jpg" => bytes.Length >= 12 && bytes.StartsWith(new byte[] { 255, 216, 255 })
            && bytes.EndsWith(new byte[] { 255, 217 }),
        _ => false
    };
}
