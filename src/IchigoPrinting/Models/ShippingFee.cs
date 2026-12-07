namespace IchigoPrinting.Models;

public class ShippingFee
{
    public int Id { get; set; }
    public required string RegionCode { get; set; }
    public required string RegionName { get; set; }
    public string? Description { get; set; }
    public long FeeAmount { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
