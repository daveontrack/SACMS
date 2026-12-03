using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SCMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSalesManagementFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BusinessProfileId",
                table: "Sales",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProductName",
                table: "SaleItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProductSku",
                table: "SaleItems",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sales_BusinessProfileId",
                table: "Sales",
                column: "BusinessProfileId");

            migrationBuilder.AddForeignKey(
                name: "FK_Sales_BusinessProfiles_BusinessProfileId",
                table: "Sales",
                column: "BusinessProfileId",
                principalTable: "BusinessProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Sales_BusinessProfiles_BusinessProfileId",
                table: "Sales");

            migrationBuilder.DropIndex(
                name: "IX_Sales_BusinessProfileId",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "BusinessProfileId",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "ProductName",
                table: "SaleItems");

            migrationBuilder.DropColumn(
                name: "ProductSku",
                table: "SaleItems");
        }
    }
}
