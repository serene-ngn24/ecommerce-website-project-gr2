using IchigoPrinting.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IchigoPrinting.Data.Migrations
{
    /// <summary>
    /// Data only, kept apart from AddShippingOptionsAndKoreaLeg because SQLite rebuilds the Orders table at the end of
    /// that migration. Orders priced by GHN before it keep their GHN ward id (from "GHN-<ward id>") so staff can create
    /// the GHN shipment, and the fee they paid becomes the original fee (there was no free shipping support then).
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261214130000_BackfillCarrierWardIds")]
    public partial class BackfillCarrierWardIds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE Orders
                SET CarrierWardId = CAST(substr(ShippingRegionCodeSnapshot, 5) AS INTEGER)
                WHERE ShippingRegionCodeSnapshot LIKE 'GHN-%'
                  AND CAST(substr(ShippingRegionCodeSnapshot, 5) AS INTEGER) > 0;
                UPDATE Orders
                SET ShippingFeeOriginalSnapshot = ShippingFeeAmountSnapshot
                WHERE ShippingFeeAmountSnapshot IS NOT NULL AND ShippingFeeOriginalSnapshot IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
