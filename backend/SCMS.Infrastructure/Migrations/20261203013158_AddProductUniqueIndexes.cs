using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SCMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProductUniqueIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Products_BusinessProfileId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Categories_BusinessProfileId",
                table: "Categories");

            migrationBuilder.DropIndex(
                name: "IX_Brands_BusinessProfileId",
                table: "Brands");

            migrationBuilder.CreateIndex(
                name: "IX_Products_BusinessProfileId_Barcode",
                table: "Products",
                columns: new[] { "BusinessProfileId", "Barcode" },
                unique: true,
                filter: "\"Barcode\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Products_BusinessProfileId_Sku",
                table: "Products",
                columns: new[] { "BusinessProfileId", "Sku" },
                unique: true,
                filter: "\"Sku\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_BusinessProfileId_Name",
                table: "Categories",
                columns: new[] { "BusinessProfileId", "Name" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Brands_BusinessProfileId_Name",
                table: "Brands",
                columns: new[] { "BusinessProfileId", "Name" },
                unique: true,
                filter: "\"IsDeleted\" = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Products_BusinessProfileId_Barcode",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Products_BusinessProfileId_Sku",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Categories_BusinessProfileId_Name",
                table: "Categories");

            migrationBuilder.DropIndex(
                name: "IX_Brands_BusinessProfileId_Name",
                table: "Brands");

            migrationBuilder.CreateIndex(
                name: "IX_Products_BusinessProfileId",
                table: "Products",
                column: "BusinessProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_BusinessProfileId",
                table: "Categories",
                column: "BusinessProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_Brands_BusinessProfileId",
                table: "Brands",
                column: "BusinessProfileId");
        }
    }
}
