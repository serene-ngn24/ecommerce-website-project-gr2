namespace IchigoPrinting.Models;

public class Payment
{
    public int Id { get; set; }
    public int QuoteId { get; set; }
    public required string PaymentCode { get; set; }
    public required string Provider { get; set; }
    public string? ProviderTransactionId { get; set; }
    public required string IdempotencyKey { get; set; }
    public long Amount { get; set; }
    public long? ReceivedAmount { get; set; }
    public string Currency { get; set; } = "VND";
    public string? ReceivedCurrency { get; set; }
    public PaymentStatus Status { get; set; }
    public ReconciliationStatus ReconciliationStatus { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public string? FailureReason { get; set; }
    public string? ReconciliationNote { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? ResolvedByUserId { get; set; }
}
