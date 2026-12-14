using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IchigoPrinting.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderNotificationReads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OrderNotificationReads",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    OrderStatusHistoryId = table.Column<int>(type: "INTEGER", nullable: false),
                    ReadAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderNotificationReads", x => new { x.UserId, x.OrderStatusHistoryId });
                    table.ForeignKey(
                        name: "FK_OrderNotificationReads_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderNotificationReads_OrderStatusHistory_OrderStatusHistoryId",
                        column: x => x.OrderStatusHistoryId,
                        principalTable: "OrderStatusHistory",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrderNotificationReads_OrderStatusHistoryId",
                table: "OrderNotificationReads",
                column: "OrderStatusHistoryId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrderNotificationReads");
        }
    }
}
