using IchigoPrinting.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace IchigoPrinting.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<BlogEntry> BlogPosts => Set<BlogEntry>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductOption> ProductOptions => Set<ProductOption>();
    public DbSet<ProductOptionPromotion> ProductOptionPromotions => Set<ProductOptionPromotion>();
    public DbSet<UserAddress> UserAddresses => Set<UserAddress>();
    public DbSet<ProductViewHistory> ProductViewHistory => Set<ProductViewHistory>();
    public DbSet<ProductReview> ProductReviews => Set<ProductReview>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderItemRevision> OrderItemRevisions => Set<OrderItemRevision>();
    public DbSet<DesignFile> DesignFiles => Set<DesignFile>();
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<QuoteItem> QuoteItems => Set<QuoteItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Voucher> Vouchers => Set<Voucher>();
    public DbSet<PreOrderBatch> PreOrderBatches => Set<PreOrderBatch>();
    public DbSet<PreOrderBatchItem> PreOrderBatchItems => Set<PreOrderBatchItem>();
    public DbSet<OrderStatusHistory> OrderStatusHistory => Set<OrderStatusHistory>();
    public DbSet<ShippingSettings> ShippingSettings => Set<ShippingSettings>();
    public DbSet<FreeShippingProgram> FreeShippingPrograms => Set<FreeShippingProgram>();
    public DbSet<OrderNotificationRead> OrderNotificationReads => Set<OrderNotificationRead>();
    public DbSet<ChatConversation> ChatConversations => Set<ChatConversation>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(user => user.IsActive).HasDefaultValue(true);
            entity.ToTable("AspNetUsers", table => table.HasCheckConstraint("CK_AspNetUsers_BooleanValues",
                "EmailConfirmed IN (0, 1) AND PhoneNumberConfirmed IN (0, 1) AND TwoFactorEnabled IN (0, 1) " +
                "AND LockoutEnabled IN (0, 1) AND IsActive IN (0, 1)"));
        });

        modelBuilder.ConfigureBlogSchema();
        modelBuilder.ConfigureCatalog();
        modelBuilder.ConfigureCatalogPromotions();
        modelBuilder.ConfigureCustomers();
        modelBuilder.ConfigureOrders();
        modelBuilder.ConfigureShipping();
        modelBuilder.ConfigureDesignAndQuotes();
        modelBuilder.ConfigurePaymentsAndVouchers();
        modelBuilder.ConfigureProduction();
        modelBuilder.Entity<OrderNotificationRead>(entity =>
        {
            entity.HasKey(read => new { read.UserId, read.OrderStatusHistoryId });
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(read => read.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<OrderStatusHistory>().WithMany().HasForeignKey(read => read.OrderStatusHistoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.ConfigureChat();
    }
}

internal sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc),
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

internal sealed class UtcTicksConverter() : ValueConverter<DateTime, long>(
    value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime().Ticks : value.Ticks,
    value => new DateTime(value, DateTimeKind.Utc));
