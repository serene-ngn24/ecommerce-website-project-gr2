namespace IchigoPrinting.Models;

public class Order
{
    public int Id { get; set; }
    public required string OrderCode { get; set; }
    public required string UserId { get; set; }
    public required string CheckoutToken { get; set; }
    public required string RecipientName { get; set; }
    public required string PhoneNumber { get; set; }
    public required string Email { get; set; }
    public required string ProvinceOrCity { get; set; }
    public required string Ward { get; set; }
    public required string AddressLine { get; set; }
    public string? ShippingRegionCodeSnapshot { get; set; }
    public long? ShippingFeeAmountSnapshot { get; set; }
    public string? RequestedVoucherCode { get; set; }
    public OrderStatus Status { get; set; }
    public string? CustomerNote { get; set; }
    public string? HoldReason { get; set; }
    public DateTime? EstimatedDeliveryAt { get; set; }
    public string? TrackingNumber { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }
    public string ConcurrencyToken { get; set; } = Guid.NewGuid().ToString("N");

    public ICollection<OrderItem> Items { get; } = new List<OrderItem>();
}
