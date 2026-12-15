using IchigoPrinting.Models;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Data;

internal static class V22ModelConfiguration
{
    internal static void ConfigureCatalog(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Categories", table =>
            {
                table.HasCheckConstraint("CK_Categories_RequiredText", "length(trim(Name)) > 0 AND length(trim(Slug)) > 0 AND Slug = lower(Slug)");
                table.HasCheckConstraint("CK_Categories_BooleanValues", "IsActive IN (0, 1)");
            });
            entity.HasIndex(x => x.Slug).IsUnique();
            entity.Property(x => x.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products", table =>
            {
                table.HasCheckConstraint("CK_Products_RequiredText",
                    "length(trim(Name)) > 0 AND length(trim(Slug)) > 0 AND Slug = lower(Slug)" +
                    " AND length(trim(Description)) > 0 AND length(trim(ImagePath)) > 0");
                table.HasCheckConstraint("CK_Products_BooleanValues", "IsFeatured IN (0, 1) AND IsActive IN (0, 1)");
            });
            entity.HasIndex(x => x.Slug).IsUnique();
            entity.HasIndex(x => x.CategoryId);
            entity.HasIndex(x => new { x.IsActive, x.IsFeatured });
            entity.Property(x => x.IsFeatured).HasDefaultValue(false);
            entity.Property(x => x.IsActive).HasDefaultValue(true);

            entity.HasOne(x => x.Category).WithMany(x => x.Products)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProductOption>(entity =>
        {
            entity.ToTable("ProductOptions", table =>
            {
                table.HasCheckConstraint("CK_ProductOptions_SizeAndMaterial", "length(trim(Size)) > 0 AND length(trim(Material)) > 0");
                table.HasCheckConstraint("CK_ProductOptions_PrintSides", "PrintSides IN (1, 2)");
                table.HasCheckConstraint("CK_ProductOptions_ReferencePrice", "ReferencePrice >= 0");
                table.HasCheckConstraint("CK_ProductOptions_BooleanValues", "IsActive IN (0, 1)");
            });
            entity.HasAlternateKey(x => new { x.Id, x.ProductId });
            entity.HasIndex(x => new { x.ProductId, x.Size, x.Material, x.PrintSides }).IsUnique();
            entity.HasIndex(x => new { x.ProductId, x.IsActive });
            entity.Property(x => x.IsActive).HasDefaultValue(true);

            entity.HasOne(x => x.Product).WithMany(x => x.Options)
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    internal static void ConfigureCustomers(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserAddress>(entity =>
        {
            entity.ToTable("UserAddresses", table =>
            {
                table.HasCheckConstraint("CK_UserAddresses_BooleanValues", "IsDefault IN (0, 1)");
            });
            entity.HasIndex(x => x.UserId);
            entity.HasIndex(x => x.UserId, "UX_UserAddresses_Default").IsUnique().HasFilter("IsDefault = 1");
            entity.Property(x => x.IsDefault).HasDefaultValue(false);

            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProductViewHistory>(entity =>
        {
            entity.ToTable("ProductViewHistory");
            entity.HasKey(x => new { x.UserId, x.ProductId });
            entity.HasIndex(x => new { x.UserId, x.LastViewedAt });
            entity.HasIndex(x => x.ProductId);

            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProductReview>(entity =>
        {
            entity.ToTable("ProductReviews", table =>
            {
                table.HasCheckConstraint("CK_ProductReviews_Rating", "Rating BETWEEN 1 AND 5");
                table.HasCheckConstraint("CK_ProductReviews_BooleanValues", "IsVisible IN (0, 1)");
            });
            entity.HasIndex(x => x.OrderItemId).IsUnique();
            entity.Property(x => x.IsVisible).HasDefaultValue(true);

            entity.HasOne(x => x.OrderItem).WithOne(x => x.Review)
                .HasForeignKey<ProductReview>(x => x.OrderItemId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    internal static void ConfigureOrders(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CartItem>(entity =>
        {
            entity.ToTable("CartItems", table =>
            {
                table.HasCheckConstraint("CK_CartItems_Quantity", "Quantity > 0");
            });
            entity.HasIndex(x => x.UserId);
            entity.HasIndex(x => x.ProductOptionId);
            entity.Property(x => x.ConcurrencyToken).IsConcurrencyToken();

            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ProductOption>().WithMany()
                .HasForeignKey(x => x.ProductOptionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("Orders", table =>
            {
                table.HasCheckConstraint("CK_Orders_Status", "Status BETWEEN 0 AND 13");
                table.HasCheckConstraint("CK_Orders_DeliveryMethod", "DeliveryMethod IN (0, 1)");
                table.HasCheckConstraint("CK_Orders_PickupCode", "PickupCode IS NULL OR length(PickupCode) = 6");
                table.HasCheckConstraint("CK_Orders_Completion", "Status <> 8 OR CompletedAt IS NOT NULL");
                table.HasCheckConstraint("CK_Orders_Cancellation",
                    "Status <> 9 OR (CancelledAt IS NOT NULL AND CancellationReason IS NOT NULL" +
                    " AND length(trim(CancellationReason)) > 0)");
                table.HasCheckConstraint("CK_Orders_Hold", "Status <> 10 OR (HoldReason IS NOT NULL AND length(trim(HoldReason)) > 0)");
                table.HasCheckConstraint("CK_Orders_CheckoutShippingSnapshot",
                    "(ShippingRegionCodeSnapshot IS NULL AND ShippingFeeAmountSnapshot IS NULL) OR " +
                    "(ShippingRegionCodeSnapshot IS NOT NULL AND length(trim(ShippingRegionCodeSnapshot)) > 0 " +
                    "AND ShippingFeeAmountSnapshot IS NOT NULL AND ShippingFeeAmountSnapshot >= 0)");
                table.HasCheckConstraint("CK_Orders_RequestedVoucherCode",
                    "RequestedVoucherCode IS NULL OR " +
                    "(length(trim(RequestedVoucherCode)) BETWEEN 1 AND 128 AND RequestedVoucherCode = upper(RequestedVoucherCode))");
            });
            entity.HasIndex(x => x.OrderCode).IsUnique();
            entity.HasIndex(x => new { x.UserId, x.CheckoutToken }).IsUnique();
            entity.HasIndex(x => new { x.UserId, x.CreatedAt });
            entity.HasIndex(x => new { x.Status, x.CreatedAt });
            entity.Property(x => x.ConcurrencyToken).IsConcurrencyToken();
            entity.Property(x => x.RequestedVoucherCode).HasMaxLength(128);
            entity.Property(x => x.PickupCode).HasMaxLength(6);
            entity.Property(x => x.CarrierStatus).HasMaxLength(64);

            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("OrderItems");
            entity.HasAlternateKey(x => new { x.Id, x.OrderId });
            entity.HasAlternateKey(x => new { x.Id, x.ProductId });
            entity.HasIndex(x => x.OrderId);
            entity.HasIndex(x => x.ProductId);

            entity.HasOne(x => x.Order).WithMany(x => x.Items)
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItemRevision>(entity =>
        {
            entity.ToTable("OrderItemRevisions", table =>
            {
                table.HasCheckConstraint("CK_OrderItemRevisions_RevisionNumber", "RevisionNumber > 0");
                table.HasCheckConstraint("CK_OrderItemRevisions_OrderSpecification", "Quantity > 0 AND ReferenceUnitPriceSnapshot >= 0 AND PrintSidesSnapshot IN (1, 2)");
                table.HasCheckConstraint("CK_OrderItemRevisions_ReviewStatus", "ReviewStatus BETWEEN 0 AND 2");
                table.HasCheckConstraint("CK_OrderItemRevisions_ReviewMetadata", "ReviewStatus = 0 OR (ReviewedByUserId IS NOT NULL AND ReviewedAt IS NOT NULL)");
                table.HasCheckConstraint("CK_OrderItemRevisions_RejectionReason", "ReviewStatus <> 2 OR (RejectionReason IS NOT NULL AND length(trim(RejectionReason)) > 0)");
            });
            entity.HasIndex(x => new { x.OrderItemId, x.RevisionNumber }).IsUnique();
            entity.HasAlternateKey(x => new { x.Id, x.OrderItemId });
            entity.HasIndex(x => x.ReviewStatus);

            entity.HasOne<OrderItem>().WithMany()
                .HasForeignKey(x => new { x.OrderItemId, x.ProductId })
                .HasPrincipalKey(x => new { x.Id, x.ProductId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ProductOption>().WithMany()
                .HasForeignKey(x => new { x.ProductOptionId, x.ProductId })
                .HasPrincipalKey(x => new { x.Id, x.ProductId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany()
                .HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany()
                .HasForeignKey(x => x.ReviewedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    internal static void ConfigureDesignAndQuotes(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DesignFile>(entity =>
        {
            entity.ToTable("DesignFiles", table =>
            {
                table.HasCheckConstraint("CK_DesignFiles_Owner", "(CartItemId IS NULL) <> (OrderItemRevisionId IS NULL)");
                table.HasCheckConstraint("CK_DesignFiles_VersionAndSize", "VersionNumber > 0 AND FileSize > 0");
                table.HasCheckConstraint("CK_DesignFiles_Side", "Side IN (0, 1)");
                table.HasCheckConstraint("CK_DesignFiles_CartReview",
                    "CartItemId IS NULL OR (ReviewStatus = 0 AND ReviewedByUserId IS NULL AND ReviewedAt IS NULL" +
                    " AND RejectionReason IS NULL)");
                table.HasCheckConstraint("CK_DesignFiles_ReviewStatus", "ReviewStatus BETWEEN 0 AND 2");
                table.HasCheckConstraint("CK_DesignFiles_ReviewMetadata", "ReviewStatus = 0 OR (ReviewedByUserId IS NOT NULL AND ReviewedAt IS NOT NULL)");
                table.HasCheckConstraint("CK_DesignFiles_RejectionReason", "ReviewStatus <> 2 OR (RejectionReason IS NOT NULL AND length(trim(RejectionReason)) > 0)");
            });
            entity.HasIndex(x => new { x.CartItemId, x.Side, x.VersionNumber }).IsUnique();
            entity.HasIndex(x => new { x.OrderItemRevisionId, x.Side }).IsUnique();
            entity.HasIndex(x => x.StorageKey);

            entity.HasOne<CartItem>().WithMany().HasForeignKey(x => x.CartItemId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<OrderItemRevision>().WithMany()
                .HasForeignKey(x => x.OrderItemRevisionId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany()
                .HasForeignKey(x => x.UploadedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany()
                .HasForeignKey(x => x.ReviewedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Quote>(entity =>
        {
            entity.ToTable("Quotes", table =>
            {
                table.HasCheckConstraint("CK_Quotes_Status", "Status BETWEEN 0 AND 5");
                table.HasCheckConstraint("CK_Quotes_VersionNumber", "VersionNumber > 0");
                table.HasCheckConstraint("CK_Quotes_Amounts",
                    "Subtotal >= 0 AND DiscountAmount BETWEEN 0 AND Subtotal AND ShippingFeeAmount >= 0" +
                    " AND ImportFeeAmount >= 0 AND VatRatePercent BETWEEN 0 AND 20" +
                    " AND TotalAmount = Subtotal - DiscountAmount + ImportFeeAmount + ShippingFeeAmount");
                table.HasCheckConstraint("CK_Quotes_VoucherSnapshot",
                    "((VoucherId IS NULL) = (VoucherCodeSnapshot IS NULL))" +
                    " AND (VoucherId IS NOT NULL OR DiscountAmount = 0)");
                table.HasCheckConstraint("CK_Quotes_DeliveryAddressSnapshot",
                    "(RecipientNameSnapshot IS NULL AND PhoneNumberSnapshot IS NULL AND ProvinceOrCitySnapshot IS NULL AND WardSnapshot IS NULL AND AddressLineSnapshot IS NULL)" +
                    " OR (RecipientNameSnapshot IS NOT NULL AND length(trim(RecipientNameSnapshot)) > 0" +
                    " AND PhoneNumberSnapshot IS NOT NULL AND length(trim(PhoneNumberSnapshot)) > 0" +
                    " AND ProvinceOrCitySnapshot IS NOT NULL AND length(trim(ProvinceOrCitySnapshot)) > 0" +
                    " AND WardSnapshot IS NOT NULL AND AddressLineSnapshot IS NOT NULL AND length(trim(AddressLineSnapshot)) > 0)");
                table.HasCheckConstraint("CK_Quotes_Accepted", "Status <> 2 OR AcceptedAt IS NOT NULL");
                table.HasCheckConstraint("CK_Quotes_Superseded", "Status <> 4 OR SupersededAt IS NOT NULL");
            });
            entity.HasIndex(x => new { x.OrderId, x.VersionNumber }).IsUnique();
            entity.HasAlternateKey(x => new { x.Id, x.OrderId });
            entity.HasIndex(x => new { x.OrderId, x.Status });
            entity.HasIndex(x => x.OrderId, "UX_Quotes_Active").IsUnique().HasFilter("Status IN (0, 1, 2)");
            entity.Property(x => x.DiscountAmount).HasDefaultValue(0L);
            entity.Property(x => x.RecipientNameSnapshot).HasMaxLength(200);
            entity.Property(x => x.PhoneNumberSnapshot).HasMaxLength(32);
            entity.Property(x => x.ProvinceOrCitySnapshot).HasMaxLength(200);
            entity.Property(x => x.WardSnapshot).HasMaxLength(200);
            entity.Property(x => x.AddressLineSnapshot).HasMaxLength(500);

            entity.HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Voucher>().WithMany().HasForeignKey(x => x.VoucherId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany()
                .HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<QuoteItem>(entity =>
        {
            entity.ToTable("QuoteItems", table =>
            {
                table.HasCheckConstraint("CK_QuoteItems_Amounts", "UnitPrice >= 0 AND LineTotal >= 0");
            });
            entity.HasIndex(x => new { x.QuoteId, x.OrderItemId }).IsUnique();
            entity.HasIndex(x => x.OrderItemRevisionId);

            entity.HasOne<Quote>().WithMany()
                .HasForeignKey(x => new { x.QuoteId, x.OrderId })
                .HasPrincipalKey(x => new { x.Id, x.OrderId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<OrderItem>().WithMany()
                .HasForeignKey(x => new { x.OrderItemId, x.OrderId })
                .HasPrincipalKey(x => new { x.Id, x.OrderId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<OrderItemRevision>().WithMany()
                .HasForeignKey(x => new { x.OrderItemRevisionId, x.OrderItemId })
                .HasPrincipalKey(x => new { x.Id, x.OrderItemId })
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    internal static void ConfigurePaymentsAndVouchers(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("Payments", table =>
            {
                table.HasCheckConstraint("CK_Payments_Status", "Status BETWEEN 0 AND 5 AND ReconciliationStatus BETWEEN 0 AND 2");
                table.HasCheckConstraint("CK_Payments_Amounts", "Amount > 0 AND Currency = 'VND' AND (ReceivedAmount IS NULL OR ReceivedAmount >= 0)");
                table.HasCheckConstraint("CK_Payments_Succeeded",
                    "Status <> 1 OR (ReceivedAmount IS NOT NULL AND ReceivedAmount = Amount" +
                    " AND ReceivedCurrency IS NOT NULL AND ReceivedCurrency = Currency AND VerifiedAt IS NOT NULL)");
                table.HasCheckConstraint("CK_Payments_ReceivedUnapplied",
                    "Status <> 5 OR (ReceivedAmount IS NOT NULL AND ReceivedCurrency IS NOT NULL" +
                    " AND length(trim(ReceivedCurrency)) > 0 AND VerifiedAt IS NOT NULL)");
                table.HasCheckConstraint("CK_Payments_Resolution",
                    "ReconciliationStatus <> 2 OR (ResolvedAt IS NOT NULL AND ResolvedByUserId IS NOT NULL" +
                    " AND ReconciliationNote IS NOT NULL AND length(trim(ReconciliationNote)) > 0)");
            });
            entity.HasIndex(x => x.PaymentCode).IsUnique();
            entity.HasIndex(x => x.IdempotencyKey).IsUnique();
            entity.HasIndex(x => new { x.Provider, x.ProviderTransactionId }).IsUnique().HasFilter("ProviderTransactionId IS NOT NULL");
            entity.HasIndex(x => new { x.QuoteId, x.Status });
            entity.HasIndex(x => x.ReconciliationStatus);
            entity.HasIndex(x => x.CreatedAt);
            entity.HasIndex(x => x.QuoteId, "UX_Payments_Pending").IsUnique().HasFilter("Status = 0");
            entity.HasIndex(x => x.QuoteId, "UX_Payments_Succeeded").IsUnique().HasFilter("Status = 1");
            entity.Property(x => x.Currency).HasDefaultValue("VND");

            entity.HasOne<Quote>().WithMany().HasForeignKey(x => x.QuoteId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany()
                .HasForeignKey(x => x.ResolvedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Voucher>(entity =>
        {
            entity.ToTable("Vouchers", table =>
            {
                table.HasCheckConstraint("CK_Vouchers_Discount",
                    "DiscountType IN (0, 1) AND DiscountValue > 0 AND (DiscountType <> 0 OR DiscountValue <= 100)" +
                    " AND MinimumOrderAmount >= 0");
                table.HasCheckConstraint("CK_Vouchers_Limits",
                    "(MaximumDiscountAmount IS NULL OR MaximumDiscountAmount > 0)" +
                    " AND (UsageLimit IS NULL OR UsageLimit > 0) AND (PerUserLimit IS NULL OR PerUserLimit > 0)");
                table.HasCheckConstraint("CK_Vouchers_Period", "EndAt > StartAt");
                table.HasCheckConstraint("CK_Vouchers_Code", "length(trim(Code)) > 0 AND Code = upper(Code)");
                table.HasCheckConstraint("CK_Vouchers_BooleanValues", "IsPublic IN (0, 1) AND IsActive IN (0, 1)");
            });
            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasIndex(x => new { x.IsActive, x.StartAt, x.EndAt });
            entity.Property(x => x.IsActive).HasDefaultValue(true);
            entity.Property(x => x.Code).UseCollation("NOCASE");
        });
    }

    internal static void ConfigureProduction(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PreOrderBatch>(entity =>
        {
            entity.ToTable("PreOrderBatches", table =>
            {
                table.HasCheckConstraint("CK_PreOrderBatches_Status", "Status BETWEEN 0 AND 3");
                table.HasCheckConstraint("CK_PreOrderBatches_Period", "CloseAt > OpenAt");
                table.HasCheckConstraint("CK_PreOrderBatches_Closure", "Status <> 2 OR (ClosedAt IS NOT NULL AND ClosedByUserId IS NOT NULL)");
                table.HasCheckConstraint("CK_PreOrderBatches_Export", "ExportedAt IS NULL OR Status = 2");
            });
            entity.HasIndex(x => x.BatchCode).IsUnique();
            entity.HasIndex(x => new { x.Status, x.OpenAt, x.CloseAt });
            entity.Property(x => x.ConcurrencyToken).IsConcurrencyToken();

            entity.HasOne<ApplicationUser>().WithMany()
                .HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany()
                .HasForeignKey(x => x.ClosedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany()
                .HasForeignKey(x => x.ExportedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PreOrderBatchItem>(entity =>
        {
            entity.ToTable("PreOrderBatchItems", table =>
            {
                table.HasCheckConstraint("CK_PreOrderBatchItems_Removal",
                    "(RemovedAt IS NULL AND RemovedByUserId IS NULL AND RemovedReason IS NULL) OR (RemovedAt IS NOT NULL" +
                    " AND RemovedReason IS NOT NULL AND length(trim(RemovedReason)) > 0)");
            });
            entity.HasIndex(x => new { x.PreOrderBatchId, x.RemovedAt });
            entity.HasIndex(x => x.QuoteId);
            entity.HasIndex(x => x.OrderId, "UX_PreOrderBatchItems_Active").IsUnique().HasFilter("RemovedAt IS NULL");

            entity.HasOne<PreOrderBatch>().WithMany()
                .HasForeignKey(x => x.PreOrderBatchId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Quote>().WithMany()
                .HasForeignKey(x => new { x.QuoteId, x.OrderId })
                .HasPrincipalKey(x => new { x.Id, x.OrderId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany()
                .HasForeignKey(x => x.AddedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany()
                .HasForeignKey(x => x.RemovedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderStatusHistory>(entity =>
        {
            entity.ToTable("OrderStatusHistory", table =>
            {
                table.HasCheckConstraint("CK_OrderStatusHistory_Status", "(PreviousStatus IS NULL OR PreviousStatus BETWEEN 0 AND 13) AND NewStatus BETWEEN 0 AND 13");
                table.HasCheckConstraint("CK_OrderStatusHistory_ProgressNote",
                    "PreviousStatus IS NULL OR PreviousStatus <> NewStatus OR (Note IS NOT NULL" +
                    " AND length(trim(Note)) > 0)");
            });
            entity.HasIndex(x => new { x.OrderId, x.ChangedAt });

            entity.HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany()
                .HasForeignKey(x => x.ChangedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    internal static void ConfigureShipping(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ShippingSettings>(entity =>
        {
            entity.ToTable("ShippingSettings", table =>
            {
                table.HasCheckConstraint("CK_ShippingSettings_Single", "Id = 1");
                table.HasCheckConstraint("CK_ShippingSettings_Fees", "FallbackInnerFee >= 0 AND FallbackOuterFee >= 0");
            });
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.PickupAddress).HasMaxLength(300);
            entity.Property(x => x.PickupHours).HasMaxLength(200);
            entity.Property(x => x.UpdatedByUserId).HasMaxLength(450);
        });

        modelBuilder.Entity<FreeShippingProgram>(entity =>
        {
            entity.ToTable("FreeShippingPrograms", table =>
            {
                table.HasCheckConstraint("CK_FreeShippingPrograms_Amounts",
                    "MinimumGoodsAmount >= 0 AND (MaximumSupport IS NULL OR MaximumSupport > 0)");
                table.HasCheckConstraint("CK_FreeShippingPrograms_Window", "EndAt > StartAt");
            });
            entity.Property(x => x.Name).HasMaxLength(200);
            entity.HasIndex(x => new { x.IsActive, x.StartAt, x.EndAt });
        });
    }
}
