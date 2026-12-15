using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IchigoPrinting.Data.Migrations
{
    /// <summary>
    /// GD7-04: the international fee on a quote is split into Korea to Vietnam air freight and import duty,
    /// with a note on the duty basis (VKFTA with C/O form VK, or MFN). ImportFeeAmount stays the total,
    /// so totals and CK_Quotes_Amounts do not change. Older quotes keep 0 in both parts.
    /// </summary>
    public partial class AddQuoteImportBreakdown : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "InternationalShippingAmount",
                table: "Quotes",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "ImportDutyAmount",
                table: "Quotes",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "ImportDutyNote",
                table: "Quotes",
                type: "TEXT",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "InternationalShippingAmount",
                table: "Quotes");

            migrationBuilder.DropColumn(
                name: "ImportDutyAmount",
                table: "Quotes");

            migrationBuilder.DropColumn(
                name: "ImportDutyNote",
                table: "Quotes");
        }
    }
}
