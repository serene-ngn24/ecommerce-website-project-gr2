using IchigoPrinting.Models;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Data;

internal static class CatalogPromotionConfiguration
{
    internal static void ConfigureCatalogPromotions(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProductOptionPromotion>(entity =>
        {
            entity.ToTable("ProductOptionPromotions", table =>
            {
                table.HasCheckConstraint("CK_ProductOptionPromotions_CampaignCode",
                    "length(trim(CampaignCode)) BETWEEN 1 AND 64");
                table.HasCheckConstraint("CK_ProductOptionPromotions_PromotionPrice",
                    "typeof(PromotionPrice) = 'integer' AND PromotionPrice >= 0");
                table.HasCheckConstraint("CK_ProductOptionPromotions_Validity",
                    "typeof(StartsAtUtc) = 'integer' AND typeof(EndsAtUtc) = 'integer' " +
                    "AND StartsAtUtc >= 0 AND StartsAtUtc < EndsAtUtc AND EndsAtUtc <= 3155378975999999999");
            });
            entity.Property(x => x.StartsAtUtc).HasConversion<UtcTicksConverter>();
            entity.Property(x => x.EndsAtUtc).HasConversion<UtcTicksConverter>();
            entity.HasIndex(x => new { x.ProductOptionId, x.StartsAtUtc, x.EndsAtUtc });
            entity.HasOne(x => x.ProductOption).WithMany(x => x.Promotions)
                .HasForeignKey(x => x.ProductOptionId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
