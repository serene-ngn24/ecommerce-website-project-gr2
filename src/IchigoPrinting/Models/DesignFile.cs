namespace IchigoPrinting.Models;

public class DesignFile
{
    public int Id { get; set; }
    public int? CartItemId { get; set; }
    public int? OrderItemRevisionId { get; set; }
    public PrintSide Side { get; set; }
    public int VersionNumber { get; set; }
    public required string OriginalFileName { get; set; }
    public required string StorageKey { get; set; }
    public required string ContentType { get; set; }
    public long FileSize { get; set; }
    public required string ContentHash { get; set; }
    public DesignReviewStatus ReviewStatus { get; set; }
    public string? RejectionReason { get; set; }
    public required string UploadedByUserId { get; set; }
    public string? ReviewedByUserId { get; set; }
    public DateTime UploadedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
}
