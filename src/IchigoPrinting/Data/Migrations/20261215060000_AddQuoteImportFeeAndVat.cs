using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IchigoPrinting.Data.Migrations
{
    /// <summary>
    /// GD7-03: a quote shows the Korea to Vietnam freight and customs fee as its own line, and keeps the VAT rate
    /// in force when it was made (prices are VAT-inclusive). Existing quotes keep their totals: the fee is 0.
    /// </summary>
    public partial class AddQuoteImportFeeAndVat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Quotes_Amounts",
                table: "Quotes");

            migrationBuilder.AddColumn<long>(
                name: "ImportFeeAmount",
                table: "Quotes",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);

            // Quotes made before this change were priced with VAT included at the reduced 8% rate
            // (Nghị quyết 204/2025/QH15, until 31/12/2026).
            migrationBuilder.AddColumn<int>(
                name: "VatRatePercent",
                table: "Quotes",
                type: "INTEGER",
                nullable: false,
                defaultValue: 8);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Quotes_Amounts",
                table: "Quotes",
                sql: "Subtotal >= 0 AND DiscountAmount BETWEEN 0 AND Subtotal AND ShippingFeeAmount >= 0 AND ImportFeeAmount >= 0 AND VatRatePercent BETWEEN 0 AND 20 AND TotalAmount = Subtotal - DiscountAmount + ImportFeeAmount + ShippingFeeAmount");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Quotes_Amounts",
                table: "Quotes");

            migrationBuilder.DropColumn(
                name: "ImportFeeAmount",
                table: "Quotes");

            migrationBuilder.DropColumn(
                name: "VatRatePercent",
                table: "Quotes");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Quotes_Amounts",
                table: "Quotes",
                sql: "Subtotal >= 0 AND DiscountAmount BETWEEN 0 AND Subtotal AND ShippingFeeAmount >= 0 AND TotalAmount = Subtotal - DiscountAmount + ShippingFeeAmount");
        }
    }
}
