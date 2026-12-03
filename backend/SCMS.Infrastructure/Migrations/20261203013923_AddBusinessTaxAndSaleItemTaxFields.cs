using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SCMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBusinessTaxAndSaleItemTaxFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "AppliedTaxRate",
                table: "SaleItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "TaxInclusive",
                table: "SaleItems",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxableAmount",
                table: "SaleItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxOverrideRate",
                table: "Products",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BusinessProfileId",
                table: "BusinessSettings",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BusinessSettings_BusinessProfileId",
                table: "BusinessSettings",
                column: "BusinessProfileId");

            migrationBuilder.AddForeignKey(
                name: "FK_BusinessSettings_BusinessProfiles_BusinessProfileId",
                table: "BusinessSettings",
                column: "BusinessProfileId",
                principalTable: "BusinessProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BusinessSettings_BusinessProfiles_BusinessProfileId",
                table: "BusinessSettings");

            migrationBuilder.DropIndex(
                name: "IX_BusinessSettings_BusinessProfileId",
                table: "BusinessSettings");

            migrationBuilder.DropColumn(
                name: "AppliedTaxRate",
                table: "SaleItems");

            migrationBuilder.DropColumn(
                name: "TaxInclusive",
                table: "SaleItems");

            migrationBuilder.DropColumn(
                name: "TaxableAmount",
                table: "SaleItems");

            migrationBuilder.DropColumn(
                name: "TaxOverrideRate",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "BusinessProfileId",
                table: "BusinessSettings");
        }
    }
}
