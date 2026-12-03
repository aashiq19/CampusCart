using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusCart.Migrations
{
    /// <inheritdoc />
    public partial class PurchaseRequestentitywasadded : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseRequests_Products_ProductId",
                table: "PurchaseRequests");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseRequests_ProductId",
                table: "PurchaseRequests");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseRequests_ProductId_BuyerId_Status",
                table: "PurchaseRequests",
                columns: new[] { "ProductId", "BuyerId", "Status" });

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseRequests_Products_ProductId",
                table: "PurchaseRequests",
                column: "ProductId",
                principalTable: "Products",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseRequests_Products_ProductId",
                table: "PurchaseRequests");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseRequests_ProductId_BuyerId_Status",
                table: "PurchaseRequests");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseRequests_ProductId",
                table: "PurchaseRequests",
                column: "ProductId");

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseRequests_Products_ProductId",
                table: "PurchaseRequests",
                column: "ProductId",
                principalTable: "Products",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
