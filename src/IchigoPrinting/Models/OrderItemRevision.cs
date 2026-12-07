namespace IchigoPrinting.Models;

public class OrderItemRevision
{
    public int Id { get; set; }
    public int OrderItemId { get; set; }
    public int ProductId { get; set; }
    public int ProductOptionId { get; set; }
    public int RevisionNumber { get; set; }
    public required string ProductNameSnapshot { get; set; }
    public required string SizeSnapshot { get; set; }
    public required string MaterialSnapshot { get; set; }
    public int PrintSidesSnapshot { get; set; }
    public long ReferenceUnitPriceSnapshot { get; set; }
    public int Quantity { get; set; }
    public string? CustomerNote { get; set; }
    public DesignReviewStatus ReviewStatus { get; set; }
    public string? RejectionReason { get; set; }
    public string? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public required string CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
}
