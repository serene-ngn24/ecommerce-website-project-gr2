using System.Security.Cryptography;
using IchigoPrinting.Models;

namespace IchigoPrinting.Services;

public sealed record StoredDesignFile(string OriginalFileName, string StorageKey, string ContentType,
    long FileSize, string ContentHash);

public sealed class DesignStorage(IConfiguration configuration, IWebHostEnvironment environment)
{
    public const long MaximumFileBytes = 20L * 1024 * 1024;
    public const long MaximumCartBytes = 120L * 1024 * 1024;
    public string Root { get; } = Path.GetFullPath(configuration["DesignStorage:Root"] is { Length: > 0 } configured
        ? Path.IsPathRooted(configured) ? configured : Path.Combine(environment.ContentRootPath, configured)
        : Path.Combine(environment.ContentRootPath, "App_Data", "CustomerDesignFiles"));

    public async Task<StoredDesignFile> SaveAsync(IFormFile file, CancellationToken ct)
    {
        if (file.Length is <= 0 or > MaximumFileBytes)
            throw new DesignStorageException("Mỗi file thiết kế phải có dung lượng từ 1 byte đến 20 MiB.");
        var name = Path.GetFileName(file.FileName);
        var extension = Path.GetExtension(name).ToLowerInvariant();
        if (extension == ".jpeg") extension = ".jpg";
        if (extension is not (".png" or ".jpg" or ".pdf"))
            throw new DesignStorageException("Chỉ nhận file PNG, JPG hoặc PDF.");
        Directory.CreateDirectory(Root);
        var key = Guid.NewGuid().ToString("N") + extension;
        var path = Path.Combine(Root, key);
        try
        {
            await using (var source = file.OpenReadStream())
            await using (var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                81920, FileOptions.Asynchronous | FileOptions.SequentialScan))
                await source.CopyToAsync(target, ct);
            var size = new FileInfo(path).Length;
            if (size != file.Length || size is <= 0 or > MaximumFileBytes)
                throw new DesignStorageException("Dung lượng file thực tế không hợp lệ.");
            await using var saved = File.OpenRead(path);
            var signature = new byte[8];
            if (await saved.ReadAsync(signature, ct) != signature.Length)
                throw new DesignStorageException("File thiết kế không hợp lệ hoặc bị lỗi.");
            var valid = extension switch
            {
                ".png" => signature.AsSpan().SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
                ".jpg" => signature.AsSpan(0, 3).SequenceEqual(new byte[] { 255, 216, 255 }),
                ".pdf" => signature.AsSpan(0, 5).SequenceEqual("%PDF-"u8),
                _ => false
            };
            if (!valid) throw new DesignStorageException("Nội dung file không khớp định dạng đã chọn.");
            saved.Position = 0;
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(saved, ct));
            return new(name, key, extension switch
            {
                ".png" => "image/png", ".jpg" => "image/jpeg", _ => "application/pdf"
            }, size, hash);
        }
        catch
        {
            File.Delete(path);
            throw;
        }
    }

    public string? ResolvePath(string key)
    {
        if (key.Length < 36 || key[..32].Any(c => !char.IsAsciiHexDigit(c)) ||
            key[32] != '.' || key[33..] is not ("png" or "jpg" or "pdf")) return null;
        return Path.Combine(Root, key);
    }

    public async Task<bool> VerifyAsync(DesignFile file, CancellationToken ct)
    {
        var path = ResolvePath(file.StorageKey);
        if (path is null || !File.Exists(path) || new FileInfo(path).Length != file.FileSize) return false;
        try
        {
            await using var stream = File.OpenRead(path);
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, ct));
            return hash.Equals(file.ContentHash, StringComparison.OrdinalIgnoreCase);
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    public void Delete(string key)
    {
        var path = ResolvePath(key);
        if (path is not null) File.Delete(path);
    }
}

public sealed class DesignStorageException(string message) : Exception(message);
