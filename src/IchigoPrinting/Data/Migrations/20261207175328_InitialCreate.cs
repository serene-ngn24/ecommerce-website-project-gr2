using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IchigoPrinting.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    FullName = table.Column<string>(type: "TEXT", nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    UserName = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "INTEGER", nullable: false),
                    PasswordHash = table.Column<string>(type: "TEXT", nullable: true),
                    SecurityStamp = table.Column<string>(type: "TEXT", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "TEXT", nullable: true),
                    PhoneNumber = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "INTEGER", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                    table.CheckConstraint("CK_AspNetUsers_BooleanValues", "EmailConfirmed IN (0, 1) AND PhoneNumberConfirmed IN (0, 1) AND TwoFactorEnabled IN (0, 1) AND LockoutEnabled IN (0, 1) AND IsActive IN (0, 1)");
                });

            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Slug = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                    table.CheckConstraint("CK_Categories_BooleanValues", "IsActive IN (0, 1)");
                    table.CheckConstraint("CK_Categories_RequiredText", "length(trim(Name)) > 0 AND length(trim(Slug)) > 0 AND Slug = lower(Slug)");
                });

            migrationBuilder.CreateTable(
                name: "ShippingFees",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RegionCode = table.Column<string>(type: "TEXT", nullable: false),
                    RegionName = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    FeeAmount = table.Column<long>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShippingFees", x => x.Id);
                    table.CheckConstraint("CK_ShippingFees_BooleanValues", "IsActive IN (0, 1)");
                    table.CheckConstraint("CK_ShippingFees_FeeAmount", "FeeAmount >= 0");
                });

            migrationBuilder.CreateTable(
                name: "Vouchers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", nullable: false, collation: "NOCASE"),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    DiscountType = table.Column<int>(type: "INTEGER", nullable: false),
                    DiscountValue = table.Column<long>(type: "INTEGER", nullable: false),
                    MinimumOrderAmount = table.Column<long>(type: "INTEGER", nullable: false),
                    MaximumDiscountAmount = table.Column<long>(type: "INTEGER", nullable: true),
                    UsageLimit = table.Column<int>(type: "INTEGER", nullable: true),
                    PerUserLimit = table.Column<int>(type: "INTEGER", nullable: true),
                    StartAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EndAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    IsPublic = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vouchers", x => x.Id);
                    table.CheckConstraint("CK_Vouchers_BooleanValues", "IsPublic IN (0, 1) AND IsActive IN (0, 1)");
                    table.CheckConstraint("CK_Vouchers_Code", "length(trim(Code)) > 0 AND Code = upper(Code)");
                    table.CheckConstraint("CK_Vouchers_Discount", "DiscountType IN (0, 1) AND DiscountValue > 0 AND (DiscountType <> 0 OR DiscountValue <= 100) AND MinimumOrderAmount >= 0");
                    table.CheckConstraint("CK_Vouchers_Limits", "(MaximumDiscountAmount IS NULL OR MaximumDiscountAmount > 0) AND (UsageLimit IS NULL OR UsageLimit > 0) AND (PerUserLimit IS NULL OR PerUserLimit > 0)");
                    table.CheckConstraint("CK_Vouchers_Period", "EndAt > StartAt");
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RoleId = table.Column<string>(type: "TEXT", nullable: false),
                    ClaimType = table.Column<string>(type: "TEXT", nullable: true),
                    ClaimValue = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    ClaimType = table.Column<string>(type: "TEXT", nullable: true),
                    ClaimValue = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    ProviderKey = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "TEXT", nullable: true),
                    UserId = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    RoleId = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    LoginProvider = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    Value = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Orders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OrderCode = table.Column<string>(type: "TEXT", nullable: false),
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    CheckoutToken = table.Column<string>(type: "TEXT", nullable: false),
                    RecipientName = table.Column<string>(type: "TEXT", nullable: false),
                    PhoneNumber = table.Column<string>(type: "TEXT", nullable: false),
                    Email = table.Column<string>(type: "TEXT", nullable: false),
                    ProvinceOrCity = table.Column<string>(type: "TEXT", nullable: false),
                    Ward = table.Column<string>(type: "TEXT", nullable: false),
                    AddressLine = table.Column<string>(type: "TEXT", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    CustomerNote = table.Column<string>(type: "TEXT", nullable: true),
                    HoldReason = table.Column<string>(type: "TEXT", nullable: true),
                    EstimatedDeliveryAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    TrackingNumber = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CancellationReason = table.Column<string>(type: "TEXT", nullable: true),
                    ConcurrencyToken = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Orders", x => x.Id);
                    table.CheckConstraint("CK_Orders_Cancellation", "Status <> 9 OR (CancelledAt IS NOT NULL AND CancellationReason IS NOT NULL AND length(trim(CancellationReason)) > 0)");
                    table.CheckConstraint("CK_Orders_Completion", "Status <> 8 OR CompletedAt IS NOT NULL");
                    table.CheckConstraint("CK_Orders_Hold", "Status <> 10 OR (HoldReason IS NOT NULL AND length(trim(HoldReason)) > 0)");
                    table.CheckConstraint("CK_Orders_Status", "Status BETWEEN 0 AND 10");
                    table.ForeignKey(
                        name: "FK_Orders_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PreOrderBatches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    BatchCode = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    OpenAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CloseAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "TEXT", nullable: false),
                    ClosedByUserId = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ExportedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ExportedByUserId = table.Column<string>(type: "TEXT", nullable: true),
                    ConcurrencyToken = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PreOrderBatches", x => x.Id);
                    table.CheckConstraint("CK_PreOrderBatches_Closure", "Status <> 2 OR (ClosedAt IS NOT NULL AND ClosedByUserId IS NOT NULL)");
                    table.CheckConstraint("CK_PreOrderBatches_Export", "ExportedAt IS NULL OR Status = 2");
                    table.CheckConstraint("CK_PreOrderBatches_Period", "CloseAt > OpenAt");
                    table.CheckConstraint("CK_PreOrderBatches_Status", "Status BETWEEN 0 AND 3");
                    table.ForeignKey(
                        name: "FK_PreOrderBatches_AspNetUsers_ClosedByUserId",
                        column: x => x.ClosedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PreOrderBatches_AspNetUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PreOrderBatches_AspNetUsers_ExportedByUserId",
                        column: x => x.ExportedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserAddresses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    RecipientName = table.Column<string>(type: "TEXT", nullable: false),
                    PhoneNumber = table.Column<string>(type: "TEXT", nullable: false),
                    ProvinceOrCity = table.Column<string>(type: "TEXT", nullable: false),
                    Ward = table.Column<string>(type: "TEXT", nullable: false),
                    AddressLine = table.Column<string>(type: "TEXT", nullable: false),
                    IsDefault = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserAddresses", x => x.Id);
                    table.CheckConstraint("CK_UserAddresses_BooleanValues", "IsDefault IN (0, 1)");
                    table.ForeignKey(
                        name: "FK_UserAddresses_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Products",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CategoryId = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Slug = table.Column<string>(type: "TEXT", maxLength: 220, nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    ImagePath = table.Column<string>(type: "TEXT", nullable: false),
                    MockupFrontPath = table.Column<string>(type: "TEXT", nullable: true),
                    MockupBackPath = table.Column<string>(type: "TEXT", nullable: true),
                    IsFeatured = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products", x => x.Id);
                    table.CheckConstraint("CK_Products_BooleanValues", "IsFeatured IN (0, 1) AND IsActive IN (0, 1)");
                    table.CheckConstraint("CK_Products_RequiredText", "length(trim(Name)) > 0 AND length(trim(Slug)) > 0 AND Slug = lower(Slug) AND length(trim(Description)) > 0 AND length(trim(ImagePath)) > 0");
                    table.ForeignKey(
                        name: "FK_Products_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderStatusHistory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OrderId = table.Column<int>(type: "INTEGER", nullable: false),
                    PreviousStatus = table.Column<int>(type: "INTEGER", nullable: true),
                    NewStatus = table.Column<int>(type: "INTEGER", nullable: false),
                    ChangedByUserId = table.Column<string>(type: "TEXT", nullable: true),
                    ChangedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Note = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderStatusHistory", x => x.Id);
                    table.CheckConstraint("CK_OrderStatusHistory_ProgressNote", "PreviousStatus IS NULL OR PreviousStatus <> NewStatus OR (Note IS NOT NULL AND length(trim(Note)) > 0)");
                    table.CheckConstraint("CK_OrderStatusHistory_Status", "(PreviousStatus IS NULL OR PreviousStatus BETWEEN 0 AND 10) AND NewStatus BETWEEN 0 AND 10");
                    table.ForeignKey(
                        name: "FK_OrderStatusHistory_AspNetUsers_ChangedByUserId",
                        column: x => x.ChangedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderStatusHistory_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Quotes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OrderId = table.Column<int>(type: "INTEGER", nullable: false),
                    VersionNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    Subtotal = table.Column<long>(type: "INTEGER", nullable: false),
                    DiscountAmount = table.Column<long>(type: "INTEGER", nullable: false, defaultValue: 0L),
                    ShippingFeeId = table.Column<int>(type: "INTEGER", nullable: true),
                    ShippingRegionCodeSnapshot = table.Column<string>(type: "TEXT", nullable: false),
                    ShippingFeeAmount = table.Column<long>(type: "INTEGER", nullable: false),
                    VoucherId = table.Column<int>(type: "INTEGER", nullable: true),
                    VoucherCodeSnapshot = table.Column<string>(type: "TEXT", nullable: true),
                    TotalAmount = table.Column<long>(type: "INTEGER", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    SentAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    AcceptedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    RejectedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    SupersededAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Note = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Quotes", x => x.Id);
                    table.UniqueConstraint("AK_Quotes_Id_OrderId", x => new { x.Id, x.OrderId });
                    table.CheckConstraint("CK_Quotes_Accepted", "Status <> 2 OR AcceptedAt IS NOT NULL");
                    table.CheckConstraint("CK_Quotes_Amounts", "Subtotal >= 0 AND DiscountAmount BETWEEN 0 AND Subtotal AND ShippingFeeAmount >= 0 AND TotalAmount = Subtotal - DiscountAmount + ShippingFeeAmount");
                    table.CheckConstraint("CK_Quotes_Status", "Status BETWEEN 0 AND 5");
                    table.CheckConstraint("CK_Quotes_Superseded", "Status <> 4 OR SupersededAt IS NOT NULL");
                    table.CheckConstraint("CK_Quotes_VersionNumber", "VersionNumber > 0");
                    table.CheckConstraint("CK_Quotes_VoucherSnapshot", "((VoucherId IS NULL) = (VoucherCodeSnapshot IS NULL)) AND (VoucherId IS NOT NULL OR DiscountAmount = 0)");
                    table.ForeignKey(
                        name: "FK_Quotes_AspNetUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Quotes_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Quotes_ShippingFees_ShippingFeeId",
                        column: x => x.ShippingFeeId,
                        principalTable: "ShippingFees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Quotes_Vouchers_VoucherId",
                        column: x => x.VoucherId,
                        principalTable: "Vouchers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OrderId = table.Column<int>(type: "INTEGER", nullable: false),
                    ProductId = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderItems", x => x.Id);
                    table.UniqueConstraint("AK_OrderItems_Id_OrderId", x => new { x.Id, x.OrderId });
                    table.UniqueConstraint("AK_OrderItems_Id_ProductId", x => new { x.Id, x.ProductId });
                    table.ForeignKey(
                        name: "FK_OrderItems_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderItems_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductOptions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProductId = table.Column<int>(type: "INTEGER", nullable: false),
                    Size = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Material = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    PrintSides = table.Column<int>(type: "INTEGER", nullable: false),
                    ReferencePrice = table.Column<long>(type: "INTEGER", nullable: false),
                    MockupFrontPath = table.Column<string>(type: "TEXT", nullable: true),
                    MockupBackPath = table.Column<string>(type: "TEXT", nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductOptions", x => x.Id);
                    table.UniqueConstraint("AK_ProductOptions_Id_ProductId", x => new { x.Id, x.ProductId });
                    table.CheckConstraint("CK_ProductOptions_BooleanValues", "IsActive IN (0, 1)");
                    table.CheckConstraint("CK_ProductOptions_PrintSides", "PrintSides IN (1, 2)");
                    table.CheckConstraint("CK_ProductOptions_ReferencePrice", "ReferencePrice >= 0");
                    table.CheckConstraint("CK_ProductOptions_SizeAndMaterial", "length(trim(Size)) > 0 AND length(trim(Material)) > 0");
                    table.ForeignKey(
                        name: "FK_ProductOptions_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductViewHistory",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    ProductId = table.Column<int>(type: "INTEGER", nullable: false),
                    LastViewedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductViewHistory", x => new { x.UserId, x.ProductId });
                    table.ForeignKey(
                        name: "FK_ProductViewHistory_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductViewHistory_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Payments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    QuoteId = table.Column<int>(type: "INTEGER", nullable: false),
                    PaymentCode = table.Column<string>(type: "TEXT", nullable: false),
                    Provider = table.Column<string>(type: "TEXT", nullable: false),
                    ProviderTransactionId = table.Column<string>(type: "TEXT", nullable: true),
                    IdempotencyKey = table.Column<string>(type: "TEXT", nullable: false),
                    Amount = table.Column<long>(type: "INTEGER", nullable: false),
                    ReceivedAmount = table.Column<long>(type: "INTEGER", nullable: true),
                    Currency = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "VND"),
                    ReceivedCurrency = table.Column<string>(type: "TEXT", nullable: true),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    ReconciliationStatus = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    PaidAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    VerifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    FailureReason = table.Column<string>(type: "TEXT", nullable: true),
                    ReconciliationNote = table.Column<string>(type: "TEXT", nullable: true),
                    ResolvedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ResolvedByUserId = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Payments", x => x.Id);
                    table.CheckConstraint("CK_Payments_Amounts", "Amount > 0 AND Currency = 'VND' AND (ReceivedAmount IS NULL OR ReceivedAmount >= 0)");
                    table.CheckConstraint("CK_Payments_ReceivedUnapplied", "Status <> 5 OR (ReceivedAmount IS NOT NULL AND ReceivedCurrency IS NOT NULL AND length(trim(ReceivedCurrency)) > 0 AND VerifiedAt IS NOT NULL)");
                    table.CheckConstraint("CK_Payments_Resolution", "ReconciliationStatus <> 2 OR (ResolvedAt IS NOT NULL AND ResolvedByUserId IS NOT NULL AND ReconciliationNote IS NOT NULL AND length(trim(ReconciliationNote)) > 0)");
                    table.CheckConstraint("CK_Payments_Status", "Status BETWEEN 0 AND 5 AND ReconciliationStatus BETWEEN 0 AND 2");
                    table.CheckConstraint("CK_Payments_Succeeded", "Status <> 1 OR (ReceivedAmount IS NOT NULL AND ReceivedAmount = Amount AND ReceivedCurrency IS NOT NULL AND ReceivedCurrency = Currency AND VerifiedAt IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_Payments_AspNetUsers_ResolvedByUserId",
                        column: x => x.ResolvedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Payments_Quotes_QuoteId",
                        column: x => x.QuoteId,
                        principalTable: "Quotes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PreOrderBatchItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PreOrderBatchId = table.Column<int>(type: "INTEGER", nullable: false),
                    OrderId = table.Column<int>(type: "INTEGER", nullable: false),
                    QuoteId = table.Column<int>(type: "INTEGER", nullable: false),
                    AddedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    AddedByUserId = table.Column<string>(type: "TEXT", nullable: false),
                    RemovedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    RemovedByUserId = table.Column<string>(type: "TEXT", nullable: true),
                    RemovedReason = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PreOrderBatchItems", x => x.Id);
                    table.CheckConstraint("CK_PreOrderBatchItems_Removal", "(RemovedAt IS NULL AND RemovedByUserId IS NULL AND RemovedReason IS NULL) OR (RemovedAt IS NOT NULL AND RemovedReason IS NOT NULL AND length(trim(RemovedReason)) > 0)");
                    table.ForeignKey(
                        name: "FK_PreOrderBatchItems_AspNetUsers_AddedByUserId",
                        column: x => x.AddedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PreOrderBatchItems_AspNetUsers_RemovedByUserId",
                        column: x => x.RemovedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PreOrderBatchItems_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PreOrderBatchItems_PreOrderBatches_PreOrderBatchId",
                        column: x => x.PreOrderBatchId,
                        principalTable: "PreOrderBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PreOrderBatchItems_Quotes_QuoteId_OrderId",
                        columns: x => new { x.QuoteId, x.OrderId },
                        principalTable: "Quotes",
                        principalColumns: new[] { "Id", "OrderId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductReviews",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OrderItemId = table.Column<int>(type: "INTEGER", nullable: false),
                    Rating = table.Column<int>(type: "INTEGER", nullable: false),
                    Comment = table.Column<string>(type: "TEXT", nullable: true),
                    IsVisible = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductReviews", x => x.Id);
                    table.CheckConstraint("CK_ProductReviews_BooleanValues", "IsVisible IN (0, 1)");
                    table.CheckConstraint("CK_ProductReviews_Rating", "Rating BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_ProductReviews_OrderItems_OrderItemId",
                        column: x => x.OrderItemId,
                        principalTable: "OrderItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CartItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    ProductOptionId = table.Column<int>(type: "INTEGER", nullable: false),
                    Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    CustomerNote = table.Column<string>(type: "TEXT", nullable: true),
                    ConcurrencyToken = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CartItems", x => x.Id);
                    table.CheckConstraint("CK_CartItems_Quantity", "Quantity > 0");
                    table.ForeignKey(
                        name: "FK_CartItems_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CartItems_ProductOptions_ProductOptionId",
                        column: x => x.ProductOptionId,
                        principalTable: "ProductOptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderItemRevisions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OrderItemId = table.Column<int>(type: "INTEGER", nullable: false),
                    ProductId = table.Column<int>(type: "INTEGER", nullable: false),
                    ProductOptionId = table.Column<int>(type: "INTEGER", nullable: false),
                    RevisionNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    ProductNameSnapshot = table.Column<string>(type: "TEXT", nullable: false),
                    SizeSnapshot = table.Column<string>(type: "TEXT", nullable: false),
                    MaterialSnapshot = table.Column<string>(type: "TEXT", nullable: false),
                    PrintSidesSnapshot = table.Column<int>(type: "INTEGER", nullable: false),
                    ReferenceUnitPriceSnapshot = table.Column<long>(type: "INTEGER", nullable: false),
                    Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    CustomerNote = table.Column<string>(type: "TEXT", nullable: true),
                    ReviewStatus = table.Column<int>(type: "INTEGER", nullable: false),
                    RejectionReason = table.Column<string>(type: "TEXT", nullable: true),
                    ReviewedByUserId = table.Column<string>(type: "TEXT", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CreatedByUserId = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderItemRevisions", x => x.Id);
                    table.UniqueConstraint("AK_OrderItemRevisions_Id_OrderItemId", x => new { x.Id, x.OrderItemId });
                    table.CheckConstraint("CK_OrderItemRevisions_OrderSpecification", "Quantity > 0 AND ReferenceUnitPriceSnapshot >= 0 AND PrintSidesSnapshot IN (1, 2)");
                    table.CheckConstraint("CK_OrderItemRevisions_RejectionReason", "ReviewStatus <> 2 OR (RejectionReason IS NOT NULL AND length(trim(RejectionReason)) > 0)");
                    table.CheckConstraint("CK_OrderItemRevisions_ReviewMetadata", "ReviewStatus = 0 OR (ReviewedByUserId IS NOT NULL AND ReviewedAt IS NOT NULL)");
                    table.CheckConstraint("CK_OrderItemRevisions_ReviewStatus", "ReviewStatus BETWEEN 0 AND 2");
                    table.CheckConstraint("CK_OrderItemRevisions_RevisionNumber", "RevisionNumber > 0");
                    table.ForeignKey(
                        name: "FK_OrderItemRevisions_AspNetUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderItemRevisions_AspNetUsers_ReviewedByUserId",
                        column: x => x.ReviewedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderItemRevisions_OrderItems_OrderItemId_ProductId",
                        columns: x => new { x.OrderItemId, x.ProductId },
                        principalTable: "OrderItems",
                        principalColumns: new[] { "Id", "ProductId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderItemRevisions_ProductOptions_ProductOptionId_ProductId",
                        columns: x => new { x.ProductOptionId, x.ProductId },
                        principalTable: "ProductOptions",
                        principalColumns: new[] { "Id", "ProductId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DesignFiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CartItemId = table.Column<int>(type: "INTEGER", nullable: true),
                    OrderItemRevisionId = table.Column<int>(type: "INTEGER", nullable: true),
                    Side = table.Column<int>(type: "INTEGER", nullable: false),
                    VersionNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    OriginalFileName = table.Column<string>(type: "TEXT", nullable: false),
                    StorageKey = table.Column<string>(type: "TEXT", nullable: false),
                    ContentType = table.Column<string>(type: "TEXT", nullable: false),
                    FileSize = table.Column<long>(type: "INTEGER", nullable: false),
                    ContentHash = table.Column<string>(type: "TEXT", nullable: false),
                    ReviewStatus = table.Column<int>(type: "INTEGER", nullable: false),
                    RejectionReason = table.Column<string>(type: "TEXT", nullable: true),
                    UploadedByUserId = table.Column<string>(type: "TEXT", nullable: false),
                    ReviewedByUserId = table.Column<string>(type: "TEXT", nullable: true),
                    UploadedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ReviewedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesignFiles", x => x.Id);
                    table.CheckConstraint("CK_DesignFiles_CartReview", "CartItemId IS NULL OR (ReviewStatus = 0 AND ReviewedByUserId IS NULL AND ReviewedAt IS NULL AND RejectionReason IS NULL)");
                    table.CheckConstraint("CK_DesignFiles_Owner", "(CartItemId IS NULL) <> (OrderItemRevisionId IS NULL)");
                    table.CheckConstraint("CK_DesignFiles_RejectionReason", "ReviewStatus <> 2 OR (RejectionReason IS NOT NULL AND length(trim(RejectionReason)) > 0)");
                    table.CheckConstraint("CK_DesignFiles_ReviewMetadata", "ReviewStatus = 0 OR (ReviewedByUserId IS NOT NULL AND ReviewedAt IS NOT NULL)");
                    table.CheckConstraint("CK_DesignFiles_ReviewStatus", "ReviewStatus BETWEEN 0 AND 2");
                    table.CheckConstraint("CK_DesignFiles_Side", "Side IN (0, 1)");
                    table.CheckConstraint("CK_DesignFiles_VersionAndSize", "VersionNumber > 0 AND FileSize > 0");
                    table.ForeignKey(
                        name: "FK_DesignFiles_AspNetUsers_ReviewedByUserId",
                        column: x => x.ReviewedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DesignFiles_AspNetUsers_UploadedByUserId",
                        column: x => x.UploadedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DesignFiles_CartItems_CartItemId",
                        column: x => x.CartItemId,
                        principalTable: "CartItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DesignFiles_OrderItemRevisions_OrderItemRevisionId",
                        column: x => x.OrderItemRevisionId,
                        principalTable: "OrderItemRevisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "QuoteItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    QuoteId = table.Column<int>(type: "INTEGER", nullable: false),
                    OrderId = table.Column<int>(type: "INTEGER", nullable: false),
                    OrderItemId = table.Column<int>(type: "INTEGER", nullable: false),
                    OrderItemRevisionId = table.Column<int>(type: "INTEGER", nullable: false),
                    UnitPrice = table.Column<long>(type: "INTEGER", nullable: false),
                    LineTotal = table.Column<long>(type: "INTEGER", nullable: false),
                    Note = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuoteItems", x => x.Id);
                    table.CheckConstraint("CK_QuoteItems_Amounts", "UnitPrice >= 0 AND LineTotal >= 0");
                    table.ForeignKey(
                        name: "FK_QuoteItems_OrderItemRevisions_OrderItemRevisionId_OrderItemId",
                        columns: x => new { x.OrderItemRevisionId, x.OrderItemId },
                        principalTable: "OrderItemRevisions",
                        principalColumns: new[] { "Id", "OrderItemId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QuoteItems_OrderItems_OrderItemId_OrderId",
                        columns: x => new { x.OrderItemId, x.OrderId },
                        principalTable: "OrderItems",
                        principalColumns: new[] { "Id", "OrderId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QuoteItems_Quotes_QuoteId_OrderId",
                        columns: x => new { x.QuoteId, x.OrderId },
                        principalTable: "Quotes",
                        principalColumns: new[] { "Id", "OrderId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CartItems_ProductOptionId",
                table: "CartItems",
                column: "ProductOptionId");

            migrationBuilder.CreateIndex(
                name: "IX_CartItems_UserId",
                table: "CartItems",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_Slug",
                table: "Categories",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DesignFiles_CartItemId_Side_VersionNumber",
                table: "DesignFiles",
                columns: new[] { "CartItemId", "Side", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DesignFiles_OrderItemRevisionId_Side",
                table: "DesignFiles",
                columns: new[] { "OrderItemRevisionId", "Side" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DesignFiles_ReviewedByUserId",
                table: "DesignFiles",
                column: "ReviewedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DesignFiles_StorageKey",
                table: "DesignFiles",
                column: "StorageKey");

            migrationBuilder.CreateIndex(
                name: "IX_DesignFiles_UploadedByUserId",
                table: "DesignFiles",
                column: "UploadedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItemRevisions_CreatedByUserId",
                table: "OrderItemRevisions",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItemRevisions_OrderItemId_ProductId",
                table: "OrderItemRevisions",
                columns: new[] { "OrderItemId", "ProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderItemRevisions_OrderItemId_RevisionNumber",
                table: "OrderItemRevisions",
                columns: new[] { "OrderItemId", "RevisionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrderItemRevisions_ProductOptionId_ProductId",
                table: "OrderItemRevisions",
                columns: new[] { "ProductOptionId", "ProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderItemRevisions_ReviewedByUserId",
                table: "OrderItemRevisions",
                column: "ReviewedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItemRevisions_ReviewStatus",
                table: "OrderItemRevisions",
                column: "ReviewStatus");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_OrderId",
                table: "OrderItems",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_ProductId",
                table: "OrderItems",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_OrderCode",
                table: "Orders",
                column: "OrderCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Status_CreatedAt",
                table: "Orders",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_UserId_CheckoutToken",
                table: "Orders",
                columns: new[] { "UserId", "CheckoutToken" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_UserId_CreatedAt",
                table: "Orders",
                columns: new[] { "UserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderStatusHistory_ChangedByUserId",
                table: "OrderStatusHistory",
                column: "ChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderStatusHistory_OrderId_ChangedAt",
                table: "OrderStatusHistory",
                columns: new[] { "OrderId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Payments_CreatedAt",
                table: "Payments",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_IdempotencyKey",
                table: "Payments",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_PaymentCode",
                table: "Payments",
                column: "PaymentCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_Provider_ProviderTransactionId",
                table: "Payments",
                columns: new[] { "Provider", "ProviderTransactionId" },
                unique: true,
                filter: "ProviderTransactionId IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_QuoteId_Status",
                table: "Payments",
                columns: new[] { "QuoteId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Payments_ReconciliationStatus",
                table: "Payments",
                column: "ReconciliationStatus");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_ResolvedByUserId",
                table: "Payments",
                column: "ResolvedByUserId");

            migrationBuilder.CreateIndex(
                name: "UX_Payments_Pending",
                table: "Payments",
                column: "QuoteId",
                unique: true,
                filter: "Status = 0");

            migrationBuilder.CreateIndex(
                name: "UX_Payments_Succeeded",
                table: "Payments",
                column: "QuoteId",
                unique: true,
                filter: "Status = 1");

            migrationBuilder.CreateIndex(
                name: "IX_PreOrderBatches_BatchCode",
                table: "PreOrderBatches",
                column: "BatchCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PreOrderBatches_ClosedByUserId",
                table: "PreOrderBatches",
                column: "ClosedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PreOrderBatches_CreatedByUserId",
                table: "PreOrderBatches",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PreOrderBatches_ExportedByUserId",
                table: "PreOrderBatches",
                column: "ExportedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PreOrderBatches_Status_OpenAt_CloseAt",
                table: "PreOrderBatches",
                columns: new[] { "Status", "OpenAt", "CloseAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PreOrderBatchItems_AddedByUserId",
                table: "PreOrderBatchItems",
                column: "AddedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PreOrderBatchItems_PreOrderBatchId_RemovedAt",
                table: "PreOrderBatchItems",
                columns: new[] { "PreOrderBatchId", "RemovedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PreOrderBatchItems_QuoteId",
                table: "PreOrderBatchItems",
                column: "QuoteId");

            migrationBuilder.CreateIndex(
                name: "IX_PreOrderBatchItems_QuoteId_OrderId",
                table: "PreOrderBatchItems",
                columns: new[] { "QuoteId", "OrderId" });

            migrationBuilder.CreateIndex(
                name: "IX_PreOrderBatchItems_RemovedByUserId",
                table: "PreOrderBatchItems",
                column: "RemovedByUserId");

            migrationBuilder.CreateIndex(
                name: "UX_PreOrderBatchItems_Active",
                table: "PreOrderBatchItems",
                column: "OrderId",
                unique: true,
                filter: "RemovedAt IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProductOptions_ProductId_IsActive",
                table: "ProductOptions",
                columns: new[] { "ProductId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductOptions_ProductId_Size_Material_PrintSides",
                table: "ProductOptions",
                columns: new[] { "ProductId", "Size", "Material", "PrintSides" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductReviews_OrderItemId",
                table: "ProductReviews",
                column: "OrderItemId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Products_CategoryId",
                table: "Products",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Products_IsActive_IsFeatured",
                table: "Products",
                columns: new[] { "IsActive", "IsFeatured" });

            migrationBuilder.CreateIndex(
                name: "IX_Products_Slug",
                table: "Products",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductViewHistory_ProductId",
                table: "ProductViewHistory",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductViewHistory_UserId_LastViewedAt",
                table: "ProductViewHistory",
                columns: new[] { "UserId", "LastViewedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_QuoteItems_OrderItemId_OrderId",
                table: "QuoteItems",
                columns: new[] { "OrderItemId", "OrderId" });

            migrationBuilder.CreateIndex(
                name: "IX_QuoteItems_OrderItemRevisionId",
                table: "QuoteItems",
                column: "OrderItemRevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_QuoteItems_OrderItemRevisionId_OrderItemId",
                table: "QuoteItems",
                columns: new[] { "OrderItemRevisionId", "OrderItemId" });

            migrationBuilder.CreateIndex(
                name: "IX_QuoteItems_QuoteId_OrderId",
                table: "QuoteItems",
                columns: new[] { "QuoteId", "OrderId" });

            migrationBuilder.CreateIndex(
                name: "IX_QuoteItems_QuoteId_OrderItemId",
                table: "QuoteItems",
                columns: new[] { "QuoteId", "OrderItemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Quotes_CreatedByUserId",
                table: "Quotes",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Quotes_OrderId_Status",
                table: "Quotes",
                columns: new[] { "OrderId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Quotes_OrderId_VersionNumber",
                table: "Quotes",
                columns: new[] { "OrderId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Quotes_ShippingFeeId",
                table: "Quotes",
                column: "ShippingFeeId");

            migrationBuilder.CreateIndex(
                name: "IX_Quotes_VoucherId",
                table: "Quotes",
                column: "VoucherId");

            migrationBuilder.CreateIndex(
                name: "UX_Quotes_Active",
                table: "Quotes",
                column: "OrderId",
                unique: true,
                filter: "Status IN (0, 1, 2)");

            migrationBuilder.CreateIndex(
                name: "IX_ShippingFees_IsActive",
                table: "ShippingFees",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_ShippingFees_RegionCode",
                table: "ShippingFees",
                column: "RegionCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserAddresses_UserId",
                table: "UserAddresses",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UX_UserAddresses_Default",
                table: "UserAddresses",
                column: "UserId",
                unique: true,
                filter: "IsDefault = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Vouchers_Code",
                table: "Vouchers",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Vouchers_IsActive_StartAt_EndAt",
                table: "Vouchers",
                columns: new[] { "IsActive", "StartAt", "EndAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "DesignFiles");

            migrationBuilder.DropTable(
                name: "OrderStatusHistory");

            migrationBuilder.DropTable(
                name: "Payments");

            migrationBuilder.DropTable(
                name: "PreOrderBatchItems");

            migrationBuilder.DropTable(
                name: "ProductReviews");

            migrationBuilder.DropTable(
                name: "ProductViewHistory");

            migrationBuilder.DropTable(
                name: "QuoteItems");

            migrationBuilder.DropTable(
                name: "UserAddresses");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "CartItems");

            migrationBuilder.DropTable(
                name: "PreOrderBatches");

            migrationBuilder.DropTable(
                name: "OrderItemRevisions");

            migrationBuilder.DropTable(
                name: "Quotes");

            migrationBuilder.DropTable(
                name: "OrderItems");

            migrationBuilder.DropTable(
                name: "ProductOptions");

            migrationBuilder.DropTable(
                name: "ShippingFees");

            migrationBuilder.DropTable(
                name: "Vouchers");

            migrationBuilder.DropTable(
                name: "Orders");

            migrationBuilder.DropTable(
                name: "Products");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "Categories");
        }
    }
}
