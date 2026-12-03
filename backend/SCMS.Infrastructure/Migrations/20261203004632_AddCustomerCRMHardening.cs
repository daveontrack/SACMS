using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SCMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerCRMHardening : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Customers_CustomerCode",
                table: "Customers");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_BusinessProfileId_CustomerCode",
                table: "Customers",
                columns: new[] { "BusinessProfileId", "CustomerCode" },
                unique: true,
                filter: "\"CustomerCode\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Customers_BusinessProfileId_CustomerCode",
                table: "Customers");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_CustomerCode",
                table: "Customers",
                column: "CustomerCode",
                unique: true,
                filter: "\"CustomerCode\" IS NOT NULL");
        }
    }
}
