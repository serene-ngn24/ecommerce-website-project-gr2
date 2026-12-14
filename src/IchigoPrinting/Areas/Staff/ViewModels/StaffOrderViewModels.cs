using IchigoPrinting.Models;

namespace IchigoPrinting.Areas.Staff.ViewModels;

public sealed record StaffOrderPage(IReadOnlyList<StaffOrderRow> Orders, string? Status, int Page, int PageCount, int TotalCount);
public sealed record StaffOrderRow(int OrderId, string OrderCode, string CustomerName, DateTime CreatedAt, string Status, int? LatestQuoteVersion, string? LatestQuoteStatus, long? LatestQuoteTotal);
public sealed record StaffOrderDetails(int OrderId, string OrderCode, string CustomerName, DateTime CreatedAt, DateTime? UpdatedAt, string Status, bool CanReviewDesigns, string RecipientName, string PhoneNumber, string Email, string DeliveryAddress, string? CustomerNote, string? RequestedVoucherCode, IReadOnlyList<StaffOrderItem> Items, IReadOnlyList<StaffOrderHistory> History, IReadOnlyList<StaffQuoteSummary> Quotes)
{
    public IReadOnlyList<StaffOrderProgressOption> ProgressOptions { get; init; } = [];
    public string? TrackingNumber { get; init; }
    public DateTime? EstimatedDeliveryAt { get; init; }
    // The order row, for the delivery summary and editor shared with the customer page.
    public Order? Order { get; init; }
    public bool CarrierConfigured { get; init; }
}
public sealed record StaffOrderProgressOption(OrderStatus Value, string Label);
public sealed record StaffOrderItem(int OrderItemId, IReadOnlyList<StaffOrderRevision> Revisions);
public sealed record StaffOrderRevision(int RevisionId, int RevisionNumber, bool IsLatest, string ProductName, string Size, string Material, int PrintSides, long ReferenceUnitPrice, int Quantity, string? CustomerNote, string ReviewStatus, string? RejectionReason, string? ReviewedBy, DateTime? ReviewedAt, IReadOnlyList<StaffDesignFile> Files);
public sealed record StaffDesignFile(int Id, string Name, string Side, int VersionNumber, long Size, string ReviewStatus, bool CanReview, string? RejectionReason, DateTime UploadedAt);
public sealed record StaffOrderHistory(string? PreviousStatus, string NewStatus, string? ChangedBy, DateTime ChangedAt, string? Note);
public sealed record StaffQuoteSummary(int VersionNumber, string Status, long Subtotal, long DiscountAmount, long ShippingFeeAmount, long TotalAmount, DateTime CreatedAt, DateTime? SentAt, DateTime? AcceptedAt);
