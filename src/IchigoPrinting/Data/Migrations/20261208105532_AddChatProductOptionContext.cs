using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IchigoPrinting.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddChatProductOptionContext : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // SQLite supports adding a nullable inline foreign key without rebuilding
            // ChatMessages and temporarily disabling the attachment foreign key.
            migrationBuilder.Sql("""
                ALTER TABLE "ChatMessages" ADD COLUMN "ProductOptionId" INTEGER NULL
                    CONSTRAINT "FK_ChatMessages_ProductOptions_ProductOptionId"
                    REFERENCES "ProductOptions"("Id") ON DELETE SET NULL;
                """);

            migrationBuilder.AddColumn<string>(
                name: "ProductOptionLabel",
                table: "ChatMessages",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChatMessages_ProductOptionId",
                table: "ChatMessages",
                column: "ProductOptionId");

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ChatMessages_ProductOptionId",
                table: "ChatMessages");

            migrationBuilder.Sql("""ALTER TABLE "ChatMessages" DROP COLUMN "ProductOptionId";""");
            migrationBuilder.Sql("""ALTER TABLE "ChatMessages" DROP COLUMN "ProductOptionLabel";""");
        }
    }
}
