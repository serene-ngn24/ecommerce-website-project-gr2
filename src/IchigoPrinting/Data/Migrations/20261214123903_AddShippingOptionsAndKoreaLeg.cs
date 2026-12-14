using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IchigoPrinting.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddShippingOptionsAndKoreaLeg : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // SQLite drops ShippingFees before it rebuilds Quotes, so quotes must stop pointing at it first.
            migrationBuilder.Sql("UPDATE Quotes SET ShippingFeeId = NULL;");

            migrationBuilder.DropForeignKey(
                name: "FK_Quotes_ShippingFees_ShippingFeeId",
                table: "Quotes");

            migrationBuilder.DropTable(
                name: "ShippingFees");

            migrationBuilder.DropIndex(
                name: "IX_Quotes_ShippingFeeId",
                table: "Quotes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrderStatusHistory_Status",
                table: "OrderStatusHistory");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Orders_Status",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "ShippingFeeId",
                table: "Quotes");

            migrationBuilder.AddColumn<long>(
                name: "ShippingSupportAmount",
                table: "Quotes",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<int>(
                name: "CarrierProvinceId",
                table: "Orders",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CarrierStatus",
                table: "Orders",
                type: "TEXT",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CarrierSyncedAt",
                table: "Orders",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CarrierWardId",
                table: "Orders",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DeliveryMethod",
                table: "Orders",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "PickupCode",
                table: "Orders",
                type: "TEXT",
                maxLength: 6,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ShippingFeeIsEstimate",
                table: "Orders",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "ShippingFeeOriginalSnapshot",
                table: "Orders",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FreeShippingPrograms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    MinimumGoodsAmount = table.Column<long>(type: "INTEGER", nullable: false),
                    MaximumSupport = table.Column<long>(type: "INTEGER", nullable: true),
                    InnerCityOnly = table.Column<bool>(type: "INTEGER", nullable: false),
                    StartAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EndAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FreeShippingPrograms", x => x.Id);
                    table.CheckConstraint("CK_FreeShippingPrograms_Amounts", "MinimumGoodsAmount >= 0 AND (MaximumSupport IS NULL OR MaximumSupport > 0)");
                    table.CheckConstraint("CK_FreeShippingPrograms_Window", "EndAt > StartAt");
                });

            migrationBuilder.CreateTable(
                name: "ShippingSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false),
                    PickupEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    PickupAddress = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                    PickupHours = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    InnerWardIds = table.Column<string>(type: "TEXT", nullable: false),
                    FallbackInnerFee = table.Column<long>(type: "INTEGER", nullable: false),
                    FallbackOuterFee = table.Column<long>(type: "INTEGER", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    UpdatedByUserId = table.Column<string>(type: "TEXT", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShippingSettings", x => x.Id);
                    table.CheckConstraint("CK_ShippingSettings_Fees", "FallbackInnerFee >= 0 AND FallbackOuterFee >= 0");
                    table.CheckConstraint("CK_ShippingSettings_Single", "Id = 1");
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrderStatusHistory_Status",
                table: "OrderStatusHistory",
                sql: "(PreviousStatus IS NULL OR PreviousStatus BETWEEN 0 AND 13) AND NewStatus BETWEEN 0 AND 13");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Orders_DeliveryMethod",
                table: "Orders",
                sql: "DeliveryMethod IN (0, 1)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Orders_PickupCode",
                table: "Orders",
                sql: "PickupCode IS NULL OR length(PickupCode) = 6");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Orders_Status",
                table: "Orders",
                sql: "Status BETWEEN 0 AND 13");

            migrationBuilder.CreateIndex(
                name: "IX_FreeShippingPrograms_IsActive_StartAt_EndAt",
                table: "FreeShippingPrograms",
                columns: new[] { "IsActive", "StartAt", "EndAt" });

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FreeShippingPrograms");

            migrationBuilder.DropTable(
                name: "ShippingSettings");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrderStatusHistory_Status",
                table: "OrderStatusHistory");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Orders_DeliveryMethod",
                table: "Orders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Orders_PickupCode",
                table: "Orders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Orders_Status",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "ShippingSupportAmount",
                table: "Quotes");

            migrationBuilder.DropColumn(
                name: "CarrierProvinceId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "CarrierStatus",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "CarrierSyncedAt",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "CarrierWardId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DeliveryMethod",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "PickupCode",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "ShippingFeeIsEstimate",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "ShippingFeeOriginalSnapshot",
                table: "Orders");

            migrationBuilder.AddColumn<int>(
                name: "ShippingFeeId",
                table: "Quotes",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ShippingFees",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    FeeAmount = table.Column<long>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    RegionCode = table.Column<string>(type: "TEXT", nullable: false),
                    RegionName = table.Column<string>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShippingFees", x => x.Id);
                    table.CheckConstraint("CK_ShippingFees_BooleanValues", "IsActive IN (0, 1)");
                    table.CheckConstraint("CK_ShippingFees_FeeAmount", "FeeAmount >= 0");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Quotes_ShippingFeeId",
                table: "Quotes",
                column: "ShippingFeeId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrderStatusHistory_Status",
                table: "OrderStatusHistory",
                sql: "(PreviousStatus IS NULL OR PreviousStatus BETWEEN 0 AND 10) AND NewStatus BETWEEN 0 AND 10");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Orders_Status",
                table: "Orders",
                sql: "Status BETWEEN 0 AND 10");

            migrationBuilder.CreateIndex(
                name: "IX_ShippingFees_IsActive",
                table: "ShippingFees",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_ShippingFees_RegionCode",
                table: "ShippingFees",
                column: "RegionCode",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Quotes_ShippingFees_ShippingFeeId",
                table: "Quotes",
                column: "ShippingFeeId",
                principalTable: "ShippingFees",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
