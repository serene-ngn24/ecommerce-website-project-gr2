namespace IchigoPrinting.Models;

// How the order reaches the customer once the batch is back from Korea.
public enum DeliveryMethod
{
    HomeDelivery = 0,
    StorePickup = 1,
}

/// <summary>
/// Single row (Id = 1) edited on Admin > Giao hàng. Store pickup and the inner Ho Chi Minh City scope use the
/// GHN ward ids listed here; the fallback fees are used only when GHN cannot price an address.
/// </summary>
public class ShippingSettings
{
    public int Id { get; set; }
    public bool PickupEnabled { get; set; } = true;
    public string PickupAddress { get; set; } = "";
    public string PickupHours { get; set; } = "";
    // Comma-separated GHN ward ids (two-level list) counted as inner Ho Chi Minh City.
    public string InnerWardIds { get; set; } = "";
    public long FallbackInnerFee { get; set; } = 25_000;
    public long FallbackOuterFee { get; set; } = 40_000;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedByUserId { get; set; }
}

/// <summary>A free shipping campaign. The quote applies the best active program for the customer.</summary>
public class FreeShippingProgram
{
    public int Id { get; set; }
    public required string Name { get; set; }
    // Quoted goods amount before any voucher, shipping excluded (checkout uses the cart total as the estimate).
    public long MinimumGoodsAmount { get; set; }
    // Null: the whole fee is waived. Otherwise the shop pays at most this amount.
    public long? MaximumSupport { get; set; }
    public bool InnerCityOnly { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
