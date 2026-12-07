namespace IchigoPrinting.Models;

public class PreOrderBatchItem
{
    public int Id { get; set; }
    public int PreOrderBatchId { get; set; }
    public int OrderId { get; set; }
    public int QuoteId { get; set; }
    public DateTime AddedAt { get; set; }
    public required string AddedByUserId { get; set; }
    public DateTime? RemovedAt { get; set; }
    public string? RemovedByUserId { get; set; }
    public string? RemovedReason { get; set; }
}
