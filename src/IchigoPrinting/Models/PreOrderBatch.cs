namespace IchigoPrinting.Models;

public class PreOrderBatch
{
    public int Id { get; set; }
    public required string BatchCode { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public DateTime OpenAt { get; set; }
    public DateTime CloseAt { get; set; }
    public BatchStatus Status { get; set; }
    public required string CreatedByUserId { get; set; }
    public string? ClosedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public DateTime? ExportedAt { get; set; }
    public string? ExportedByUserId { get; set; }
    public string ConcurrencyToken { get; set; } = Guid.NewGuid().ToString("N");
}
