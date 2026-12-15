using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IchigoPrinting.Data.Migrations
{
    /// <inheritdoc />
    public partial class ChangeProductReviewToOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductReviews_OrderItems_OrderItemId",
                table: "ProductReviews");

            migrationBuilder.RenameColumn(
                name: "OrderItemId",
                table: "ProductReviews",
                newName: "OrderId");

            migrationBuilder.RenameIndex(
                name: "IX_ProductReviews_OrderItemId",
                table: "ProductReviews",
                newName: "IX_ProductReviews_OrderId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProductReviews_Orders_OrderId",
                table: "ProductReviews",
                column: "OrderId",
                principalTable: "Orders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductReviews_Orders_OrderId",
                table: "ProductReviews");

            migrationBuilder.RenameColumn(
                name: "OrderId",
                table: "ProductReviews",
                newName: "OrderItemId");

            migrationBuilder.RenameIndex(
                name: "IX_ProductReviews_OrderId",
                table: "ProductReviews",
                newName: "IX_ProductReviews_OrderItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProductReviews_OrderItems_OrderItemId",
                table: "ProductReviews",
                column: "OrderItemId",
                principalTable: "OrderItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
