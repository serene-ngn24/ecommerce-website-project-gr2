using System.ComponentModel.DataAnnotations;

namespace IchigoPrinting.Models;

public class ProductOptionPromotion
{
    public int Id { get; set; }
    public int ProductOptionId { get; set; }
    [MaxLength(64)]
    public required string CampaignCode { get; set; }
    public long PromotionPrice { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }

    public ProductOption ProductOption { get; set; } = null!;
}
