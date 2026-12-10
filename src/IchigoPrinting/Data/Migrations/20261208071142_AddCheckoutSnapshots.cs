using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IchigoPrinting.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCheckoutSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RequestedVoucherCode",
                table: "Orders",
                type: "TEXT",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ShippingFeeAmountSnapshot",
                table: "Orders",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ShippingRegionCodeSnapshot",
                table: "Orders",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Orders_CheckoutShippingSnapshot",
                table: "Orders",
                sql: "(ShippingRegionCodeSnapshot IS NULL AND ShippingFeeAmountSnapshot IS NULL) OR (ShippingRegionCodeSnapshot IS NOT NULL AND length(trim(ShippingRegionCodeSnapshot)) > 0 AND ShippingFeeAmountSnapshot IS NOT NULL AND ShippingFeeAmountSnapshot >= 0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Orders_RequestedVoucherCode",
                table: "Orders",
                sql: "RequestedVoucherCode IS NULL OR (length(trim(RequestedVoucherCode)) BETWEEN 1 AND 128 AND RequestedVoucherCode = upper(RequestedVoucherCode))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Orders_CheckoutShippingSnapshot",
                table: "Orders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Orders_RequestedVoucherCode",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "RequestedVoucherCode",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "ShippingFeeAmountSnapshot",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "ShippingRegionCodeSnapshot",
                table: "Orders");
        }
    }
}
