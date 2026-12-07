using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IchigoPrinting.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProductOptionPromotions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProductOptionPromotions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProductOptionId = table.Column<int>(type: "INTEGER", nullable: false),
                    CampaignCode = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    PromotionPrice = table.Column<long>(type: "INTEGER", nullable: false),
                    StartsAtUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    EndsAtUtc = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductOptionPromotions", x => x.Id);
                    table.CheckConstraint("CK_ProductOptionPromotions_CampaignCode", "length(trim(CampaignCode)) BETWEEN 1 AND 64");
                    table.CheckConstraint("CK_ProductOptionPromotions_PromotionPrice", "typeof(PromotionPrice) = 'integer' AND PromotionPrice >= 0");
                    table.CheckConstraint("CK_ProductOptionPromotions_Validity", "typeof(StartsAtUtc) = 'integer' AND typeof(EndsAtUtc) = 'integer' AND StartsAtUtc >= 0 AND StartsAtUtc < EndsAtUtc AND EndsAtUtc <= 3155378975999999999");
                    table.ForeignKey(
                        name: "FK_ProductOptionPromotions_ProductOptions_ProductOptionId",
                        column: x => x.ProductOptionId,
                        principalTable: "ProductOptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProductOptionPromotions_ProductOptionId_StartsAtUtc_EndsAtUtc",
                table: "ProductOptionPromotions",
                columns: new[] { "ProductOptionId", "StartsAtUtc", "EndsAtUtc" });

            AddPromotionGuard(migrationBuilder, "INSERT", "1 = 1");
            AddPromotionGuard(migrationBuilder, "UPDATE", "existing.Id <> OLD.Id");

            // SQLite's UTC clock is expressed as Unix seconds plus milliseconds. Convert it to .NET ticks.
            migrationBuilder.Sql("""
                CREATE TRIGGER TR_ProductOptions_CheckPromotionPrice
                BEFORE UPDATE OF ReferencePrice ON ProductOptions
                FOR EACH ROW WHEN NEW.ReferencePrice < OLD.ReferencePrice
                BEGIN
                    SELECT RAISE(ABORT, 'ProductOption_ReferencePrice_BelowPromotion')
                    WHERE EXISTS (
                        SELECT 1 FROM ProductOptionPromotions AS promotion
                        WHERE promotion.ProductOptionId = OLD.Id
                          AND promotion.PromotionPrice >= NEW.ReferencePrice
                          AND promotion.EndsAtUtc > 621355968000000000
                              + CAST(strftime('%s', 'now') AS INTEGER) * 10000000
                              + CAST(substr(strftime('%f', 'now'), 4, 3) AS INTEGER) * 10000
                    );
                END;
                """);
        }

        private static void AddPromotionGuard(MigrationBuilder migrationBuilder, string operation, string otherRows)
        {
            migrationBuilder.Sql($"""
                CREATE TRIGGER TR_ProductOptionPromotions_Check_{operation}
                BEFORE {operation} ON ProductOptionPromotions
                FOR EACH ROW
                BEGIN
                    SELECT RAISE(ABORT, 'ProductOptionPromotion_Price_NotBelowReference')
                    WHERE NEW.PromotionPrice >= (
                        SELECT ReferencePrice FROM ProductOptions WHERE Id = NEW.ProductOptionId
                    );

                    SELECT RAISE(ABORT, 'ProductOptionPromotion_OverlappingValidity')
                    WHERE EXISTS (
                        SELECT 1 FROM ProductOptionPromotions AS existing
                        WHERE existing.ProductOptionId = NEW.ProductOptionId AND {otherRows}
                          AND existing.StartsAtUtc < NEW.EndsAtUtc AND NEW.StartsAtUtc < existing.EndsAtUtc
                    );
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER TR_ProductOptions_CheckPromotionPrice;");
            migrationBuilder.DropTable(
                name: "ProductOptionPromotions");
        }
    }
}
